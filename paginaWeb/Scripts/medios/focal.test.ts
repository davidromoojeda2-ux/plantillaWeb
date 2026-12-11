import { afterEach, describe, expect, test, vi } from 'vitest';
import { moveByKey, mountFocalPicker, pointFrom } from './focal.ts';
import { unmount } from './registry.ts';

const rect = { left: 100, top: 50, width: 200, height: 100 };

describe('pointFrom', () => {
  test('da el porcentaje de la imagen bajo el puntero', () => {
    expect(pointFrom(rect, 200, 100)).toEqual({ x: 50, y: 50 });
    expect(pointFrom(rect, 120, 140)).toEqual({ x: 10, y: 90 });
  });

  test('no sale de 0 a 100 aunque se arrastre fuera', () => {
    expect(pointFrom(rect, 0, 999)).toEqual({ x: 0, y: 100 });
    expect(pointFrom(rect, 999, 0)).toEqual({ x: 100, y: 0 });
  });

  test('una imagen sin tamaño cae al centro', () => {
    expect(pointFrom({ left: 0, top: 0, width: 0, height: 0 }, 5, 5)).toEqual({ x: 50, y: 50 });
  });
});

describe('moveByKey', () => {
  test('las flechas mueven un punto y con Mayús diez', () => {
    expect(moveByKey({ x: 40, y: 60 }, 'ArrowRight', false)).toEqual({ x: 41, y: 60 });
    expect(moveByKey({ x: 40, y: 60 }, 'ArrowUp', true)).toEqual({ x: 40, y: 50 });
  });

  test('sin punto elegido parte del centro', () => {
    expect(moveByKey(null, 'ArrowLeft', false)).toEqual({ x: 49, y: 50 });
  });

  test('no pasa de los bordes ni responde a otras teclas', () => {
    expect(moveByKey({ x: 0, y: 100 }, 'ArrowLeft', true)).toEqual({ x: 0, y: 100 });
    expect(moveByKey({ x: 0, y: 100 }, 'ArrowDown', true)).toEqual({ x: 0, y: 100 });
    expect(moveByKey({ x: 10, y: 10 }, 'Tab', false)).toBeNull();
  });
});

describe('mountFocalPicker', () => {
  afterEach(() => { unmount('f1'); document.body.innerHTML = ''; });

  function mount(x?: string, y?: string) {
    document.body.innerHTML = `<div id="picker" tabindex="0" ${x ? `data-x="${x}" data-y="${y}"` : ''}></div>`;
    const el = document.getElementById('picker')!;
    el.getBoundingClientRect = () => ({ ...rect, right: 300, bottom: 150, x: 100, y: 50, toJSON: () => ({}) });
    const sent: number[][] = [];
    mountFocalPicker('f1', el, { invokeMethodAsync: vi.fn(async (_m: string, ...a: unknown[]) => { sent.push(a as number[]); }) });
    return { el, sent };
  }

  test('una flecha avisa del nuevo punto y no deja que la página se desplace', async () => {
    const { el, sent } = mount('40', '60');
    const event = new KeyboardEvent('keydown', { key: 'ArrowRight', cancelable: true });

    el.dispatchEvent(event);
    await vi.waitFor(() => expect(sent).toHaveLength(1));

    expect(sent[0]).toEqual([41, 60]);
    expect(event.defaultPrevented).toBe(true);
    expect(el.dataset.x).toBe('41');
  });

  test('una tecla que no mueve nada se deja pasar', () => {
    const { el } = mount('40', '60');
    const event = new KeyboardEvent('keydown', { key: 'Tab', cancelable: true });

    el.dispatchEvent(event);

    expect(event.defaultPrevented).toBe(false);
  });

  test('pulsar sobre la imagen elige ese punto', async () => {
    const { el, sent } = mount();

    el.dispatchEvent(Object.assign(new Event('pointerdown'), { button: 0, pointerId: 1, clientX: 150, clientY: 75 }));
    await vi.waitFor(() => expect(sent).toHaveLength(1));

    expect(sent[0]).toEqual([25, 25]);
  });

  test('al desmontar deja de responder', async () => {
    const { el, sent } = mount('40', '60');

    unmount('f1');
    el.dispatchEvent(new KeyboardEvent('keydown', { key: 'ArrowRight' }));

    expect(sent).toHaveLength(0);
  });
});
