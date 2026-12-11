import type { CalloutBlock } from '../blocks.generated.ts';
import { plainInput, richInput } from '../controls.ts';
import { element, fieldGroup } from '../dom.ts';
import { glyph } from '../icons.ts';
import { plainText, sanitizeInline } from '../richtext.ts';
import { optional, text, type BlockModule } from './definition.ts';

const VARIANTS: Record<string, string> = {
  info: 'Información',
  tip: 'Consejo',
  warning: 'Atención',
  success: 'Confirmación'
};

export const callout: BlockModule<CalloutBlock> = {
  label: 'Callout',
  group: 'text',
  description: 'Aviso, consejo o nota destacada',
  icon: glyph('!'),

  normalize(raw) {
    const variant = text(raw.variant);
    return {
      type: 'callout',
      variant: Object.hasOwn(VARIANTS, variant) ? variant : 'info',
      title: optional(raw.title),
      text: text(raw.text)
    };
  },

  build(block, context) {
    const body = element('div', 'cbe-block-body cbe-callout');
    body.dataset.variant = block.variant;

    const variant = element('select', 'cbe-select');
    variant.dataset.field = 'variant';
    for (const [value, label] of Object.entries(VARIANTS)) {
      const option = element('option', '', label);
      option.value = value;
      variant.append(option);
    }
    variant.value = block.variant;
    variant.addEventListener('change', () => {
      body.dataset.variant = variant.value;
      context.sync();
    });

    const title = plainInput(context, 'title', block.title, 'Título opcional');
    const rich = richInput(context, block.text, 'Mensaje o dato clave...');
    const row = element('div', 'cbe-row');
    row.append(fieldGroup('Variante', variant), fieldGroup('Título', title));
    body.append(row, fieldGroup('Contenido', rich));
    return {
      body,
      read: () => ({
        type: 'callout',
        variant: variant.value || 'info',
        title: title.value.trim() || null,
        text: sanitizeInline(rich.innerHTML)
      })
    };
  },

  hasContent: (block) => !!plainText(block.text) || !!block.title,
  summary: (block) => plainText(block.text) || (block.title ?? '')
};
