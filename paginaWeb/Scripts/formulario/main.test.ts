import { afterEach, beforeEach, describe, expect, test, vi } from 'vitest';
import { field, write } from '../editor/testing.ts';
import { DELAY_MS } from './copia-local.ts';
import {
  discardDraft, fieldsChanged, findDraft, focusField, markSaved, mountForm, readBody, readForSave, replaceBody, restoreDraftBody,
  settle, unmountForm, watchEdit, type DotNetRef, type FormOptions
} from './main.ts';

const paragraph = (text: string) => ({ type: 'paragraph', text });
const options = (extra: Partial<FormOptions> = {}): FormOptions =>
  ({ draftKey: 'articulo:7:ana', version: 'v1', pickImage: false, pickDocument: false, ...extra });
const stream = (json: string) => ({ arrayBuffer: async () => new TextEncoder().encode(json).buffer as ArrayBuffer });
const stored = () => window.localStorage.getItem('borrador:articulo:7:ana');

function page(extra = ''): { host: HTMLElement; title: HTMLInputElement; featured: HTMLInputElement } {
  document.body.innerHTML = `
    <form>
      <input id="title" data-draft-field="title" value="Mi título">
      <input id="featured" type="checkbox" data-draft-field="featured">
      ${extra}
      <div id="host" data-article-id="7" data-article-blocks="true"></div>
    </form>`;
  return {
    host: document.getElementById('host')!,
    title: document.getElementById('title') as HTMLInputElement,
    featured: document.getElementById('featured') as HTMLInputElement
  };
}

function dotNet(pick?: (method: string) => unknown) {
  const invokeMethodAsync = vi.fn(async (method: string, ..._args: unknown[]): Promise<unknown> => pick?.(method) ?? undefined);
  return { invokeMethodAsync } as unknown as DotNetRef & { invokeMethodAsync: typeof invokeMethodAsync };
}

/** Un almacenamiento que no deja guardar. */
function fullStorage() {
  const real = window.localStorage;
  vi.spyOn(window, 'localStorage', 'get').mockReturnValue({
    getItem: (key: string) => real.getItem(key),
    removeItem: (key: string) => real.removeItem(key),
    key: (index: number) => real.key(index),
    get length() { return real.length; },
    setItem: () => { throw new DOMException('lleno', 'QuotaExceededError'); }
  } as unknown as Storage);
}

const dirtyCalls = (ref: ReturnType<typeof dotNet>) =>
  ref.invokeMethodAsync.mock.calls.filter(([method]) => method === 'OnDirtyChanged').map(([, dirty]) => dirty);

const type = (input: HTMLInputElement, value: string) => {
  input.value = value;
  input.dispatchEvent(new Event('input', { bubbles: true }));
};

async function open(body: unknown[], extra: Partial<FormOptions> = {}, ref = dotNet(), html = '') {
  const dom = page(html);
  await mountForm(dom.host, stream(JSON.stringify(body)), ref, options(extra));
  return { ...dom, ref, cards: () => [...dom.host.querySelectorAll<HTMLElement>('.cbe-block')] };
}

const beforeUnload = () => {
  const event = new Event('beforeunload', { cancelable: true });
  window.dispatchEvent(event);
  return event.defaultPrevented;
};

beforeEach(() => {
  window.localStorage.clear();
  window.sessionStorage.clear();
  vi.useFakeTimers();
  vi.setSystemTime(new Date('2026-12-01T10:00:00Z'));
  document.execCommand = vi.fn(() => true);
  Element.prototype.scrollIntoView = vi.fn();
  vi.stubGlobal('fetch', vi.fn(async () => new Response('[]')));
});

afterEach(() => {
  unmountForm();
  vi.useRealTimers();
  vi.unstubAllGlobals();
  vi.restoreAllMocks();
});

