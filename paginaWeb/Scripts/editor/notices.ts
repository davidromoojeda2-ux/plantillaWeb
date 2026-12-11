import { actionButton, element } from './dom.ts';

/** Avisos del editor: línea de estado, aviso flotante con una acción y confirmaciones. */
export class Notices {
  readonly status = element('div', 'cbe-status');
  confirming = false;
  private statusTimer = 0;
  private snackbarTimer = 0;
  private snackbar: { root: HTMLElement; text: HTMLElement; action: HTMLButtonElement } | null = null;

  constructor() {
    this.status.setAttribute('role', 'status');
    this.status.setAttribute('aria-live', 'polite');
  }

  notify(message: string): void {
    this.status.textContent = message;
    clearTimeout(this.statusTimer);
    this.statusTimer = window.setTimeout(() => { this.status.textContent = ''; }, 4500);
  }

  async confirm(message: string, options: DialogOptions): Promise<boolean> {
    if (this.confirming) return false;
    this.confirming = true;
    try {
      return window.appConfirm
        ? await window.appConfirm(message, { type: 'danger', cancelLabel: 'Cancelar', ...options })
        : window.confirm(message);
    } finally {
      this.confirming = false;
    }
  }

  offer(message: string, actionLabel: string, action: () => void): void {
    this.snackbar ??= this.createSnackbar();
    const { root, text, action: button } = this.snackbar;
    text.textContent = message;
    button.textContent = actionLabel;
    button.onclick = () => {
      this.hideSnackbar();
      action();
    };
    root.hidden = false;
    this.hideSnackbarIn(6500);
  }

  dispose(): void {
    clearTimeout(this.statusTimer);
    clearTimeout(this.snackbarTimer);
    this.snackbar?.root.remove();
    this.snackbar = null;
  }

  private createSnackbar() {
    const root = element('div', 'cbe-snackbar');
    root.setAttribute('role', 'status');
    root.setAttribute('aria-live', 'polite');
    const text = element('span', 'cbe-snackbar-text');
    const action = actionButton('cbe-snackbar-action', '');
    const close = actionButton('cbe-snackbar-close', '×', () => this.hideSnackbar());
    close.setAttribute('aria-label', 'Cerrar aviso');
    root.append(text, action, close);
    root.addEventListener('pointerenter', () => clearTimeout(this.snackbarTimer));
    root.addEventListener('pointerleave', () => this.hideSnackbarIn(3000));
    document.body.appendChild(root);
    return { root, text, action };
  }

  private hideSnackbarIn(delay: number): void {
    clearTimeout(this.snackbarTimer);
    this.snackbarTimer = window.setTimeout(() => this.hideSnackbar(), delay);
  }

  private hideSnackbar(): void {
    clearTimeout(this.snackbarTimer);
    if (this.snackbar) this.snackbar.root.hidden = true;
  }
}
