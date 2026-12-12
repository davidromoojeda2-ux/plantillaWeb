/** Crea un elemento. `html` se inserta sin escapar: solo constantes o texto pasado por `escapeHtml`. */
export function element<K extends keyof HTMLElementTagNameMap>(
  tag: K, className = '', html = ''
): HTMLElementTagNameMap[K] {
  const node = document.createElement(tag);
  if (className) node.className = className;
  if (html) node.innerHTML = html;
  return node;
}

export function actionButton(className: string, html: string, onClick?: () => void): HTMLButtonElement {
  const button = element('button', className, html);
  button.type = 'button';
  if (onClick) button.addEventListener('click', onClick);
  return button;
}

export function iconButton(label: string, icon: string, onClick: () => void, extraClass = ''): HTMLButtonElement {
  const button = actionButton(`cbe-icon-btn ${extraClass}`.trim(), icon);
  button.title = label;
  button.setAttribute('aria-label', label);
  button.addEventListener('click', (event) => {
    event.preventDefault();
    event.stopPropagation();
    onClick();
  });
  return button;
}

export function fieldGroup(label: string, control: HTMLElement): HTMLElement {
  const wrapper = element('div', 'cbe-field');
  control.setAttribute('aria-label', label);
  wrapper.append(element('span', 'cbe-label', escapeHtml(label)), control);
  return wrapper;
}

export function hiddenInput(field: string, value: string | number | null): HTMLInputElement {
  const input = element('input');
  input.type = 'hidden';
  input.dataset.field = field;
  input.value = String(value ?? '');
  return input;
}

export function escapeHtml(value: string): string {
  return value
    .replace(/&/g, '&amp;')
    .replace(/</g, '&lt;')
    .replace(/>/g, '&gt;')
    .replace(/"/g, '&quot;')
    .replace(/'/g, '&#039;');
}

export function truncate(text: string, max: number): string {
  return text.length > max ? `${text.slice(0, max - 1).trimEnd()}…` : text;
}

export function positiveInt(value: unknown): number | null {
  const parsed = Number.parseInt(String(value ?? ''), 10);
  return Number.isFinite(parsed) && parsed > 0 ? parsed : null;
}

/** Campo donde manda el «deshacer» del navegador. */
export function isTextField(node: EventTarget | null): boolean {
  if (!(node instanceof HTMLElement)) return false;
  if (node.isContentEditable || node.tagName === 'TEXTAREA') return true;
  return node instanceof HTMLInputElement
    && !['hidden', 'file', 'button', 'submit', 'checkbox', 'radio'].includes(node.type);
}

export function focusFirstField(card: HTMLElement, options?: FocusOptions): void {
  card.querySelector<HTMLElement>(
    'input:not([type="hidden"]):not([type="file"]), textarea, [contenteditable="true"]')?.focus(options);
}