describe('aviso de cambios', () => {
  test('avisa a .NET solo al pasar a «hay cambios» y a «no hay», no en cada tecla', async () => {
    const { title, cards, ref } = await open([paragraph('uno')]);
    expect(dirtyCalls(ref)).toEqual([]);
    type(title, 'Mi título 1');
    type(title, 'Mi título 12');
    write(field(cards()[0]!, 'text'), 'dos');
    write(field(cards()[0]!, 'text'), 'tres');
    expect(dirtyCalls(ref)).toEqual([true]);
    type(title, 'Mi título');
    expect(dirtyCalls(ref)).toEqual([true]);
    write(field(cards()[0]!, 'text'), 'uno');
    expect(dirtyCalls(ref)).toEqual([true, false]);
  });

  test('un cambio en una casilla o en un campo cuenta como cambio', async () => {
    const { featured, ref } = await open([paragraph('uno')]);
    featured.checked = true;
    featured.dispatchEvent(new Event('change', { bubbles: true }));
    expect(dirtyCalls(ref)).toEqual([true]);
  });

  test('el navegador avisa al salir con cambios en un campo o en el cuerpo, y no sin ellos', async () => {
    const { title, cards } = await open([paragraph('uno')]);
    expect(beforeUnload()).toBe(false);
    type(title, 'Otro');
    expect(beforeUnload()).toBe(true);
    type(title, 'Mi título');
    expect(beforeUnload()).toBe(false);
    write(field(cards()[0]!, 'text'), 'dos');
    expect(beforeUnload()).toBe(true);
  });

  test('al confirmarse el guardado deja de avisar', async () => {
    const { title } = await open([paragraph('uno')]);
    type(title, 'Otro');
    readForSave();
    expect(markSaved('v2')).toBe(false);
    expect(beforeUnload()).toBe(false);
    type(title, 'Mi título');
    expect(beforeUnload()).toBe(true);
  });

  test('lo escrito mientras se guardaba sigue sin guardar, con su copia y la versión nueva', async () => {
    const { title, cards, ref } = await open([paragraph('uno')]);
    write(field(cards()[0]!, 'text'), 'a medias');
    readForSave();
    write(field(cards()[0]!, 'text'), 'a medias y el final');
    expect(markSaved('v2')).toBe(true);
    expect(beforeUnload()).toBe(true);
    expect(dirtyCalls(ref).at(-1)).toBe(true);
    expect(JSON.parse(stored()!)).toMatchObject({ body: JSON.stringify([paragraph('a medias y el final')]), version: 'v2' });

    write(field(cards()[0]!, 'text'), 'a medias');
    expect(beforeUnload()).toBe(false);
    expect(dirtyCalls(ref).at(-1)).toBe(false);
    expect(title.value).toBe('Mi título');
  });

  test('un campo cambiado mientras se guardaba sigue sin guardar; lo que repinta el servidor no cuenta', async () => {
    const { title, featured } = await open([paragraph('uno')]);
    type(title, 'Otro');
    readForSave();
    type(title, 'Otro más');
    featured.checked = true; // lo pinta .NET con lo que devolvió el servidor
    expect(markSaved('v2')).toBe(true);
    expect(settle('v2')).toBe(true);
    type(title, 'Otro');
    expect(beforeUnload()).toBe(false);
  });

  test('un cambio de campos hecho desde .NET por la persona mientras se guardaba también queda sin guardar', async () => {
    const { title } = await open([paragraph('uno')]);
    readForSave();
    title.value = 'Elegido en una ventana';
    fieldsChanged();
    expect(markSaved('v2')).toBe(true);
    expect(beforeUnload()).toBe(true);
  });

  test('leer el cuerpo para revisarlo no cambia lo que se está guardando', async () => {
    const { cards } = await open([paragraph('uno')]);
    readForSave();
    write(field(cards()[0]!, 'text'), 'dos');
    readBody();
    expect(markSaved('v2')).toBe(true);
  });

  test('aprobar sin guardar nada acepta lo que pinta el servidor y conserva lo que se haya escrito', async () => {
    const { title, featured } = await open([paragraph('uno')]);
    featured.checked = true;
    expect(settle('v2')).toBe(false);
    expect(beforeUnload()).toBe(false);
    type(title, 'Otro');
    expect(settle('v3')).toBe(true);
    expect(beforeUnload()).toBe(true);
  });

  test('con el circuito caído sigue funcionando', async () => {
    const ref = dotNet();
    ref.invokeMethodAsync.mockRejectedValue(new Error('circuito caído'));
    const { title } = await open([paragraph('uno')], {}, ref);
    type(title, 'Otro');
    await vi.advanceTimersByTimeAsync(DELAY_MS);
    expect(beforeUnload()).toBe(true);
    expect(JSON.parse(stored()!).fields.title).toBe('Otro');
  });
});

