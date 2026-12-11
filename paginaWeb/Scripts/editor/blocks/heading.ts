import type { HeadingBlock } from '../blocks.generated.ts';
import { element, hiddenInput } from '../dom.ts';
import { glyph } from '../icons.ts';
import { plainText } from '../richtext.ts';
import { text, type BlockContext, type BlockModule } from './definition.ts';

export const HEADING_LEVELS = [
  { level: 2, description: 'Título de sección principal' },
  { level: 3, description: 'Subtítulo dentro de una sección' }
];

export const headingLevel = (value: unknown): number => (Number(value) === 3 ? 3 : 2);

export const heading: BlockModule<HeadingBlock> = {
  label: 'Encabezado',
  group: 'text',
  description: 'Título de sección',
  icon: glyph('H2'),

  normalize: (raw) => ({ type: 'heading', level: headingLevel(raw.level), text: text(raw.text) }),

  build(block, context) {
    const body = element('div', 'cbe-block-body');
    const row = element('div', 'cbe-row cbe-row-heading');
    const control = headingControl(context, block.text);
    row.append(hiddenInput('level', block.level), control);
    body.append(row);
    return { body, read: () => ({ type: 'heading', level: block.level, text: control.value.trim() }) };
  },

  hasContent: (block) => !!block.text.trim(),
  summary: (block) => block.text,
  convert: ({ data, rich }) => ({ level: data.level, text: plainText(rich) })
};

/** Crece con el texto, para ver entero un encabezado largo, pero no admite saltos de línea. */
function headingControl(context: BlockContext, value: string): HTMLTextAreaElement {
  const control = element('textarea', 'cbe-input cbe-heading-input');
  control.rows = 1;
  control.value = value;
  control.placeholder = 'Escribe un encabezado...';
  control.dataset.field = 'text';
  control.autocomplete = 'off';
  control.spellcheck = true;
  control.setAttribute('aria-label', 'Texto del encabezado');

  const fit = () => {
    if (!control.isConnected) return;
    control.style.height = 'auto';
    if (control.scrollHeight > 0) control.style.height = `${control.scrollHeight}px`;
  };
  control.addEventListener('input', () => {
    fit();
    context.sync();
  });
  control.addEventListener('keydown', (event) => {
    if (event.key !== 'Enter') return;
    event.preventDefault();
    control.blur();
  });
  requestAnimationFrame(fit);
  return control;
}
