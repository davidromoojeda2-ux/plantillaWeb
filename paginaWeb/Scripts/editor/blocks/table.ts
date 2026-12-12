import type { TableBlock } from '../blocks.generated.ts';
import { plainInput } from '../controls.ts';
import { actionButton, element, fieldGroup } from '../dom.ts';
import { ICONS } from '../icons.ts';
import { list, optional, type BlockContext, type BlockModule } from './definition.ts';

const NEW_HEADERS = ['Columna 1', 'Columna 2', 'Columna 3'];

export const table: BlockModule<TableBlock> = {
  label: 'Tabla',
  group: 'structure',
  description: 'Datos en filas y columnas',
  icon: ICONS.table,
  lostOnConvert: 'se perderán sus filas y columnas',

  normalize(raw, config) {
    const given = raw.headers === undefined ? NEW_HEADERS : list(raw.headers);
    const headers = (given.length ? given : ['Columna 1'])
      .slice(0, config.maxTableColumns).map((value) => String(value ?? ''));
    // La cabecera cuenta como fila; las filas cortas se completan.
    const rows = list(raw.rows).slice(0, config.maxTableRows - 1)
      .map((row) => headers.map((_, column) => String(list(row)[column] ?? '')));
    return {
      type: 'table',
      headers,
      rows: rows.length ? rows : [headers.map(() => '')],
      caption: optional(raw.caption)
    };
  },

  build(block, context) {
    const { maxTableRows, maxTableColumns } = context.config;
    const body = element('div', 'cbe-block-body cbe-table-body');
    const grid = element('table', 'cbe-table');
    const thead = element('thead');
    const header = element('tr');
    const tbody = element('tbody');
    header.append(...block.headers.map((value) => cell(context, value, true)));
    thead.append(header);
    const addRow = (values: string[]) => {
      const row = element('tr');
      row.append(...values.map((value) => cell(context, value, false)));
      tbody.append(row);
      return row;
    };
    block.rows.forEach(addRow);
    grid.append(thead, tbody);
    const wrapper = element('div', 'cbe-table-wrap');
    wrapper.append(grid);
    const caption = plainInput(context, 'caption', block.caption, 'Título o pie de la tabla (opcional)');

    const rows = () => [...tbody.children];
    const columns = () => header.children.length;

    const moreRows = actionButton('cbe-btn cbe-btn-small', '+ Fila', () => {
      if (rows().length >= maxTableRows - 1) {
        context.notify(`La tabla no puede superar las ${maxTableRows} filas incluida la cabecera.`);
        return;
      }
      const row = addRow(Array<string>(columns()).fill(''));
      context.sync();
      row.querySelector('input')?.focus();
    });

    const removeRow = async () => {
      const row = rows().at(-1);
      if (!row) return;
      if (hasText([...row.children])) {
        const accepted = await context.confirm('La última fila contiene datos. ¿Quieres quitarla?', 'Quitar fila');
        if (!accepted || !row.isConnected) return;
      }
      context.checkpoint();
      row.remove();
      context.sync();
      context.offerUndo('Fila eliminada.');
    };
    const fewerRows = actionButton('cbe-btn cbe-btn-small cbe-btn-muted', '− Fila', () => void removeRow());
    fewerRows.title = 'Quitar la última fila';

    const moreColumns = actionButton('cbe-btn cbe-btn-small', '+ Columna', () => {
      if (columns() >= maxTableColumns) {
        context.notify(`La tabla no puede superar las ${maxTableColumns} columnas.`);
        return;
      }
      header.append(cell(context, '', true));
      for (const row of rows()) row.append(cell(context, '', false));
      context.sync();
    });

    const removeColumn = async () => {
      if (columns() <= 1) {
        context.notify('La tabla necesita al menos una columna.');
        return;
      }
      if (hasText(rows().map((row) => row.lastElementChild))) {
        const name = values(header).at(-1);
        const accepted = await context.confirm(
          `La columna ${name ? `«${name}»` : 'final'} contiene datos. ¿Quieres quitarla?`, 'Quitar columna');
        if (!accepted || columns() <= 1) return;
      }
      context.checkpoint();
      for (const row of [header, ...rows()]) row.lastElementChild?.remove();
      context.sync();
      context.offerUndo('Columna eliminada.');
    };
    const fewerColumns = actionButton('cbe-btn cbe-btn-small cbe-btn-muted', '− Columna', () => void removeColumn());
    fewerColumns.title = 'Quitar la última columna';

    const controls = element('div', 'cbe-table-controls');
    controls.append(moreRows, fewerRows, moreColumns, fewerColumns);
    body.append(controls, wrapper, fieldGroup('Pie de tabla', caption));
    return {
      body,
      read: () => ({
        type: 'table',
        headers: values(header),
        rows: rows().map(values),
        caption: caption.value.trim() || null
      })
    };
  },

  hasContent: (block) => !!block.caption
    || block.rows.some((row) => row.some(Boolean))
    || block.headers.some((value) => value && !/^Columna \d+$/i.test(value)),
  summary: (block) => block.caption || block.headers.filter(Boolean).join(' · '),
  // De otros tipos no se aprovecha nada: se empieza con una tabla nueva.
  convert: ({ data }) => (data.headers ? data : {})
};

function cell(context: BlockContext, value: string, isHeader: boolean): HTMLTableCellElement {
  const node = element(isHeader ? 'th' : 'td');
  const input = element('input');
  input.type = 'text';
  input.className = 'cbe-table-input';
  input.dataset.field = isHeader ? 'header' : 'cell';
  input.value = value;
  input.placeholder = isHeader ? 'Columna' : 'Dato';
  input.addEventListener('input', () => context.sync());
  node.append(input);
  return node;
}

const values = (row: Element): string[] =>
  [...row.querySelectorAll('input')].map((input) => input.value.trim());

const hasText = (cells: (Element | null)[]): boolean =>
  cells.some((node) => node && values(node).some(Boolean));
