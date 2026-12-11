import { readConfig } from '../editor/config.ts';
import type { ValidationIssue } from '../editor/issues.ts';
import type { PickedDocument, PickedImage } from '../editor/libraries.ts';
import { mount, type EditorHandle } from '../editor/mount.ts';
import { LocalCopy, sweepExpired, type Content, type Fields } from './copia-local.ts';

// Punto de entrada de los formularios de Blazor (BlockEditor.razor): monta el editor, lleva la copia local
// y avisa al salir. Hay un formulario por página; montar otro desmonta el anterior.

export interface DotNetRef {
  invokeMethodAsync<T = void>(method: string, ...args: unknown[]): Promise<T>;
}

interface StreamRef {
  arrayBuffer(): Promise<ArrayBuffer>;
}

export interface FormOptions {
  /** Clave de la copia local; sin ella no se guarda copia. */
  draftKey: string | null;
  /** Versión del contenido que se abrió, para saber si cambió en el servidor. */
  version: string | null;
  /** Hay quien atienda las ventanas de imágenes y de documentos. */
  pickImage: boolean;
  pickDocument: boolean;
  /** Ctrl+S o Cmd+S piden guardar al formulario. */
  save?: boolean;
}

export interface DraftInfo {
  fields: Fields;
  savedAt: string;
  /** El contenido se guardó en el servidor después de escribir la copia. */
  serverChanged: boolean;
}

interface Form {
  host: HTMLElement;
  dotNet: DotNetRef;
  editor: EditorHandle;
  copy: LocalCopy | null;
  version: string | null;
  /** Lo que se dio por guardado, para saber qué ha cambiado. */
  savedBody: string;
  savedFields: Fields;
  dirty: boolean;
  /** Se avisará a .NET de la próxima edición (una sola vez). */
  watching: boolean;
  /** Hay una copia pendiente de recuperar o descartar: no se pisa. */
  holdCopy: boolean;
  stop: AbortController;
}

let current: Form | null = null;

export async function mountForm(
  host: HTMLElement, stream: StreamRef, dotNet: DotNetRef, options: FormOptions
): Promise<void> {
  unmountForm();
  const json = new TextDecoder().decode(await stream.arrayBuffer());
  const config = readConfig(host);
  sweepExpired();

  const stop = new AbortController();
  const { signal } = stop;
  const editor = mount(host, json, config, {
    onChange: () => touch(),
    onDirtyChange: () => checkDirty()
  });
  const form: Form = {
    host,
    dotNet,
    editor,
    copy: options.draftKey ? new LocalCopy(options.draftKey) : null,
    version: options.version,
    savedBody: editor.json(),
    savedFields: readFields(host),
    dirty: false,
    watching: false,
    holdCopy: false,
    stop
  };
  current = form;

  const onField = (event: Event) => {
    if ((event.target as Element).closest?.('[data-draft-field]')) touch();
  };
  const scope = fieldScope(host);
  scope.addEventListener('input', onField, { signal });
  scope.addEventListener('change', onField, { signal });
  window.addEventListener('beforeunload', (event) => {
    if (!isDirty(form)) return;
    form.copy?.flush();
    event.preventDefault();
  }, { signal });

  if (options.save) {
    window.addEventListener('keydown', (event) => {
      if (!(event.ctrlKey || event.metaKey) || event.altKey || event.shiftKey || event.key.toLowerCase() !== 's') return;
      // Con una ventana abierta, el atajo es del navegador: guardar con medias elecciones sería peor que no hacerlo.
      if (document.querySelector('dialog[open], #appDialog:not(.hidden)')) return;
      event.preventDefault();
      commitField(document.activeElement);
      void dotNet.invokeMethodAsync('RequestSave').catch(warn);
    }, { signal });
  }

  if (options.pickImage) {
    const open = (done: (image: PickedImage) => void) => {
      void dotNet.invokeMethodAsync<PickedImage | null>('PickImage', config.articleId || null)
        .then((image) => { if (image) done(image); }, warn);
    };
    window.openMediaLibraryModalForInline = open;
    signal.addEventListener('abort', () => {
      if (window.openMediaLibraryModalForInline === open) delete window.openMediaLibraryModalForInline;
    });
  }
  if (options.pickDocument) {
    const open = (done: (document: PickedDocument) => void) => {
      void dotNet.invokeMethodAsync<PickedDocument | null>('PickDocument', config.articleId || null)
        .then((picked) => { if (picked) done(picked); }, warn);
    };
    window.openDocumentPicker = open;
    signal.addEventListener('abort', () => {
      if (window.openDocumentPicker === open) delete window.openDocumentPicker;
    });
  }
}

/** Solo desmonta si el formulario sigue siendo el de `host` (Blazor puede desmontar tarde). */
export function unmountForm(host?: HTMLElement): void {
  const form = current;
  if (!form || (host && form.host !== host)) return;
  current = null;
  form.copy?.flush();
  form.stop.abort();
  form.editor.dispose();
}

/**
 * El cuerpo como JSON en UTF-8. Blazor lo convierte en flujo (IJSStreamReference), porque un mensaje normal
 * se corta a los 32 KB: aquí se devuelven los bytes, sin envolver.
 */