describe('copia local', () => {
  test('guarda campos, cuerpo y versión un segundo después, leyéndolos del documento', async () => {
    const { title, featured, cards } = await open([paragraph('uno')]);
    type(title, 'Otro');
    featured.checked = true;
    featured.dispatchEvent(new Event('change', { bubbles: true }));
    write(field(cards()[0]!, 'text'), 'dos');
    expect(stored()).toBeNull();
    vi.advanceTimersByTime(DELAY_MS);
    expect(JSON.parse(stored()!)).toEqual({
      fields: { title: 'Otro', featured: 'true' },
      body: JSON.stringify([paragraph('dos')]),
      version: 'v1',
      savedAt: Date.now()
    });
  });

  test('si se vuelve a lo guardado, no queda copia', async () => {
    const { title } = await open([paragraph('uno')]);
    type(title, 'Otro');
    vi.advanceTimersByTime(DELAY_MS);
    expect(stored()).not.toBeNull();
    type(title, 'Mi título');
    vi.advanceTimersByTime(DELAY_MS);
    expect(stored()).toBeNull();
  });

  test('se borra al guardar bien', async () => {
    const { title } = await open([paragraph('uno')]);
    type(title, 'Otro');
    vi.advanceTimersByTime(DELAY_MS);
    readForSave();
    markSaved('v2');
    expect(stored()).toBeNull();
    vi.advanceTimersByTime(DELAY_MS * 2);
    expect(stored()).toBeNull();
  });

  test('al crear, lo escrito después de guardar pasa a la copia de la dirección nueva y la página puede cambiar', async () => {
    const { title } = await open([paragraph('uno')]);
    type(title, 'Nuevo');
    readForSave();
    type(title, 'Nuevo y algo más');
    expect(markSaved('v1', 'articulo:99:ana')).toBe(false);
    expect(beforeUnload()).toBe(false);
    expect(stored()).toBeNull();
    expect(JSON.parse(window.localStorage.getItem('borrador:articulo:99:ana')!)).toMatchObject({ fields: { title: 'Nuevo y algo más' }, version: 'v1' });
  });

  test('al crear sin escribir nada más, no queda ninguna copia', async () => {
    const { title } = await open([paragraph('uno')]);
    type(title, 'Nuevo');
    vi.advanceTimersByTime(DELAY_MS);
    readForSave();
    markSaved('v1', 'articulo:99:ana');
    expect(window.localStorage.length).toBe(0);
  });

  test('al salir guarda lo que estaba pendiente', async () => {
    const { title } = await open([paragraph('uno')]);
    type(title, 'Otro');
    beforeUnload();
    expect(JSON.parse(stored()!).fields.title).toBe('Otro');
  });

  describe('campos privados', () => {
    const html = '<textarea id="caso" data-draft-field="caso" data-draft-private>Guardado</textarea>';
    const caso = () => document.getElementById('caso') as HTMLInputElement;
    const tab = () => window.sessionStorage.getItem('borrador:articulo:7:ana');
    const openPrivate = () => open([paragraph('uno')], {}, dotNet(), html);

    test('no se escriben en localStorage: solo en la pestaña, y se recuperan al volver', async () => {
      const { title } = await openPrivate();
      type(title, 'Otro');
      type(caso(), 'Chalet de Marta');
      vi.advanceTimersByTime(DELAY_MS);
      expect(stored()).not.toContain('Marta');
      expect(stored()).not.toContain('caso');
      expect(tab()).toContain('Marta');
      unmountForm();
      await openPrivate();
      expect(findDraft()?.fields).toMatchObject({ title: 'Otro', caso: 'Chalet de Marta' });
    });

    test('al cerrar la pestaña se pierden y lo demás se recupera, sin tocar lo guardado', async () => {
      const { title } = await openPrivate();
      type(title, 'Otro');
      type(caso(), 'Chalet de Marta');
      unmountForm();
      window.sessionStorage.clear();
      await openPrivate();
      const draft = findDraft();
      expect(draft?.fields.title).toBe('Otro');
      expect(draft?.fields).not.toHaveProperty('caso');
    });

    test('si se sale en otra pestaña, lo que se siga escribiendo aquí ya no guarda lo privado', async () => {
      const { title } = await openPrivate();
      type(caso(), 'Chalet de Marta');
      vi.advanceTimersByTime(DELAY_MS);
      window.localStorage.setItem('panel:salida', String(Date.now()));
      type(title, 'Otro');
      vi.advanceTimersByTime(DELAY_MS);
      expect(stored()).toContain('Otro');
      expect(tab()).toBeNull();
    });

    test('si solo cambió lo privado y ya no está, no se ofrece nada', async () => {
      await openPrivate();
      type(caso(), 'Chalet de Marta');
      unmountForm();
      window.sessionStorage.clear();
      await openPrivate();
      expect(findDraft()).toBeNull();
      expect(stored()).toBeNull();
    });

    test('se borran al guardar y al descartar', async () => {
      await openPrivate();
      type(caso(), 'Chalet de Marta');
      vi.advanceTimersByTime(DELAY_MS);
      readForSave();
      markSaved('v2');
      expect(tab()).toBeNull();
      type(caso(), 'Otro caso');
      unmountForm();
      await openPrivate();
      expect(findDraft()).not.toBeNull();
      discardDraft();
      expect(tab()).toBeNull();
    });

    test('al abrir un formulario se quitan de las copias antiguas, de cualquier artículo', async () => {
      const old = (title: string) => JSON.stringify({ fields: { title, caso: 'Chalet de Marta' }, body: '[]', version: 'v1', savedAt: Date.now() });
      window.localStorage.setItem('borrador:articulo:8:ana', old('Ocho'));
      await openPrivate();
      const left = window.localStorage.getItem('borrador:articulo:8:ana');
      expect(left).not.toContain('Marta');
      expect(JSON.parse(left!).fields).toEqual({ title: 'Ocho' });
    });
  });

  test('sin clave no hay copia', async () => {
    const { title } = await open([paragraph('uno')], { draftKey: null });
    type(title, 'Otro');
    vi.advanceTimersByTime(DELAY_MS);
    expect(window.localStorage.length).toBe(0);
    expect(findDraft()).toBeNull();
  });

  test('con el almacenamiento lleno el formulario sigue funcionando', async () => {
    fullStorage();
    const { title, ref } = await open([paragraph('uno')]);
    type(title, 'Otro');
    expect(() => vi.advanceTimersByTime(DELAY_MS)).not.toThrow();
    expect(dirtyCalls(ref)).toEqual([true]);
  });
});

