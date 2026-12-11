import type { ParagraphBlock } from '../blocks.generated.ts';
import { richInput } from '../controls.ts';
import { element } from '../dom.ts';
import { ICONS } from '../icons.ts';
import { plainText, sanitizeInline } from '../richtext.ts';
import { text, type BlockModule } from './definition.ts';

export const paragraph: BlockModule<ParagraphBlock> = {
  label: 'Párrafo',
  group: 'text',
  description: 'Texto corrido con formato',
  icon: ICONS.paragraph,

  normalize: (raw) => ({ type: 'paragraph', text: text(raw.text) }),

  build(block, context) {
    const body = element('div', 'cbe-block-body');
    const rich = richInput(context, block.text, 'Escribe un párrafo o pulsa «/» para insertar un bloque...');
    rich.addEventListener('keydown', (event) => {
      if (event.key !== '/' || event.ctrlKey || event.metaKey || event.altKey) return;
      if (plainText(rich.innerHTML)) return;
      event.preventDefault();
      context.replaceFrom(rich);
    });
    body.append(rich);
    return { body, read: () => ({ type: 'paragraph', text: sanitizeInline(rich.innerHTML) }) };
  },

  hasContent: (block) => !!plainText(block.text),
  summary: (block) => plainText(block.text)
};
