// Punto focal: se elige con el ratón, con el dedo o con las flechas del teclado.
import { register, type DotNetRef } from './registry.ts';

export interface Focal {
  x: number;
  y: number;
}

const clamp = (value: number): number => Math.min(100, Math.max(0, Math.round(value)));

/** Porcentaje de la imagen que hay bajo el puntero. */
export function pointFrom(rect: { left: number; top: number; width: number; height: number }, clientX: number, clientY: number): Focal {
  if (rect.width <= 0 || rect.height <= 0) return { x: 50, y: 50 };
  return { x: clamp(((clientX - rect.left) / rect.width) * 100), y: clamp(((clientY - rect.top) / rect.height) * 100) };
}

const STEPS: Record<string, readonly [number, number]> = {
  ArrowLeft: [-1, 0],
  ArrowRight: [1, 0],
  ArrowUp: [0, -1],
  ArrowDown: [0, 1]
};

/** Flechas: 1 punto; con Mayús, 10. Sin punto elegido se parte del centro. Devuelve null si la tecla no mueve nada. */
export function moveByKey(current: Focal | null, key: string, shift: boolean): Focal | null {
  const step = STEPS[key];
  if (!step) return null;
  const size = shift ? 10 : 1;
  const base = current ?? { x: 50, y: 50 };
  return { x: clamp(base.x + step[0] * size), y: clamp(base.y + step[1] * size) };
}

function currentOf(el: HTMLElement): Focal | null {
  const { x, y } = el.dataset;
  return x === undefined || y === undefined || x === '' ? null : { x: Number(x), y: Number(y) };
}

/** El elemento lleva el punto en data-x y data-y; cada cambio se avisa al componente, de uno en uno. */
export function mountFocalPicker(id: string, el: HTMLElement, dotnet: DotNetRef): void {
  let dragging = false;
  let sending = false;
  let pending: Focal | null = null;

  const send = async (value: Focal): Promise<void> => {
    el.dataset.x = String(value.x);
    el.dataset.y = String(value.y);
    if (sending) {
      pending = value;
      return;
    }
    sending = true;
    try {
      await dotnet.invokeMethodAsync('SetFocal', value.x, value.y);
    } finally {
      sending = false;
    }
    const next = pending;
    pending = null;
    if (next) await send(next);
  };

  const fromPointer = (event: PointerEvent): void => void send(pointFrom(el.getBoundingClientRect(), event.clientX, event.clientY));

  const onDown = (event: PointerEvent): void => {
    if (event.button > 0) return;
    dragging = true;
    el.setPointerCapture?.(event.pointerId);
    el.focus();
    fromPointer(event);
  };
  const onMove = (event: PointerEvent): void => {
    if (dragging) fromPointer(event);
  };
  const onUp = (): void => {
    dragging = false;
  };
  const onKey = (event: KeyboardEvent): void => {
    const next = moveByKey(currentOf(el), event.key, event.shiftKey);
    if (!next) return;
    event.preventDefault();
    void send(next);
  };

  el.addEventListener('pointerdown', onDown);
  el.addEventListener('pointermove', onMove);
  el.addEventListener('pointerup', onUp);
  el.addEventListener('pointercancel', onUp);
  el.addEventListener('keydown', onKey);

  register(id, {
    dispose() {
      el.removeEventListener('pointerdown', onDown);
      el.removeEventListener('pointermove', onMove);
      el.removeEventListener('pointerup', onUp);
      el.removeEventListener('pointercancel', onUp);
      el.removeEventListener('keydown', onKey);
    }
  });
}