describe('recuperar la copia', () => {
  async function leaveDraft(version = 'v1') {
    const first = await open([paragraph('uno')], { version });
    type(first.title, 'Escrito sin guardar');
    write(field(first.cards()[0]!, 'text'), 'cuerpo sin guardar');
    vi.advanceTimersByTime(DELAY_MS);
    unmountForm();
  }

  test('al volver a abrir ofrece la copia con sus campos y su fecha', async () => {
    await leaveDraft();
    await open([paragraph('uno')]);
    expect(findDraft()).toEqual({
      fields: { title: 'Escrito sin guardar', featured: 'false' },
      savedAt: '2026-12-01T10:00:01.000Z',
      serverChanged: false
    });
  });

  test('dice si el contenido cambió en el servidor desde la copia', async () => {
    await leaveDraft('v1');
    await open([paragraph('uno')], { version: 'v2' });
    expect(findDraft()?.serverChanged).toBe(true);
  });

  test('restaura el cuerpo de la copia y vuelve a contarlo como cambio', async () => {
    await leaveDraft();
    const { cards, ref } = await open([paragraph('uno')]);
    findDraft();
    expect(restoreDraftBody()).toBe(true);
    expect(cards()).toHaveLength(1);
    expect(field(cards()[0]!, 'text').innerHTML).toBe('cuerpo sin guardar');
    expect(dirtyCalls(ref)).toEqual([true]);
  });

  test('si la copia es igual a lo guardado, no la ofrece y la borra', async () => {
    await leaveDraft();
    const { title, cards } = await open([paragraph('cuerpo sin guardar')]);
    title.value = 'Escrito sin guardar';
    unmountForm();
    await mountForm(
      document.getElementById('host')!, stream(JSON.stringify([paragraph('cuerpo sin guardar')])), dotNet(), options());
    expect(cards()).toHaveLength(1);
    expect(findDraft()).toBeNull();
    expect(stored()).toBeNull();
  });

  test('mientras se decide, escribir no pisa la copia', async () => {
    await leaveDraft();
    const { title } = await open([paragraph('uno')]);
    findDraft();
    type(title, 'Algo nuevo');
    vi.advanceTimersByTime(DELAY_MS);
    expect(JSON.parse(stored()!).fields.title).toBe('Escrito sin guardar');
  });

  test('guardar sin haber decidido no borra la copia: se puede recuperar entera después', async () => {
    await leaveDraft();
    const { title, cards } = await open([paragraph('uno')]);
    findDraft();
    type(title, 'Algo nuevo');
    readForSave();
    expect(markSaved('v2')).toBe(false);
    expect(JSON.parse(stored()!).fields.title).toBe('Escrito sin guardar');
    expect(restoreDraftBody()).toBe(true);
    expect(field(cards()[0]!, 'text').innerHTML).toBe('cuerpo sin guardar');
  });

  test('tras guardar sin decidir, lo que se escribe después vuelve a tener copia y la anterior se sigue pudiendo recuperar', async () => {
    await leaveDraft();
    const { title, cards } = await open([paragraph('uno')]);
    findDraft();
    type(title, 'Versión 1');
    readForSave();
    markSaved('v2');
    type(title, 'Versión 2 sin guardar');
    vi.advanceTimersByTime(DELAY_MS);
    expect(JSON.parse(stored()!).fields.title).toBe('Versión 2 sin guardar');
    expect(restoreDraftBody()).toBe(true);
    expect(field(cards()[0]!, 'text').innerHTML).toBe('cuerpo sin guardar');
  });

  test('descartar guarda en la copia lo que se escribió mientras se decidía', async () => {
    await leaveDraft();
    const { title } = await open([paragraph('uno')]);
    findDraft();
    type(title, 'Escrito mientras se decide');
    discardDraft();
    vi.advanceTimersByTime(DELAY_MS);
    expect(JSON.parse(stored()!).fields.title).toBe('Escrito mientras se decide');
  });

  test('descartar la borra y vuelve a guardar lo que se escriba', async () => {
    await leaveDraft();
    const { title } = await open([paragraph('uno')]);
    findDraft();
    discardDraft();
    expect(stored()).toBeNull();
    type(title, 'Algo nuevo');
    vi.advanceTimersByTime(DELAY_MS);
    expect(JSON.parse(stored()!).fields.title).toBe('Algo nuevo');
  });

  test('tras recuperar los campos, fieldsChanged los cuenta como cambio y los guarda', async () => {
    const { title, ref } = await open([paragraph('uno')]);
    title.value = 'Recuperado';
    fieldsChanged();
    expect(dirtyCalls(ref)).toEqual([true]);
    vi.advanceTimersByTime(DELAY_MS);
    expect(JSON.parse(stored()!).fields.title).toBe('Recuperado');
  });

  test('una copia de hace más de siete días no se ofrece', async () => {
    await leaveDraft();
    vi.setSystemTime(Date.now() + 7 * 24 * 60 * 60 * 1000);
    await open([paragraph('uno')]);
    expect(findDraft()).toBeNull();
    expect(stored()).toBeNull();
  });
});

