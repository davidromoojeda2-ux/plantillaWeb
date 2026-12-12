import type { QuoteBlock } from '../blocks.generated.ts';
import { linkInput, plainInput, richInput } from '../controls.ts';
import { element } from '../dom.ts';
import { glyph } from '../icons.ts';
import { plainText, sanitizeInline } from '../richtext.ts';
import { optional, text, type BlockModule } from './definition.ts';

export const quote: BlockModule<QuoteBlock> = {
  label: 'Cita',
  group: 'text',
  description: 'Declaración destacada con autor',
  icon: glyph('“'),

  normalize: (raw) => ({
    type: 'quote',
    text: text(raw.text),
    attribution: optional(raw.attribution),
    sourceUrl: optional(raw.sourceUrl)
  }),

  build(block, context) {
    const body = element('div', 'cbe-block-body cbe-quote');
    const rich = richInput(context, block.text, 'Escribe la cita...');
    rich.classList.add('cbe-quote-text');
    const attribution = plainInput(context, 'attribution', block.attribution, 'Autor o fuente de la cita');
    attribution.classList.add('cbe-quote-attribution');
    const sourceUrl = linkInput(context, 'sourceUrl', block.sourceUrl, 'Enlace a la fuente (opcional)');
    body.append(rich, attribution, sourceUrl);
    return {
      body,
      read: () => ({
        type: 'quote',
        text: sanitizeInline(rich.innerHTML),
        attribution: attribution.value.trim() || null,
        sourceUrl: sourceUrl.value.trim() || null
      })
    };
  },

  hasContent: (block) => !!plainText(block.text) || !!block.attribution || !!block.sourceUrl,
  summary: (block) => plainText(block.text)
};
