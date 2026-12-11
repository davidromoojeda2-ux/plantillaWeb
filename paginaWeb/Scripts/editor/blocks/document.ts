import type { DocumentBlock } from '../blocks.generated.ts';
import { plainInput } from '../controls.ts';
import { element, fieldGroup, hiddenInput } from '../dom.ts';
import { ICONS } from '../icons.ts';
import { optional, type BlockModule } from './definition.ts';

// Se llama documentBlock para no tapar al `document` del navegador.
export const documentBlock: BlockModule<DocumentBlock> = {
  label: 'Documento',
  group: 'media',
  description: 'Archivo descargable de la biblioteca',
  icon: ICONS.document,
  lostOnConvert: 'se perderá el documento adjunto',

  normalize: (raw) => ({
    type: 'document',
    documentId: optional(raw.documentId),
    title: optional(raw.title),
    description: optional(raw.description)
  }),

  build(block, context) {
    const body = element('div', 'cbe-block-body cbe-document-body');
    const documentId = hiddenInput('documentId', block.documentId);
    const card = element('div', 'cbe-document-card is-empty',
      '<div class="cbe-document-main">'
      + '<span class="cbe-document-icon" data-document-icon></span>'
      + '<span class="cbe-document-copy">'
      + '<span class="cbe-document-name" data-document-name></span>'
      + '<span class="cbe-document-meta" data-document-meta></span>'
      + '</span></div>'
      + '<div class="cbe-document-actions">'
      + '<button type="button" class="cbe-btn cbe-btn-small cbe-btn-primary" data-document-pick></button>'
      + '<button type="button" class="cbe-btn cbe-btn-small cbe-btn-muted" data-document-clear>Quitar</button>'
      + '</div>');
    const part = <T extends HTMLElement>(name: string) => card.querySelector<T>(`[data-document-${name}]`)!;
    const pick = part<HTMLButtonElement>('pick');
    const clear = part<HTMLButtonElement>('clear');

    const title = plainInput(context, 'title', block.title, 'Título opcional');
    const description = plainInput(context, 'description', block.description, 'Descripción opcional');
    const fields = element('div', 'cbe-row cbe-row-2');
    fields.append(fieldGroup('Título visible (opcional)', title), fieldGroup('Descripción (opcional)', description));
    body.append(card, fields, documentId);

    const refresh = () => {
      const id = documentId.value.trim();
      const file = context.documents.get(id);
      let [icon, name, meta] = ['DOC', 'Selecciona un documento', 'PDF, DOCX, XLSX...'];
      if (file) {
        icon = (file.extension ?? '').replace('.', '').toUpperCase() || 'DOC';
        name = file.displayName || file.originalFileName || 'Documento';
        meta = icon + (file.sizeLabel ? ` · ${file.sizeLabel}` : '');
      } else if (id) {
        [name, meta] = ['Documento no disponible', 'Eliminado o sin acceso'];
      }
      part('icon').textContent = icon;
      part('name').textContent = name;
      part('meta').textContent = meta;
      card.classList.toggle('is-empty', !file);
      clear.disabled = !id;
      pick.innerHTML = `${ICONS.document}<span>${id ? 'Cambiar' : 'Elegir documento'}</span>`;
    };

    const set = (id: string) => {
      documentId.value = id;
      refresh();
      context.sync();
    };
    pick.addEventListener('click', () => {
      if (!window.openDocumentPicker) {
        context.notify('El selector de documentos no está disponible.');
        return;
      }
      window.openDocumentPicker((selected) => {
        if (!selected?.id) return;
        context.documents.set(selected.id, selected);
        set(selected.id);
      });
    });
    clear.addEventListener('click', () => set(''));
    refresh();

    return {
      body,
      refresh,
      read: () => ({
        type: 'document',
        documentId: documentId.value.trim() || null,
        title: title.value.trim() || null,
        description: description.value.trim() || null
      })
    };
  },

  hasContent: (block) => !!block.documentId,
  summary: (block, context) => context.documents.get(block.documentId ?? '')?.title || block.title || ''
};