describe('cuerpo y ventanas de medios', () => {
  test('lee el cuerpo en bytes y lo reemplaza desde un flujo', async () => {
    const { cards } = await open([paragraph('uno')]);
    // Blazor crea el flujo con lo que devuelve la función y solo admite bytes.
    const bytes = readBody();
    expect(bytes.buffer instanceof ArrayBuffer).toBe(true);
    expect(JSON.parse(new TextDecoder().decode(bytes))).toEqual([paragraph('uno')]);

    expect(await replaceBody(stream(JSON.stringify([paragraph('uno'), paragraph('ñandú')])))).toBe(true);
    expect(cards()).toHaveLength(2);
    expect(await replaceBody(stream('no es json'))).toBe(false);
  });

  test('atiende las ventanas de imágenes y documentos con las funciones de window y las retira al desmontar', async () => {
    const picked = { id: 'i1', url: '/uploads/a.webp', alt: 'Un tejado' };
    const ref = dotNet((method) => (method === 'PickImage' ? picked : { id: 'd1', title: 'Guía' }));
    await open([paragraph('uno')], { pickImage: true, pickDocument: true }, ref);

    const image = vi.fn();
    window.openMediaLibraryModalForInline!(image);
    const document = vi.fn();
    window.openDocumentPicker!(document);
    await vi.advanceTimersByTimeAsync(0);
    expect(image).toHaveBeenCalledWith(picked);
    expect(document).toHaveBeenCalledWith({ id: 'd1', title: 'Guía' });
    expect(ref.invokeMethodAsync).toHaveBeenCalledWith('PickImage', '7');

    unmountForm();
    expect(window.openMediaLibraryModalForInline).toBeUndefined();
    expect(window.openDocumentPicker).toBeUndefined();
  });

  test('si se cierra la ventana sin elegir, no se llama a nadie', async () => {
    const ref = dotNet(() => null);
    await open([paragraph('uno')], { pickImage: true }, ref);
    const image = vi.fn();
    window.openMediaLibraryModalForInline!(image);
    await vi.advanceTimersByTimeAsync(0);
    expect(image).not.toHaveBeenCalled();
  });

  test('sin quien las atienda no toca las funciones de window', async () => {
    await open([paragraph('uno')]);
    expect(window.openMediaLibraryModalForInline).toBeUndefined();
    expect(window.openDocumentPicker).toBeUndefined();
  });
});

