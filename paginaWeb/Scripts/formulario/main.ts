import { readConfig } from '../editor/config.ts';
import type { ValidationIssue } from '../editor/issues.ts';
import type { PickedDocument, PickedImage } from '../editor/libraries.ts';
import { mount, type EditorHandle } from '../editor/mount.ts';
import { LocalCopy, sweepExpired, type Content, type Draft, type Fields } from './copia-local.ts';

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
  /** Lo último que se leyó para guardar. Al confirmarse el guardado, eso es lo guardado, no lo que haya entonces en pantalla. */
  sent: { body: string; fields: Fields } | null;
  /** Campos que la persona cambió después de esa lectura: lo que el servidor repinte en los demás no es un cambio. */
  touched: Set<string>;
  /** Se avisará a .NET de la próxima edición (una sola vez). */
  watching: boolean;
  /** Hay una copia pendiente de recuperar o descartar: no se pisa hasta el primer guardado. */
  holdCopy: boolean;
  /** Esa copia, mientras se ofrece: después de guardar, lo nuevo vuelve a tener copia y ella se sigue pudiendo recuperar. */
  pending: Draft | null;
  stop: AbortController;
}

let current: Form | null = null;

export async function mountForm(
  host: HTMLElement, stream: StreamRef, dotNet: DotNetRef, options: FormOptions
): Promise<void> {
  unmountForm();
  const json = new TextDecoder().decode(await stream.arrayBuffer());
  const config = readConfig(host);
  const names = privateNames(host);
  sweepExpired(Date.now, (name) => names.has(name));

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
    sent: null,
    touched: new Set(),
    watching: false,
    holdCopy: false,
    pending: null,
    stop
  };
  current = form;

  const onField = (event: Event) => {
    const name = (event.target as Element).closest?.<HTMLElement>('[data-draft-field]')?.dataset.draftField;
    if (!name) return;
    form.touched.add(name);
    touch();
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

/** Igual, para guardarlo: recuerda lo que se envía, porque se puede seguir escribiendo mientras el servidor guarda. */
export function readForSave(): Uint8Array {
  const f = form();
  // Lo que se está escribiendo en un campo llega a .NET antes de que arme el guardado.
  if (document.activeElement?.closest('[data-draft-field]')) commitField(document.activeElement);
  f.sent = { body: f.editor.json(), fields: readFields(f.host) };
  f.touched.clear();
  return new TextEncoder().encode(f.sent.body);
}

export async function replaceBody(stream: StreamRef): Promise<boolean> {
  const json = new TextDecoder().decode(await stream.arrayBuffer());
  return form().editor.replaceBlocks(json);
}

/**
 * El servidor guardó lo que leyó `readForSave`. Lo escrito después sigue sin guardar, con su copia local. Devuelve si queda algo.
 * Con `nextKey` (se acaba de crear y la página va a cambiar a su dirección), lo que quede pasa a la copia de esa dirección.
 * Una copia anterior que aún se ofrece recuperar se sigue pudiendo recuperar: queda en memoria, y guardada hasta que haya algo
 * más nuevo que guardar.
 */
export function markSaved(version: string | null, nextKey: string | null = null): boolean {
  const f = form();
  if (f.sent) {
    f.savedBody = f.sent.body;
    f.savedFields = f.sent.fields;
    f.sent = null;
    f.editor.markSaved(f.savedBody);
  }
  // Con lo guardado ya en el servidor, lo que se escriba desde ahora necesita su copia más que la anterior, que sigue en memoria.
  f.holdCopy = false;
  const pending = settle(version);
  if (nextKey === null) return pending;

  if (!f.pending) f.copy?.clear();
  f.pending = null;
  f.copy = new LocalCopy(nextKey);
  if (pending) {
    const content = contentOf(f);
    f.copy.schedule(() => content);
    f.copy.flush();
  }
  // Ya está a salvo en su copia: al cambiar de página no hace falta avisar.
  f.savedBody = f.editor.json();
  f.savedFields = readFields(f.host);
  f.editor.markSaved(f.savedBody);
  return f.dirty = false;
}

/**
 * Lo que el servidor cambió al guardar o aprobar ya está pintado (estado, fecha…): en los campos que nadie tocó mientras tanto,
 * eso es lo guardado. Devuelve si queda algo sin guardar; no avisa a .NET, que es quien llama.
 */
export function settle(version: string | null): boolean {
  const f = form();
  f.version = version;
  const now = readFields(f.host);
  for (const name of new Set([...Object.keys(now), ...Object.keys(f.savedFields)])) {
    if (f.touched.has(name)) continue;
    if (name in now) f.savedFields[name] = now[name]!;
    else delete f.savedFields[name];
  }

  f.dirty = isDirty(f);
  if (!f.holdCopy) {
    if (f.dirty) scheduleCopy(f);
    else if (!f.pending) f.copy?.clear(); // la que se ofrece sigue ahí hasta que haya algo más nuevo que guardar
  }
  return f.dirty;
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
  const f = form();
  const known = f.sent?.fields ?? f.savedFields;
  for (const [name, value] of Object.entries(readFields(f.host))) {
    if (known[name] !== value) f.touched.add(name);
  }
  touch(false);
}

/** La copia local si difiere de lo guardado. Mientras se decide, no se pisa. */
export function findDraft(): DraftInfo | null {
  const f = form();
  const draft = f.copy?.read();
  if (!draft) return null;
  // Los campos privados se pierden al cerrar la pestaña: que falten no es un cambio.
  const fields = { ...draft.fields };
  for (const name of privateNames(f.host)) {
    if (!(name in fields) && name in f.savedFields) fields[name] = f.savedFields[name]!;
  }
  if (draft.body === f.savedBody && sameFields(fields, f.savedFields)) {
    f.copy?.clear();
    return null;
  }
  f.holdCopy = true;
  f.pending = draft;
  return { fields: draft.fields, savedAt: new Date(draft.savedAt).toISOString(), serverChanged: draft.version !== f.version };
}

/** Pone el cuerpo de la copia en el editor. Los campos los recupera quien los pintó. */
export function restoreDraftBody(): boolean {
  const f = form();
  const draft = f.pending ?? f.copy?.read();
  f.holdCopy = false;
  f.pending = null;
  if (!draft) return false;
  return f.editor.replaceBlocks(draft.body);
}

export function discardDraft(): void {
  const f = form();
  f.holdCopy = false;
  f.pending = null;
  f.copy?.clear();
  // Lo escrito mientras se decidía no tenía copia: ahora sí.
  if (isDirty(f)) scheduleCopy(f);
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

/** Campos con `data-draft-private`: pueden llevar datos de otra persona y no se guardan en `localStorage`. */
const privateNames = (host: HTMLElement): Set<string> => new Set(
  [...fieldScope(host).querySelectorAll<HTMLElement>('[data-draft-field][data-draft-private]')].map((control) => control.dataset.draftField!));

/** Lo que se guarda en la copia, con los campos privados aparte. */
function contentOf(f: Form): Content {
  const fields = readFields(f.host);
  const privateFields: Fields = {};
  for (const name of privateNames(f.host)) {
    if (!(name in fields)) continue;
    privateFields[name] = fields[name]!;
    delete fields[name];
  }
  return { fields, body: f.editor.json(), version: f.version, privateFields };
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
  if (!f.holdCopy) scheduleCopy(f);
}

function scheduleCopy(f: Form): void {
  f.copy?.schedule((): Content | null => isDirty(f) ? contentOf(f) : null);
}
