import { afterEach, beforeEach, describe, expect, test, vi } from 'vitest';
import { DELAY_MS, LocalCopy, MAX_AGE_MS, sweepExpired, type Content } from './copia-local.ts';

const content = (title = 'Título'): Content => ({ fields: { title }, body: '[]', version: 'v1' });
const stored = (key: string) => window.localStorage.getItem(`borrador:${key}`);

beforeEach(() => {
  window.localStorage.clear();
  vi.useFakeTimers();
  vi.setSystemTime(new Date('2026-12-01T10:00:00Z'));
});

afterEach(() => {
  vi.useRealTimers();
  vi.restoreAllMocks();
});

describe('guardar la copia', () => {
  test('guarda un segundo después de dejar de escribir', () => {
    const copy = new LocalCopy('articulo:nuevo:ana');
    copy.schedule(() => content('a'));
    vi.advanceTimersByTime(DELAY_MS - 1);
    expect(stored('articulo:nuevo:ana')).toBeNull();
    copy.schedule(() => content('ab'));
    vi.advanceTimersByTime(DELAY_MS - 1);
    expect(stored('articulo:nuevo:ana')).toBeNull();
    vi.advanceTimersByTime(1);
    expect(copy.read()).toEqual({ ...content('ab'), savedAt: Date.now() });
  });

  test('cada contenido y cada persona tiene su copia', () => {
    new LocalCopy('articulo:1:ana').schedule(() => content('de Ana'));
    new LocalCopy('articulo:1:luis').schedule(() => content('de Luis'));
    vi.advanceTimersByTime(DELAY_MS);
    expect(new LocalCopy('articulo:1:ana').read()?.fields).toEqual({ title: 'de Ana' });
    expect(new LocalCopy('articulo:1:luis').read()?.fields).toEqual({ title: 'de Luis' });
    expect(new LocalCopy('articulo:2:ana').read()).toBeNull();
  });

  test('flush guarda lo pendiente sin esperar', () => {
    const copy = new LocalCopy('k');
    copy.schedule(() => content());
    copy.flush();
    expect(copy.read()?.version).toBe('v1');
    vi.advanceTimersByTime(DELAY_MS);
    expect(copy.read()).not.toBeNull();
  });

  test('sin cambios borra la copia', () => {
    const copy = new LocalCopy('k');
    copy.schedule(() => content());
    copy.flush();
    copy.schedule(() => null);
    vi.advanceTimersByTime(DELAY_MS);
    expect(stored('k')).toBeNull();
  });

  test('clear borra la copia y cancela lo pendiente', () => {
    const copy = new LocalCopy('k');
    copy.schedule(() => content());
    copy.clear();
    vi.advanceTimersByTime(DELAY_MS * 2);
    expect(stored('k')).toBeNull();
  });
});

describe('caducidad', () => {
  test('una copia de hace siete días ya no se ofrece y se borra', () => {
    const copy = new LocalCopy('k');
    copy.schedule(() => content());
    copy.flush();
    vi.advanceTimersByTime(MAX_AGE_MS - 1);
    expect(copy.read()).not.toBeNull();
    vi.advanceTimersByTime(1);
    expect(copy.read()).toBeNull();
    expect(stored('k')).toBeNull();
  });

  test('sweepExpired borra las caducadas de cualquier contenido y las ilegibles, y deja las demás', () => {
    const old = new LocalCopy('viejo');
    old.schedule(() => content());
    old.flush();
    vi.advanceTimersByTime(MAX_AGE_MS + 1);
    const fresh = new LocalCopy('nuevo');
    fresh.schedule(() => content());
    fresh.flush();
    window.localStorage.setItem('borrador:roto', 'no es json');
    window.localStorage.setItem('otra-cosa', 'intacta');

    sweepExpired();
    expect(stored('viejo')).toBeNull();
    expect(stored('roto')).toBeNull();
    expect(fresh.read()).not.toBeNull();
    expect(window.localStorage.getItem('otra-cosa')).toBe('intacta');
  });

  test('una copia con otra forma se descarta', () => {
    window.localStorage.setItem('borrador:k', JSON.stringify({ body: 3, savedAt: Date.now(), fields: {}, version: null }));
    expect(new LocalCopy('k').read()).toBeNull();
    expect(stored('k')).toBeNull();
  });
});

describe('almacenamiento que falla', () => {
  test('lleno: no lanza y no hay copia', () => {
    const real = window.localStorage;
    vi.spyOn(window, 'localStorage', 'get').mockReturnValue({
      getItem: (key: string) => real.getItem(key),
      removeItem: (key: string) => real.removeItem(key),
      setItem: () => { throw new DOMException('lleno', 'QuotaExceededError'); }
    } as unknown as Storage);
    const copy = new LocalCopy('k');
    copy.schedule(() => content());
    expect(() => vi.advanceTimersByTime(DELAY_MS)).not.toThrow();
    expect(copy.read()).toBeNull();
  });

  test('bloqueado: no lanza al leer, guardar, borrar ni limpiar', () => {
    vi.spyOn(window, 'localStorage', 'get').mockImplementation(() => {
      throw new DOMException('bloqueado', 'SecurityError');
    });
    const copy = new LocalCopy('k');
    copy.schedule(() => content());
    expect(() => {
      vi.advanceTimersByTime(DELAY_MS);
      copy.read();
      copy.clear();
      sweepExpired();
    }).not.toThrow();
    expect(copy.read()).toBeNull();
  });
});
