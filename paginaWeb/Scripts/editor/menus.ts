import { blockOptions, GROUPS, type BlockOption } from './blocks/index.ts';
import type { Editor, EditorBlock } from './editor.ts';
import { actionButton, element, escapeHtml } from './dom.ts';
import { ICONS } from './icons.ts';
import { ALT, keyHint, SHORTCUTS } from './keys.ts';
import { menuPanel } from './popover.ts';

/** Menú «Añadir bloque» junto al «+»: por grupos, con filtro (prototipo Editor). */
export function openInserter(editor: Editor, anchor: HTMLElement, onPick: (option: BlockOption) => void): void {
  const menu = menuPanel('Insertar bloque', 'cbe-inserter-menu-rich');
  const search = element('input');
  search.type = 'search';
  search.placeholder = 'Filtrar';
  search.setAttribute('aria-label', 'Filtrar tipos de bloque');
  search.autocomplete = 'off';
  const searchWrap = element('label', 'cbe-inserter-search', ICONS.search);
  searchWrap.append(search);
  menu.append(searchWrap);

  const options = blockOptions(editor.config.articleBlocks);
  const sections = GROUPS.map((group) => {
    const section = element('div', 'cbe-inserter-group');
    section.setAttribute('role', 'group');
    section.setAttribute('aria-label', group.label);
    section.append(element('p', 'cbe-menu-heading', group.label));

    const entries = options.filter((option) => option.group === group.id).map((option) => {
      const button = actionButton('cbe-inserter-item cbe-inserter-option',
        `<span class="cbe-inserter-icon">${option.icon}</span>`
        + `<span class="cbe-inserter-copy"><span class="cbe-inserter-label">${option.label}</span>`
        + `<span class="cbe-inserter-desc">${option.description}</span></span>`,
        () => {
          editor.popover.close();
          onPick(option);
        });
      button.setAttribute('role', 'menuitem');
      section.append(button);
      return { button, terms: searchable(`${option.label} ${option.description} ${option.type}`) };
    });
    menu.append(section);
    return { section, entries };
  });

  const empty = element('p', 'cbe-inserter-empty', 'Ningún bloque coincide con la búsqueda.');
  empty.hidden = true;
  menu.append(empty);

  const firstVisible = () => menu.querySelector<HTMLElement>('.cbe-inserter-option:not([hidden])');
  search.addEventListener('input', () => {
    const term = searchable(search.value).trim();
    for (const { section, entries } of sections) {
      for (const { button, terms } of entries) button.hidden = !terms.includes(term);
      section.hidden = entries.every(({ button }) => button.hidden);
    }
    empty.hidden = sections.some(({ section }) => !section.hidden);
  });
  search.addEventListener('keydown', (event) => {
    if (event.key !== 'Enter' && event.key !== 'ArrowDown') return;
    event.preventDefault();
    if (event.key === 'Enter') firstVisible()?.click();
    else firstVisible()?.focus();
  });

  editor.popover.open(anchor, menu, search);
}

/** Clase del bloque a ancho completo. Solo cambia la vista del editor: no entra en el JSON. */
export const WIDE_CLASS = 'is-wide';

/** Menú «Opciones del bloque»: ancho completo, convertir, mover, duplicar y eliminar. */
export function openBlockMenu(editor: Editor, anchor: HTMLElement, block: EditorBlock): void {
  const menu = menuPanel('Opciones del bloque');

  const wide = block.el.classList.contains(WIDE_CLASS);
  const wideButton = actionButton(`cbe-inserter-item cbe-menu-action cbe-menu-wide${wide ? ' is-current' : ''}`,
    `${ICONS.expand}<span>Ancho completo</span>`,
    () => {
      editor.popover.close();
      block.el.classList.toggle(WIDE_CLASS);
    });
  wideButton.setAttribute('role', 'menuitemcheckbox');
  wideButton.setAttribute('aria-checked', String(wide));
  wideButton.title = 'Ensancha el bloque mientras editas; no cambia cómo se publica';
  menu.append(wideButton, element('div', 'cbe-menu-separator'));
  menu.append(element('p', 'cbe-menu-heading', 'Convertir en'));
  const current = block.read();

  for (const option of blockOptions(editor.config.articleBlocks)) {
    const isCurrent = option.type === current.type
      && (current.type !== 'heading' || option.level === current.level);
    const button = actionButton(`cbe-inserter-item${isCurrent ? ' is-current' : ''}`,
      `${option.icon}<span>${option.label}</span>`,
      () => {
        editor.popover.close();
        if (!isCurrent) void editor.requestConvert(block, option.type, option.level);
      });
    button.setAttribute('role', 'menuitemradio');
    button.setAttribute('aria-checked', String(isCurrent));
    menu.append(button);
  }
  menu.append(element('div', 'cbe-menu-separator'));

  const index = editor.blocks.indexOf(block);
  const action = (label: string, icon: string, key: string, disabled: boolean, run: () => void) => {
    const button = actionButton(
      `cbe-inserter-item cbe-menu-action${icon === ICONS.trash ? ' is-danger' : ''}`,
      `${icon}<span>${label}</span><kbd class="cbe-menu-kbd">${escapeHtml(keyHint(ALT, 'Shift', key))}</kbd>`,
      () => {
        editor.popover.close();
        run();
      });
    button.setAttribute('role', 'menuitem');
    button.disabled = disabled;
    menu.append(button);
  };
  action('Mover arriba', ICONS.up, '↑', index <= 0, () => editor.move(block, -1));
  action('Mover abajo', ICONS.down, '↓', index >= editor.blocks.length - 1, () => editor.move(block, 1));
  action('Duplicar bloque', ICONS.copy, 'D', editor.isFull, () => editor.duplicate(block));
  action('Eliminar bloque', ICONS.trash, 'Supr', false, () => void editor.requestRemove(block));

  editor.popover.open(anchor, menu);
}

export function openShortcuts(editor: Editor, anchor: HTMLElement): void {
  const panel = element('div', 'cbe-inserter-menu cbe-shortcuts-panel');
  panel.setAttribute('role', 'dialog');
  panel.setAttribute('aria-label', 'Atajos de teclado');

  const close = actionButton('cbe-icon-btn', '×', () => {
    editor.popover.close();
    anchor.focus();
  });
  close.setAttribute('aria-label', 'Cerrar');
  const header = element('div', 'cbe-shortcuts-header');
  header.append(element('p', 'cbe-menu-heading', 'Atajos de teclado'), close);

  const list = element('dl', 'cbe-shortcuts-list');
  for (const { keys, label } of SHORTCUTS) {
    list.append(
      element('dt', 'cbe-shortcut-keys', keys.map((key) => `<kbd>${key}</kbd>`).join('<span>+</span>')),
      element('dd', 'cbe-shortcut-label', label));
  }
  panel.append(header, list);
  editor.popover.open(anchor, panel);
}

/** Minúsculas y sin tildes. */
const searchable = (value: string): string => value.normalize('NFD').replace(/\p{M}/gu, '').toLowerCase();
