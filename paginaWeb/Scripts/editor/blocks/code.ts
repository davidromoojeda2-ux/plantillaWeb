import type { CodeBlock } from '../blocks.generated.ts';
import { plainInput } from '../controls.ts';
import { element, fieldGroup } from '../dom.ts';
import { glyph } from '../icons.ts';
import { optional, text, type BlockModule } from './definition.ts';

export const code: BlockModule<CodeBlock> = {
  label: 'Código',
  group: 'structure',
  description: 'Fragmento de código o texto fijo',
  icon: glyph('&lt;/&gt;'),

  normalize: (raw) => ({ type: 'code', code: text(raw.code), language: optional(raw.language) }),

  build(block, context) {
    const body = element('div', 'cbe-block-body cbe-code-body');
    const control = element('textarea', 'cbe-code');
    control.rows = 7;
    control.spellcheck = false;
    control.dataset.field = 'code';
    control.value = block.code;
    control.placeholder = 'Pega o escribe el código...';
    control.addEventListener('input', () => context.sync());
    const language = plainInput(context, 'language', block.language, 'csharp, javascript, json...');
    body.append(fieldGroup('Código', control), fieldGroup('Lenguaje (opcional)', language));
    return {
      body,
      read: () => ({ type: 'code', code: control.value.trim(), language: language.value.trim() || null })
    };
  },

  hasContent: (block) => !!block.code.trim(),
  summary: (block) => block.code,
  convert: ({ data, plain }) => ({ code: data.code || plain, language: data.language })
};
