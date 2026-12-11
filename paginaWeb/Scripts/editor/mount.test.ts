import { afterEach, beforeEach, describe, expect, test, vi } from 'vitest';
import { readConfig } from './config.ts';
import { mount, type EditorHandle, type EditorHooks } from './mount.ts';
import { blockAction, button, field, press, snackbar, write } from './testing.ts';

const paragraph = (text: string) => ({ type: 'paragraph', text });
const handles: EditorHandle[] = [];

function newHost(): HTMLElement {
  const host = document.createElement('div');
  host.dataset.articleBlocks = 'true';
  document.body.append(host);
  return host;
}

function start(blocks: unknown[], hooks: EditorHooks = {}, host = newHost()) {
  const handle = mount(host, JSON.stringify(blocks), readConfig(host), hooks);
  handles.push(handle);
  return { host, handle, cards: () => [...host.querySelectorAll<HTMLElement>('.cbe-block')] };
}

/** Anota los oyentes que el editor añade a la ventana y al documento. */
function trackListeners() {
  const added: { type: string; signal: AbortSignal | undefined }[] = [];
  for (const target of [window, document]) {
    const add = target.addEventListener.bind(target) as (...args: unknown[]) => void;
    vi.spyOn(target, 'addEventListener').mockImplementation(((type: string, listener: unknown, options?: unknown) => {
      const signal = typeof options === 'object' && options ? (options as AddEventListenerOptions).signal : undefined;
      added.push({ type, signal });
      add(type, listener, options);
    }) as typeof target.addEventListener);
  }
  return added;
}

beforeEach(() => {
  document.body.innerHTML = '';
  document.execCommand = vi.fn(() => true);
  Element.prototype.scrollIntoView = vi.fn();
  vi.stubGlobal('fetch', vi.fn(async () => new Response('[]')));
});

afterEach(() => {
  while (handles.length) handles.pop()!.dispose();
  vi.unstubAllGlobals();
  vi.restoreAllMocks();
});

describe('montar el editor', () => {
  test('monta, deja escribir y devuelve los bloques como JSON', () => {
    const { cards, handle } = start([paragraph('uno'), paragraph('dos')]);
    expect(cards()).toHaveLength(2);
    write(field(cards()[1]!, 'text'), 'dos y medio');
    expect(JSON.parse(handle.json())).toEqual([paragraph('uno'), paragraph('dos y medio')]);
  });

  test('el cuerpo vacío arranca con un párrafo', () => {
    const { cards, handle } = start([]);
    expect(cards()).toHaveLength(1);
    expect(JSON.parse(handle.json())).toEqual([paragraph('')]);
  });

  test('lee el texto alternativo de una imagen aunque no se pulse otra tecla', () => {
    const { cards, handle } = start([{ type: 'image', imageId: 'i1', url: null, alt: '', caption: null, credit: null }]);
    write(field(cards()[0]!, 'alt'), 'Un tejado');
    expect(JSON.parse(handle.json())[0].alt).toBe('Un tejado');
    expect(handle.isDirty()).toBe(true);
  });
});

describe('desmontar el editor', () => {
  test('retira todos los oyentes de la ventana y del documento', () => {
    const added = trackListeners();
    const { handle } = start([paragraph('uno')]);
    expect(added.length).toBeGreaterThan(0);
    expect(added.every((item) => item.signal !== undefined && !item.signal.aborted)).toBe(true);

    handle.dispose();
    expect(added.every((item) => item.signal!.aborted)).toBe(true);
  });

  test('no deja nada en el cuerpo de la página ni en el contenedor', () => {
    const { host, handle, cards } = start([paragraph('uno')]);
    button(cards()[0]!, 'Opciones del bloque').click();
    expect(document.querySelector('.cbe-inserter-menu')).not.toBeNull();
    handle.replaceBlocks(JSON.stringify([paragraph('nuevo')]));
    expect(document.querySelector('.cbe-snackbar')).not.toBeNull();

    handle.dispose();
    expect(host.childElementCount).toBe(0);
    expect(document.querySelector('.cbe-inserter-menu, .cbe-snackbar, .cbe-inline-toolbar')).toBeNull();
    expect(document.body.classList.contains('cbe-modal-open')).toBe(false);
  });

  test('cierra la biblioteca básica de imágenes', async () => {
    const { handle, cards } = start([{ type: 'image', imageId: null, url: null, alt: '', caption: null, credit: null }]);
    button(cards()[0]!, 'Biblioteca').click();
    expect(document.querySelector('.cbe-media-overlay')).not.toBeNull();
    expect(document.body.classList.contains('cbe-modal-open')).toBe(true);

    handle.dispose();
    expect(document.querySelector('.cbe-media-overlay')).toBeNull();
    expect(document.body.classList.contains('cbe-modal-open')).toBe(false);
  });

  test('desmontar dos veces no falla y no avisa de cambios después', () => {
    const onChange = vi.fn();
    const { handle, cards } = start([paragraph('uno')], { onChange });
    const input = field(cards()[0]!, 'text');
    handle.dispose();
    handle.dispose();
    write(input, 'tarde');
    expect(onChange).not.toHaveBeenCalled();
  });

  test('se puede volver a montar en el mismo contenedor', () => {
    const first = start([paragraph('uno')]);
    first.handle.dispose();
    const second = start([paragraph('otro')], {}, first.host);
    expect(second.cards()).toHaveLength(1);
    expect(second.host.querySelectorAll('[data-cbe-canvas]')).toHaveLength(1);
    expect(JSON.parse(second.handle.json())).toEqual([paragraph('otro')]);
  });

  test('dos editores seguidos: solo responde el último a los atajos', async () => {
    const a = start([paragraph('a')]);
    await blockAction(a.cards()[0]!, 'Duplicar bloque');
    expect(a.cards()).toHaveLength(2);
    a.handle.dispose();

    const b = start([paragraph('b')]);
    await blockAction(b.cards()[0]!, 'Duplicar bloque');
    expect(b.cards()).toHaveLength(2);

    press(document.body, 'z', { ctrlKey: true });
    expect(b.cards()).toHaveLength(1);
    expect(JSON.parse(a.handle.json())).toHaveLength(2);
  });
});

