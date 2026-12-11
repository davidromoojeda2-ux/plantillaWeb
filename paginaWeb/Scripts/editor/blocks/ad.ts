import type { AdBlock } from '../blocks.generated.ts';
import { element } from '../dom.ts';
import { glyph } from '../icons.ts';
import type { BlockModule } from './definition.ts';

export const ad: BlockModule<AdBlock> = {
  label: 'Anuncio',
  group: 'structure',
  description: 'Sitio para la publicidad del artículo',
  icon: glyph('Ad'),
  normalize: () => ({ type: 'ad' }),
  build: () => ({
    body: element('div', 'cbe-block-body cbe-ad-body',
      '<strong>Anuncio</strong>'
      + '<span>Sustituye al anuncio automático si hay una unidad «Bloque Anuncio» activa en Publicidad. '
      + 'Se muestran tres como máximo, y nunca al principio, al final ni seguidos.</span>'),
    read: () => ({ type: 'ad' })
  }),
  hasContent: () => false,
  summary: () => ''
};
