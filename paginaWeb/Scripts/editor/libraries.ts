import { element, escapeHtml } from './dom.ts';

/** Imagen elegida en el gestor o recién subida (ArticulosMedios). */
export interface PickedImage {
  id?: string;
  url?: string;
  thumbnailUrl?: string;
  alt?: string;
  fileName?: string;
  width?: number;
  height?: number;
}

/** Documento del gestor (/admin/documentos/listado). */
export interface PickedDocument {
  id: string;
  title?: string;
  displayName?: string;
  originalFileName?: string;
  extension?: string;
  sizeLabel?: string;
}

/** Usa el gestor de imágenes de la página si está; si no, una biblioteca sencilla. */
export function pickImage(articleId: string, onPick: (image: PickedImage) => void, signal: AbortSignal): void {
  if (window.openMediaLibraryModalForInline) window.openMediaLibraryModalForInline(onPick);
  else void openBasicLibrary(articleId, onPick, signal);
}

export async function loadDocuments(articleId: string): Promise<PickedDocument[]> {
  try {
    const response = await fetch(
      `/admin/documentos/listado?currentArticleId=${encodeURIComponent(articleId)}`,
      { headers: { Accept: 'application/json' } });
    const data: unknown = response.ok ? await response.json() : [];
    return Array.isArray(data) ? data : [];
  } catch (error) {
    console.warn('No se pudo cargar la biblioteca de documentos', error);
    return [];
  }
}

async function openBasicLibrary(
  articleId: string, onPick: (image: PickedImage) => void, signal: AbortSignal
): Promise<void> {
  const previousFocus = document.activeElement;
  const overlay = element('div', 'cbe-media-overlay', `
    <div class="cbe-media-dialog" role="dialog" aria-modal="true" aria-labelledby="cbeMediaTitle">
      <div class="cbe-media-header">
        <h3 id="cbeMediaTitle">Biblioteca de imágenes</h3>
        <button type="button" class="cbe-icon-btn" data-media-close aria-label="Cerrar">×</button>
      </div>
      <div class="cbe-media-search">
        <input type="search" class="cbe-input" data-media-search placeholder="Buscar por nombre..." />
      </div>
      <div class="cbe-media-grid" data-media-grid></div>
      <div class="cbe-media-footer">
        <span class="cbe-media-status" data-media-status>Selecciona una imagen.</span>
        <button type="button" class="cbe-btn cbe-btn-muted" data-media-close>Cancelar</button>
        <button type="button" class="cbe-btn cbe-btn-primary" data-media-confirm disabled>Insertar</button>
      </div>
    </div>`);
  document.body.appendChild(overlay);
  document.body.classList.add('cbe-modal-open');

  const grid = overlay.querySelector<HTMLElement>('[data-media-grid]')!;
  const search = overlay.querySelector<HTMLInputElement>('[data-media-search]')!;
  const confirm = overlay.querySelector<HTMLButtonElement>('[data-media-confirm]')!;
  const status = overlay.querySelector<HTMLElement>('[data-media-status]')!;
  let images: PickedImage[] = [];
  let selected: PickedImage | null = null;

  const close = (restoreFocus = true) => {
    overlay.remove();
    document.body.classList.remove('cbe-modal-open');
    if (restoreFocus && previousFocus instanceof HTMLElement) previousFocus.focus();
  };
  signal.addEventListener('abort', () => close(false), { once: true });

  const card = (image: PickedImage) => {
    const name = image.fileName || 'Imagen';
    const item = element('button', 'cbe-media-card', `
      <span class="cbe-media-thumb"><img src="${escapeHtml(image.thumbnailUrl || image.url || '')}" alt="${escapeHtml(image.alt || name)}" loading="lazy" decoding="async" /></span>
      <span class="cbe-media-name">${escapeHtml(name)}</span>`);
    item.type = 'button';
    item.setAttribute('aria-pressed', 'false');
    item.addEventListener('click', () => {
      selected = image;
      confirm.disabled = false;
      status.textContent = name;
      for (const other of grid.querySelectorAll('.cbe-media-card')) {
        other.setAttribute('aria-pressed', String(other === item));
        other.classList.toggle('is-selected', other === item);
      }
    });
    return item;
  };

  const render = () => {
    const term = search.value.trim().toLowerCase();
    const matches = images.filter((image) =>
      [image.fileName, image.alt].some((value) => (value ?? '').toLowerCase().includes(term)));
    if (matches.length) grid.replaceChildren(...matches.map(card));
    else grid.innerHTML = '<p class="cbe-media-empty">No hay imágenes disponibles.</p>';
  };

  overlay.querySelectorAll('[data-media-close]').forEach((button) => button.addEventListener('click', () => close()));
  overlay.addEventListener('click', (event) => {
    if (event.target === overlay) close();
  });
  overlay.addEventListener('keydown', (event) => {
    if (event.key === 'Escape') close();
  });
  search.addEventListener('input', render);
  confirm.addEventListener('click', () => {
    if (!selected) return;
    onPick(selected);
    close();
  });
  search.focus();

  try {
    const response = await fetch(
      `/admin/articulos/imagenes-disponibles?currentArticleId=${encodeURIComponent(articleId)}`);
    const data: unknown = await response.json();
    images = Array.isArray(data) ? data : [];
  } catch (error) {
    console.warn('No se pudo cargar la biblioteca de imágenes', error);
    status.textContent = 'No se pudo cargar la biblioteca.';
  }
  render();
}