describe('guardar con el teclado', () => {
  const press = (init: KeyboardEventInit) => {
    const event = new KeyboardEvent('keydown', { key: 's', bubbles: true, cancelable: true, ...init });
    document.body.dispatchEvent(event);
    return event;
  };
  const saves = (ref: ReturnType<typeof dotNet>) =>
    ref.invokeMethodAsync.mock.calls.filter(([method]) => method === 'RequestSave').length;

  test('Ctrl+S y Cmd+S piden guardar y no abren el guardado del navegador', async () => {
    const { ref } = await open([paragraph('uno')], { save: true });
    expect(press({ ctrlKey: true }).defaultPrevented).toBe(true);
    expect(press({ metaKey: true }).defaultPrevented).toBe(true);
    expect(saves(ref)).toBe(2);
  });

  test('antes de guardar avisa del cambio pendiente del campo en el que se está escribiendo', async () => {
    const { title } = await open([paragraph('uno')], { save: true });
    const changed = vi.fn();
    title.addEventListener('change', changed);
    title.focus();
    press({ ctrlKey: true });
    expect(changed).toHaveBeenCalledOnce();
    expect(document.activeElement).toBe(title);
  });

  test('con otras teclas, con una ventana abierta o sin pedirlo no hace nada', async () => {
    const { ref } = await open([paragraph('uno')], { save: true });
    expect(press({ ctrlKey: true, key: 'a' }).defaultPrevented).toBe(false);
    expect(press({ ctrlKey: true, shiftKey: true }).defaultPrevented).toBe(false);
    expect(press({}).defaultPrevented).toBe(false);
    const dialog = document.body.appendChild(document.createElement('dialog'));
    dialog.setAttribute('open', '');
    expect(press({ ctrlKey: true }).defaultPrevented).toBe(false);
    dialog.remove();
    expect(saves(ref)).toBe(0);

    const other = await open([paragraph('dos')]);
    expect(press({ ctrlKey: true }).defaultPrevented).toBe(false);
    expect(saves(other.ref)).toBe(0);
  });

  test('desmontar quita el atajo', async () => {
    await open([paragraph('uno')], { save: true });
    unmountForm();
    expect(press({ ctrlKey: true }).defaultPrevented).toBe(false);
  });
});

