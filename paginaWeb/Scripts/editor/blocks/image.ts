import type { ImageBlock } from '../blocks.generated.ts';
import { isAllowedImageUrl } from '../config.ts';
import { plainInput } from '../controls.ts';
import { actionButton, element, fieldGroup, hiddenInput, positiveInt } from '../dom.ts';
import { ICONS } from '../icons.ts';
import type { PickedImage } from '../libraries.ts';
import { optional, text, type BlockContext, type BlockModule } from './definition.ts';

export const image: BlockModule<ImageBlock> = {
  label: 'Imagen',
  group: 'media',
  description: 'Foto con texto alternativo y pie',
  icon: ICONS.image,
  lostOnConvert: 'se perderán la imagen y sus datos',

  normalize: (raw) => ({
    type: 'image',
    imageId: optional(raw.imageId),
    url: optional(raw.url),
    alt: text(raw.alt),
    caption: optional(raw.caption),
    credit: optional(raw.credit),
    width: positiveInt(raw.width),
    height: positiveInt(raw.height)
  }),

  build(block, context) {
    const body = element('div', 'cbe-block-body cbe-image-body');
    const preview = element('div', 'cbe-image-preview');
    const picture = element('img');
    picture.alt = 'Vista previa de la imagen';
    picture.loading = 'lazy';
    picture.decoding = 'async';
    preview.append(picture, element('span', 'cbe-image-empty', 'Sin imagen seleccionada'));
    /** Miniatura de la biblioteca, para una imagen que no tiene dirección propia permitida. */
    let thumbnail = '';

    const imageId = hiddenInput('imageId', block.imageId);
    const width = hiddenInput('width', block.width);
    const height = hiddenInput('height', block.height);
    const url = plainInput(context, 'url', block.url, 'https://... o /uploads/...');
    url.classList.add('cbe-mono');
    const alt = plainInput(context, 'alt', block.alt, 'Descripción para accesibilidad');
    const caption = plainInput(context, 'caption', block.caption, 'Pie de foto (opcional)');
    const credit = plainInput(context, 'credit', block.credit, 'Crédito o agencia (opcional)');
    const error = element('p', 'cbe-error');
    error.setAttribute('role', 'alert');

    const refresh = () => {
      const source = url.value.trim() || thumbnail;
      const visible = isAllowedImageUrl(source, context.config);
      if (visible) picture.src = source;
      else picture.removeAttribute('src');
      preview.classList.toggle('has-image', visible);

      const messages: string[] = [];
      const address = url.value.trim();
      const forbidden = !!address && !isAllowedImageUrl(address, context.config);
      if (!imageId.value && !address) messages.push('Selecciona una imagen de la biblioteca o indica una URL.');
      else if (forbidden) messages.push('La URL debe ser relativa o usar HTTPS y un host permitido.');
      if (!alt.value.trim()) messages.push('El texto alternativo es obligatorio.');
      url.classList.toggle('cbe-invalid', forbidden);
      alt.classList.toggle('cbe-invalid', !alt.value.trim());
      error.textContent = messages.join(' ');
      error.classList.toggle('is-visible', messages.length > 0);
    };

    const use = (picked: PickedImage) => {
      const address = (picked.url ?? '').trim();
      // Al cambiar una imagen por otra, el texto describía la anterior: no se arrastra. En un bloque vacío se respeta lo escrito.
      const replaces = !!(imageId.value || url.value.trim()) && imageId.value !== (picked.id ?? '');
      imageId.value = picked.id ?? '';
      url.value = isAllowedImageUrl(address, context.config) ? address : '';
      // El texto alternativo lo escribe una persona: si la biblioteca no tiene uno, el campo queda vacío.
      if (replaces || !alt.value.trim()) alt.value = picked.alt ?? '';
      width.value = String(picked.width || '');
      height.value = String(picked.height || '');
      thumbnail = picked.thumbnailUrl || address;
      refresh();
      context.sync();
    };

    url.addEventListener('input', () => {
      imageId.value = '';
      thumbnail = '';
      refresh();
      context.sync();
    });
    alt.addEventListener('input', () => {
      refresh();
      context.sync();
    });

    const library = actionButton('cbe-btn cbe-btn-small cbe-btn-primary', `${ICONS.image}<span>Biblioteca</span>`,
      () => {
        if (window.openMediaLibraryModalForInline) window.openMediaLibraryModalForInline(use);
        else context.notify('El selector de imágenes no está disponible.');
      });
    const upload = actionButton('cbe-btn cbe-btn-small', `${ICONS.upload}<span>Subir</span>`, () => file.click());
    const clear = actionButton('cbe-btn cbe-btn-small cbe-btn-muted', 'Limpiar', () => {
      for (const input of [url, imageId, width, height]) input.value = '';
      thumbnail = '';
      refresh();
      context.sync();
    });
    const file = element('input');
    file.type = 'file';
    file.accept = 'image/*';
    file.hidden = true;
    file.dataset.field = 'file';
    file.addEventListener('change', () => {
      const selected = file.files?.[0];
      file.value = '';
      if (selected) void uploadImage(context, upload, selected, use);
    });

    const actions = element('div', 'cbe-image-actions');
    actions.append(library, upload, clear, file);
    const row = element('div', 'cbe-row cbe-row-3');
    row.append(fieldGroup('Texto alternativo', alt), fieldGroup('Pie de foto', caption), fieldGroup('Crédito', credit));
    body.append(preview, fieldGroup('URL de la imagen', url), row, actions, error, imageId, width, height);
    refresh();

    return {
      body,
      read: () => ({
        type: 'image',
        imageId: imageId.value.trim() || null,
        url: url.value.trim() || null,
        alt: alt.value.trim(),
        caption: caption.value.trim() || null,
        credit: credit.value.trim() || null,
        width: positiveInt(width.value),
        height: positiveInt(height.value)
      })
    };
  },

  hasContent: (block) => !!(block.url || block.imageId),
  summary: (block) => block.alt || (block.caption ?? ''),
  convert: ({ data, plain }) => ({ ...data, alt: data.alt || plain })
};

async function uploadImage(
  context: BlockContext, button: HTMLButtonElement, file: File, use: (image: PickedImage) => void
): Promise<void> {
  const form = new FormData();
  form.append('file', file);
  if (context.config.articleId) form.append('articleId', context.config.articleId);
  const token = document.querySelector<HTMLInputElement>('input[name="__RequestVerificationToken"]')?.value;

  const label = button.innerHTML;
  button.disabled = true;
  button.textContent = 'Subiendo...';
  try {
    const response = await fetch(context.config.uploadUrl, {
      method: 'POST',
      headers: token ? { RequestVerificationToken: token } : {},
      body: form
    });
    const data = await response.json().catch(() => null) as (PickedImage & { error?: string }) | null;
    if (response.ok && data?.id) use(data);
    else if (data?.error) context.notify(data.error);
    else if (!response.ok) context.notify('No se pudo subir la imagen.');
  } catch (error) {
    console.error('Error subiendo imagen del bloque', error);
    context.notify('No se pudo subir la imagen del bloque.');
  } finally {
    button.disabled = false;
    button.innerHTML = label;
  }
}
