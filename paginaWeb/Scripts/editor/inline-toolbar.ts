import { element } from './dom.ts';
import { ICONS } from './icons.ts';
import { keyHint, MOD } from './keys.ts';
import { isSafeHref, setLink } from './richtext.ts';

const COMMANDS = ['bold', 'italic', 'underline', 'strikeThrough', 'mark', 'createLink'] as const;
export type FormatCommand = (typeof COMMANDS)[number];

/** Burbuja de formato sobre el texto seleccionado. */
export class InlineToolbar {
  readonly element = element('div', 'cbe-inline-toolbar');
  private field: HTMLElement | null = null;
  private hideTimer = 0;
  private selectionTimer = 0;
  /** Aplicar un formato cambia la selección: se ignora un momento para que la burbuja no parpadee. */
  private ignoreSelectionUntil = 0;

  constructor(
    private readonly root: HTMLElement,
    private readonly sync: () => void,
    private readonly notify: (message: string) => void,
    signal: AbortSignal
  ) {
    this.element.hidden = true;
    this.element.setAttribute('role', 'toolbar');
    this.element.setAttribute('aria-label', 'Formato de texto');
    this.element.innerHTML = `
      <div class="cbe-inline-group">
        ${formatButton('bold', ICONS.bold, 'Negrita', [MOD, 'B'])}
        ${formatButton('italic', ICONS.italic, 'Cursiva', [MOD, 'I'])}
        ${formatButton('underline', ICONS.underline, 'Subrayado', [MOD, 'U'])}
        ${formatButton('strikeThrough', ICONS.strike, 'Tachado')}
      </div>
      <span class="cbe-inline-separator" aria-hidden="true"></span>
      <div class="cbe-inline-group">
        ${formatButton('mark', ICONS.highlight, 'Resaltar texto', [MOD, 'Shift', 'H'], ' cbe-format-btn-highlight')}
        ${formatButton('createLink', ICONS.link, 'Insertar o editar enlace', [MOD, 'K'])}
      </div>`;

    for (const command of COMMANDS) {
      this.button(command).addEventListener('mousedown', (event) => {
        event.preventDefault();
        if (this.field) this.apply(command, this.field);
      });
    }

    // Cancelar el pointerdown de los botones suprimiría en Chromium el mousedown que aplica el
    // formato: solo se cierra al pulsar el fondo.
    this.element.addEventListener('pointerdown', (event) => {
      if (!(event.target as Element).closest('button')) this.hide();
    });

    document.addEventListener('selectionchange', () => this.onSelectionChange(), { signal });
    // Al pulsar fuera desaparece ya: encima del texto impide hacer clic en lo de al lado.
    document.addEventListener('pointerdown', (event) => {
      if (!this.element.hidden && !this.element.contains(event.target as Node)) this.hide();
    }, { capture: true, signal });
    document.addEventListener('scroll', () => {
      if (!this.element.hidden) this.scheduleHide();
    }, { passive: true, capture: true, signal });
  }

  dispose(): void {
    clearTimeout(this.hideTimer);
    clearTimeout(this.selectionTimer);
    this.element.remove();
  }

  activate(field: HTMLElement): void {
    this.field = field;
  }

  hide(): void {
    clearTimeout(this.hideTimer);
    this.element.hidden = true;
    this.field = null;
    this.showState(null);
  }

  scheduleHide(): void {
    clearTimeout(this.hideTimer);
    this.hideTimer = window.setTimeout(() => {
      if (!this.element.contains(document.activeElement)) this.hide();
    }, 180);
  }

  apply(command: FormatCommand, field: HTMLElement): void {
    this.ignoreSelectionUntil = Date.now() + 350;
    if (command === 'createLink') {
      void this.editLink(field);
      return;
    }

    field.focus();
    if (command === 'mark') this.toggleWrapper(field, 'mark');
    else if (command === 'strikeThrough') this.toggleWrapper(field, 's');
    else document.execCommand(command);
    this.finish(field);
  }

  private finish(field: HTMLElement): void {
    this.showState(field);
    this.sync();
    this.show(field);
  }

  private onSelectionChange(): void {
    clearTimeout(this.selectionTimer);
    this.selectionTimer = window.setTimeout(() => {
      if (Date.now() < this.ignoreSelectionUntil) return;

      const selection = document.getSelection();
      const node = selection?.rangeCount ? elementOf(selection.getRangeAt(0).commonAncestorContainer) : null;
      const field = node?.closest<HTMLElement>('.cbe-rich');
      // Con el cursor en un enlace se mantiene visible, para poder cambiarlo sin seleccionarlo entero.
      const link = node?.closest('a');
      const inLink = !!link && !!field?.contains(link);
      if (!field || !this.root.contains(field) || (selection?.isCollapsed && !inLink)) {
        this.showState(null);
        this.scheduleHide();
        return;
      }

      this.show(field);
      this.showState(field);
    }, 10);
  }