describe('avisar de la próxima edición', () => {
  const edits = (ref: ReturnType<typeof dotNet>) =>
    ref.invokeMethodAsync.mock.calls.filter(([method]) => method === 'OnEdited').length;

  test('sin pedirlo no avisa', async () => {
    const { ref, title } = await open([paragraph('uno')]);
    type(title, 'Otro');
    expect(edits(ref)).toBe(0);
  });

  test('avisa una sola vez, con la primera edición de un campo', async () => {
    const { ref, title } = await open([paragraph('uno')]);
    watchEdit();
    type(title, 'Otro');
    type(title, 'Otro más');
    expect(edits(ref)).toBe(1);
  });

  test('un cambio de campos hecho desde .NET no cuenta como edición', async () => {
    const { ref } = await open([paragraph('uno')]);
    watchEdit();
    fieldsChanged();
    expect(edits(ref)).toBe(0);
  });

  test('vuelve a avisar si se pide otra vez, también con una edición del cuerpo', async () => {
    const { ref, cards } = await open([paragraph('uno')]);
    watchEdit();
    write(field(cards()[0]!, 'text'), 'cambiado');
    expect(edits(ref)).toBe(1);
    watchEdit();
    write(field(cards()[0]!, 'text'), 'otra vez');
    expect(edits(ref)).toBe(2);
  });
});

describe('llevar al campo', () => {
  test('enfoca el control y lo centra', async () => {
    const { title } = await open([paragraph('uno')]);
    expect(focusField('title')).toBe(true);
    expect(document.activeElement).toBe(title);
    expect(Element.prototype.scrollIntoView).toHaveBeenCalledWith({ block: 'center' });
  });

  test('con un id que no existe devuelve false', async () => {
    await open([paragraph('uno')]);
    expect(focusField('no-hay')).toBe(false);
  });
});

describe('desmontar', () => {
  test('retira el aviso de salida y deja el contenedor vacío', async () => {
    const { host, title } = await open([paragraph('uno')]);
    type(title, 'Otro');
    unmountForm();
    expect(beforeUnload()).toBe(false);
    expect(host.childElementCount).toBe(0);
  });

  test('montar otro formulario desmonta el anterior, y un desmontaje tardío no toca al nuevo', async () => {
    const first = await open([paragraph('uno')]);
    const second = await open([paragraph('dos')]);
    unmountForm(first.host);
    expect(second.cards()).toHaveLength(1);
    expect(second.host.childElementCount).toBeGreaterThan(0);
  });
});