describe('cambios y guardado', () => {
  test('avisa de «hay cambios» una sola vez y no en cada tecla', () => {
    const onDirtyChange = vi.fn();
    const onChange = vi.fn();
    const { handle, cards } = start([paragraph('uno')], { onDirtyChange, onChange });
    expect(handle.isDirty()).toBe(false);
    const input = field(cards()[0]!, 'text');
    write(input, 'u');
    write(input, 'un');
    write(input, 'uno y');
    expect(onChange).toHaveBeenCalledTimes(3);
    expect(onDirtyChange.mock.calls).toEqual([[true]]);
    expect(handle.isDirty()).toBe(true);
  });

  test('markSaved deja el cuerpo sin cambios y avisa', () => {
    const onDirtyChange = vi.fn();
    const { handle, cards } = start([paragraph('uno')], { onDirtyChange });
    write(field(cards()[0]!, 'text'), 'dos');
    handle.markSaved();
    expect(handle.isDirty()).toBe(false);
    expect(onDirtyChange.mock.calls).toEqual([[true], [false]]);
    write(field(cards()[0]!, 'text'), 'uno');
    expect(handle.isDirty()).toBe(true);
  });

  test('volver al texto guardado quita los cambios', () => {
    const { handle, cards } = start([paragraph('uno')]);
    const input = field(cards()[0]!, 'text');
    write(input, 'dos');
    write(input, 'uno');
    expect(handle.isDirty()).toBe(false);
  });

  test('replaceBlocks sustituye el cuerpo, cuenta como cambio y se puede deshacer', () => {
    const onDirtyChange = vi.fn();
    const { handle, cards } = start([paragraph('viejo')], { onDirtyChange });
    expect(handle.replaceBlocks(JSON.stringify([paragraph('nuevo'), { type: 'desconocido' }]))).toBe(true);
    expect(JSON.parse(handle.json())).toEqual([paragraph('nuevo')]);
    expect(handle.isDirty()).toBe(true);
    expect(onDirtyChange.mock.calls).toEqual([[true]]);
    button(snackbar(), 'Deshacer').click();
    expect(cards()).toHaveLength(1);
    expect(JSON.parse(handle.json())).toEqual([paragraph('viejo')]);
    expect(handle.isDirty()).toBe(false);
  });

  test('replaceBlocks rechaza lo que no es una lista de bloques', () => {
    const { handle } = start([paragraph('uno')]);
    expect(handle.replaceBlocks('no es json')).toBe(false);
    expect(handle.replaceBlocks('{"type":"paragraph"}')).toBe(false);
    expect(JSON.parse(handle.json())).toEqual([paragraph('uno')]);
    expect(handle.isDirty()).toBe(false);
  });

  test('marca las observaciones, lleva al bloque y quita las marcas', () => {
    const { handle, cards } = start([paragraph('a'), paragraph('b')]);
    handle.markIssues([{ severity: 'error', message: 'Falta algo', blockIndexes: [1] }]);
    expect(cards()[1]!.classList.contains('has-issue-error')).toBe(true);
    expect(handle.focusBlock(1)).toBe(true);
    expect(handle.focusBlock(7)).toBe(false);
    handle.clearIssueMarks();
    expect(document.querySelector('.cbe-block-issue')).toBeNull();
  });
});
