import { element } from './dom.ts';

/** Menú o panel flotante junto a un botón. Solo hay uno abierto. */
export class Popover {
  private current: HTMLElement | null = null;
  private listeners: AbortController | null = null;

  contains(node: Node): boolean {
    return !!this.current?.contains(node);
  }

  close(): void {
    this.listeners?.abort();
    this.current?.remove();
    this.listeners = null;
    this.current = null;
  }

  open(anchor: HTMLElement, panel: HTMLElement, focusTarget?: HTMLElement): void {
    this.close();
    document.body.appendChild(panel);
    place(panel, anchor.getBoundingClientRect());

    this.current = panel;
    this.listeners = new AbortController();
    const { signal } = this.listeners;
    document.addEventListener('pointerdown', (event) => {
      const target = event.target as Node;
      if (!panel.contains(target) && !anchor.contains(target)) this.close();
    }, { capture: true, signal });
    document.addEventListener('keydown', (event) => {
      if (event.key === 'Escape') {
        event.preventDefault();
        this.close();
        anchor.focus();
      } else if (panel.contains(document.activeElement)) {
        navigate(panel, event);
      }
    }, { signal });
    (focusTarget ?? panel.querySelector<HTMLElement>('button:not([disabled])'))?.focus();
  }
}

export function menuPanel(label: string, className = ''): HTMLElement {
  const panel = element('div', `cbe-inserter-menu ${className}`.trim());
  panel.setAttribute('role', 'menu');
  panel.setAttribute('aria-label', label);
  return panel;
}

function place(panel: HTMLElement, anchor: DOMRect): void {
  const viewportWidth = window.visualViewport?.width || window.innerWidth;
  const viewportHeight = window.visualViewport?.height || window.innerHeight;
  const { offsetWidth: width, offsetHeight: height } = panel;
  // Centrado en un botón; alineado con un campo ancho (al pulsar «/»).
  const preferred = anchor.width > 120 ? anchor.left : anchor.left - width / 2;
  panel.style.left = `${Math.min(Math.max(8, preferred), Math.max(8, viewportWidth - width - 8))}px`;

  const below = anchor.bottom + 6;
  const top = below + height > viewportHeight - 8 ? anchor.top - height - 6 : below;
  panel.style.top = `${Math.max(8, Math.min(top, viewportHeight - height - 8))}px`;
}

/** Flechas, Inicio y Fin entre las opciones visibles. */
function navigate(panel: HTMLElement, event: KeyboardEvent): void {
  if (!['ArrowDown', 'ArrowUp', 'Home', 'End'].includes(event.key)) return;
  if (event.target instanceof HTMLInputElement) return; // el buscador tiene sus propias teclas

  const items = [...panel.querySelectorAll<HTMLButtonElement>('button[role^="menuitem"]')]
    .filter((button) => !button.disabled && button.offsetParent !== null);
  if (items.length === 0) return;

  event.preventDefault();
  const current = items.indexOf(document.activeElement as HTMLButtonElement);
  if (event.key === 'ArrowUp' && current === 0) {
    const search = panel.querySelector<HTMLInputElement>('input[type="search"]');
    (search ?? items.at(-1))?.focus();
    return;
  }

  const last = items.length - 1;
  const next = event.key === 'Home' ? 0
    : event.key === 'End' ? last
      : event.key === 'ArrowDown' ? (current + 1) % items.length
        : current < 0 ? last : current - 1;
  items[next]?.focus();
}