export function readBody(): Uint8Array {
  return new TextEncoder().encode(form().editor.json());
}

export async function replaceBody(stream: StreamRef): Promise<boolean> {
  const json = new TextDecoder().decode(await stream.arrayBuffer());
  return form().editor.replaceBlocks(json);
}

/** Da por guardado todo el formulario: borra la copia y deja de avisar al salir. */
export function markSaved(version: string | null): void {
  const f = form();
  f.editor.markSaved();
  f.version = version;
  f.savedBody = f.editor.json();
  f.savedFields = readFields(f.host);
  f.holdCopy = false;
  f.copy?.clear();
  checkDirty();
}

export function markIssues(issues: ValidationIssue[]): void {
  form().editor.markIssues(issues);
}

export function clearIssueMarks(): void {
  form().editor.clearIssueMarks();
}

export function focusBlock(index: number): boolean {
  return form().editor.focusBlock(index);
}

/** Lleva el foco al control con ese id y lo centra en pantalla. Devuelve `false` si no existe. */
export function focusField(id: string): boolean {
  const control = document.getElementById(id);
  if (!control) return false;
  control.scrollIntoView({ block: 'center' });
  control.focus({ preventScroll: true });
  return true;
}

/** Pide que la próxima edición (en un campo o en el cuerpo) avise a .NET, una sola vez: sirve para saber si un resultado quedó viejo. */
export function watchEdit(): void {
  form().watching = true;
}

/** Pide volver a mirar los campos: .NET los cambió sin que la persona escribiera (al recuperar la copia o aplicar una corrección). */
export function fieldsChanged(): void {
  touch(false);
}

/** La copia local si difiere de lo guardado. Mientras se decide, no se pisa. */
export function findDraft(): DraftInfo | null {
  const f = form();
  const draft = f.copy?.read();
  if (!draft) return null;
  if (draft.body === f.savedBody && sameFields(draft.fields, f.savedFields)) {
    f.copy?.clear();
    return null;
  }
  f.holdCopy = true;
  return { fields: draft.fields, savedAt: new Date(draft.savedAt).toISOString(), serverChanged: draft.version !== f.version };
}

/** Pone el cuerpo de la copia en el editor. Los campos los recupera quien los pintó. */
export function restoreDraftBody(): boolean {
  const f = form();
  const draft = f.copy?.read();
  f.holdCopy = false;
  if (!draft) return false;
  return f.editor.replaceBlocks(draft.body);
}

export function discardDraft(): void {
  const f = form();
  f.holdCopy = false;
  f.copy?.clear();
}

function form(): Form {
  if (!current) throw new Error('El formulario no está montado.');
  return current;
}

function warn(error: unknown): void {
  console.warn('No se pudo abrir la ventana de medios', error);
}

/** Los campos de Blazor se envían al salir de ellos: se avisa del cambio antes de guardar, sin quitar el foco. */
function commitField(active: Element | null): void {
  if (active instanceof HTMLInputElement || active instanceof HTMLTextAreaElement) {
    active.dispatchEvent(new Event('change', { bubbles: true }));
  }
}

const fieldScope = (host: HTMLElement): ParentNode => host.closest('form') ?? document;

function readFields(host: HTMLElement): Fields {
  const fields: Fields = {};
  for (const control of fieldScope(host).querySelectorAll<HTMLInputElement>('[data-draft-field]')) {
    const name = control.dataset.draftField;
    if (!name) continue;
    fields[name] = control.type === 'checkbox' ? String(control.checked) : control.value;
  }
  return fields;
}

function sameFields(a: Fields, b: Fields): boolean {
  const keys = Object.keys(a);
  return keys.length === Object.keys(b).length && keys.every((key) => a[key] === b[key]);
}

function isDirty(f: Form): boolean {
  return f.editor.isDirty() || !sameFields(readFields(f.host), f.savedFields);
}

/** Avisa a .NET solo cuando cambia entre «hay cambios» y «no hay». */
function checkDirty(): void {
  const f = current;
  if (!f) return;
  const dirty = isDirty(f);
  if (dirty === f.dirty) return;
  f.dirty = dirty;
  f.dotNet.invokeMethodAsync('OnDirtyChanged', dirty).catch(() => {
    // Con el circuito caído el aviso no llega; la copia local sigue funcionando.
  });
}

/** Algo ha cambiado: se revisa el estado y se guarda la copia un segundo después. `byPerson`: no lo hizo .NET. */
function touch(byPerson = true): void {
  const f = current;
  if (!f) return;
  if (byPerson && f.watching) {
    f.watching = false;
    f.dotNet.invokeMethodAsync('OnEdited').catch(() => {
      // Con el circuito caído el aviso no llega; el resultado se vuelve a pedir igualmente.
    });
  }
  checkDirty();
  if (f.holdCopy) return;
  f.copy?.schedule((): Content | null => {
    if (!isDirty(f)) return null;
    return { fields: readFields(f.host), body: f.editor.json(), version: f.version };
  });
}
