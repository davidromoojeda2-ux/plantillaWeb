import type { CtaBlock } from '../blocks.generated.ts';
import { linkInput, plainInput } from '../controls.ts';
import { element, fieldGroup } from '../dom.ts';
import { glyph } from '../icons.ts';
import { optional, text, type BlockModule } from './definition.ts';

export const cta: BlockModule<CtaBlock> = {
  label: 'Llamada a la acción',
  group: 'structure',
  description: 'Botón destacado con enlace',
  icon: glyph('→'),
  lostOnConvert: 'se perderán el botón y su enlace',

  normalize: (raw) => ({
    type: 'cta',
    title: optional(raw.title),
    text: optional(raw.text),
    buttonText: text(raw.buttonText),
    url: text(raw.url)
  }),

  build(block, context) {
    const body = element('div', 'cbe-block-body');
    const title = plainInput(context, 'title', block.title, 'Calcula tu ahorro');
    const copy = plainInput(context, 'text', block.text, 'Una frase que explique qué se consigue');
    const buttonText = plainInput(context, 'buttonText', block.buttonText, 'Abrir la calculadora');
    const url = linkInput(context, 'url', block.url, '/calculadora-solar o https://…');
    const row = element('div', 'cbe-row');
    row.append(fieldGroup('Texto del botón', buttonText), fieldGroup('Enlace', url));
    body.append(fieldGroup('Título (opcional)', title), fieldGroup('Texto (opcional)', copy), row);
    return {
      body,
      read: () => ({
        type: 'cta',
        title: title.value.trim() || null,
        text: copy.value.trim() || null,
        buttonText: buttonText.value.trim(),
        url: url.value.trim()
      })
    };
  },

  hasContent: (block) => !!(block.title || block.text || block.buttonText || block.url),
  summary: (block) => block.title || block.buttonText,
  convert: ({ plain }) => ({ text: plain })
};
