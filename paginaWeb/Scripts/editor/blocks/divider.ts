import type { DividerBlock } from '../blocks.generated.ts';
import { element } from '../dom.ts';
import { glyph } from '../icons.ts';
import type { BlockModule } from './definition.ts';

export const divider: BlockModule<DividerBlock> = {
  label: 'Separador',
  group: 'structure',
  description: 'Línea para separar secciones',
  icon: glyph('—'),
  normalize: () => ({ type: 'divider' }),
  build: () => ({
    body: element('div', 'cbe-block-body cbe-divider-body',
      '<span class="cbe-divider-line"></span><span>Separador visual</span><span class="cbe-divider-line"></span>'),
    read: () => ({ type: 'divider' })
  }),
  hasContent: () => false,
  summary: () => ''
};
