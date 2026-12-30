import { actionButton, element } from './dom.ts';
import type { Editor } from './editor.ts';
import { ICONS } from './icons.ts';
import { keyHint, MOD } from './keys.ts';
import { openShortcuts } from './menus.ts';

/** Barra fija sobre el lienzo: añadir, deshacer, rehacer, contador y atajos. */
export class Toolbar {
  readonly element = element('div', 'cbe-toolbar');
  private readonly add: HTMLButtonElement;
  /** Solo en los artículos. */
  private readonly gap: HTMLButtonElement | null;
  private readonly undo: HTMLButtonElement;
  private readonly redo: HTMLButtonElement;
  private readonly counter = element('span', 'cbe-toolbar-counter');

  constructor(private readonly editor: Editor) {
    this.element.setAttribute('role', 'toolbar');
    this.element.setAttribute('aria-label', 'Acciones del editor');

    this.add = actionButton('cbe-toolbar-btn cbe-toolbar-btn-primary', `${ICONS.plus}<span>Añadir bloque</span>`,
      () => editor.openInserterAfter(editor.selected, this.add));
    this.add.title = 'Insertar un bloque después del bloque seleccionado';
    this.gap = editor.config.articleBlocks
      ? actionButton('cbe-toolbar-btn', '<span>Añadir hueco de experiencia</span>', () => editor.insertExperienceGap())
      : null;
    if (this.gap) this.gap.title = 'Marca dónde irá un caso real, después del bloque seleccionado. No se podrá publicar hasta sustituirla';
    this.undo = iconAction(`Deshacer (${keyHint(MOD, 'Z')})`, ICONS.undo, () => editor.undo());
    this.redo = iconAction(`Rehacer (${keyHint(MOD, 'Y')})`, ICONS.redo, () => editor.redo());
    this.counter.setAttribute('aria-live', 'polite');
    const help = iconAction('Atajos de teclado', ICONS.keyboard, () => openShortcuts(editor, help));

    const history = element('div', 'cbe-toolbar-group');
    history.append(this.undo, this.redo);
    this.element.append(this.add, ...(this.gap ? [this.gap] : []), element('span', 'cbe-toolbar-separator'), history,
      element('span', 'cbe-toolbar-spacer'), this.counter, help);
  }

  update(): void {
    const { blocks, config, history, isFull } = this.editor;
    const count = blocks.length;
    this.undo.disabled = !history.canUndo;
    this.redo.disabled = !history.canRedo;
    this.add.disabled = isFull;
    if (this.gap) this.gap.disabled = isFull;
    this.counter.textContent = `${count} / ${config.maxBlocks} bloque${config.maxBlocks === 1 ? '' : 's'}`;
    this.counter.title = isFull
      ? 'Has alcanzado el máximo de bloques'
      : `Quedan ${config.maxBlocks - count} bloques disponibles`;
    this.counter.classList.toggle('is-near-limit', !isFull && count >= Math.ceil(config.maxBlocks * 0.9));
    this.counter.classList.toggle('is-at-limit', isFull);
  }

  /** Se queda justo debajo de la cabecera fija del panel. */
  align(): void {
    const header = this.element.closest('main')?.querySelector<HTMLElement>(':scope > header');
    const sticky = header && getComputedStyle(header).position === 'sticky';
    this.element.style.top = `${sticky ? header.offsetHeight : 0}px`;
  }
}

function iconAction(label: string, icon: string, onClick: () => void): HTMLButtonElement {
  const button = actionButton('cbe-toolbar-btn cbe-toolbar-icon', icon, onClick);
  button.title = label;
  button.setAttribute('aria-label', label);
  return button;
}