  private show(field: HTMLElement): void {
    this.field = field;
    clearTimeout(this.hideTimer);
    const selection = document.getSelection();
    let target = field.getBoundingClientRect();
    if (selection?.rangeCount && !selection.isCollapsed) {
      const range = selection.getRangeAt(0).getBoundingClientRect();
      if (range.width || range.height) target = range;
    }

    this.element.hidden = false;
    const bar = this.element.getBoundingClientRect();
    const gap = 10;
    // Encima de la selección, salvo que se salga del bloque y tape el anterior.
    const block = field.closest('.cbe-block')?.getBoundingClientRect();
    let top = target.top - bar.height - gap;
    const below = target.bottom + gap;
    if (((block && top < block.top) || top < 8) && below + bar.height <= window.innerHeight - 8) top = below;
    top = Math.max(8, Math.min(top, window.innerHeight - bar.height - 8));
    const left = Math.max(8, Math.min(
      target.left + target.width / 2 - bar.width / 2, window.innerWidth - bar.width - 8));
    this.element.style.top = `${Math.round(top)}px`;
    this.element.style.left = `${Math.round(left)}px`;
  }

  /** Marca los botones de los formatos que tiene el texto seleccionado. */
  private showState(field: HTMLElement | null): void {
    const anchor = document.getSelection()?.anchorNode ?? null;
    const node = field && anchor && field.contains(anchor) ? elementOf(anchor) : null;
    for (const command of COMMANDS) {
      const active = !!node && isActive(command, node);
      const button = this.button(command);
      button.classList.toggle('is-active', active);
      button.setAttribute('aria-pressed', String(active));
    }
  }

  private button(command: FormatCommand): HTMLButtonElement {
    return this.element.querySelector<HTMLButtonElement>(`[data-cmd="${command}"]`)!;
  }

  /** Pone o quita `<mark>` o `<s>`: etiquetas, y no estilos, para que el servidor las conserve. */
  private toggleWrapper(field: HTMLElement, tag: 'mark' | 's'): void {
    const selection = document.getSelection();
    const range = selection?.rangeCount ? selection.getRangeAt(0) : null;
    if (!range || !field.contains(range.commonAncestorContainer)) return;
    if (range.collapsed) {
      this.notify('Selecciona primero el texto al que quieres aplicar el formato.');
      return;
    }

    const existing = closestIn(field, range.commonAncestorContainer, tag);
    if (existing) {
      unwrap(existing);
      return;
    }

    const wrapper = document.createElement(tag);
    wrapper.append(range.extractContents());
    range.insertNode(wrapper);
    const contents = document.createRange();
    contents.selectNodeContents(wrapper);
    select(contents);
  }

  private async editLink(field: HTMLElement): Promise<void> {
    const selection = document.getSelection();
    const range = selection?.rangeCount ? selection.getRangeAt(0) : null;
    if (!range || !field.contains(range.commonAncestorContainer)) {
      this.notify('Coloca el cursor o selecciona el texto que quieres enlazar.');
      return;
    }

    const existing = closestIn(field, range.commonAncestorContainer, 'a');
    if (!existing && range.collapsed) {
      this.notify('Selecciona el texto al que quieres agregar el enlace.');
      return;
    }

    // El diálogo quita el foco, y con él la selección.
    const saved = range.cloneRange();
    const answer = await window.appPrompt?.(
      existing
        ? 'URL del enlace (déjala vacía para quitar el enlace):'
        : 'URL del enlace (https://, mailto: o ruta interna):',
      existing?.getAttribute('href') || 'https://',
      {
        title: existing ? 'Editar enlace' : 'Insertar enlace',
        acceptLabel: existing ? 'Actualizar enlace' : 'Insertar enlace',
        requireValue: false
      });
    if (answer === null || answer === undefined) return;

    const href = answer.trim();
    if (!href && !existing) {
      this.notify('Escribe la URL del enlace.');
      return;
    }
    if (href && !isSafeHref(href)) {
      this.notify('El enlace debe usar http, https, mailto o una ruta interna.');
      return;
    }

    field.focus();
    if (!existing?.isConnected) {
      select(saved);
      document.execCommand('createLink', false, href);
    } else if (href) {
      setLink(existing, href);
    } else {
      unwrap(existing);
    }
    this.finish(field);
  }
}

function formatButton(command: FormatCommand, icon: string, label: string, keys?: string[], extra = ''): string {
  const hint = keys ? ` (${keyHint(...keys)})` : '';
  return `<button type="button" class="cbe-format-btn${extra}" data-cmd="${command}" title="${label}${hint}" aria-label="${label}" aria-pressed="false">${icon}</button>`;
}

function isActive(command: FormatCommand, node: Element): boolean {
  switch (command) {
    case 'strikeThrough': return !!node.closest('s, strike');
    case 'mark': return !!node.closest('mark');
    case 'createLink': return !!node.closest('a');
    default: return document.queryCommandState(command);
  }
}

const elementOf = (node: Node): Element | null => (node instanceof Element ? node : node.parentElement);

function closestIn(field: HTMLElement, node: Node, selector: string): Element | null {
  const match = elementOf(node)?.closest(selector);
  return match && field.contains(match) ? match : null;
}

/** Quita la etiqueta, conserva su contenido y lo deja seleccionado. */
function unwrap(node: Element): void {
  const { firstChild, lastChild } = node;
  node.replaceWith(...node.childNodes);
  if (!firstChild || !lastChild) return;
  const range = document.createRange();
  range.setStartBefore(firstChild);
  range.setEndAfter(lastChild);
  select(range);
}

function select(range: Range): void {
  const selection = document.getSelection();
  selection?.removeAllRanges();
  selection?.addRange(range);
}
