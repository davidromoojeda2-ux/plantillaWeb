import { ad } from './ad.ts';
import { bulletList, orderedList } from './list.ts';
import { callout } from './callout.ts';
import { code } from './code.ts';
import { cta } from './cta.ts';
import type { BlockModule, BlockOf, BlockType, Raw } from './definition.ts';
import { divider } from './divider.ts';
import { documentBlock } from './document.ts';
import { faq } from './faq.ts';
import { heading, HEADING_LEVELS, headingLevel } from './heading.ts';
import { image } from './image.ts';
import { paragraph } from './paragraph.ts';
import { quote } from './quote.ts';
import { table } from './table.ts';
import { video } from './video.ts';
import { glyph } from '../icons.ts';

/** Un módulo por tipo de bloque del servidor; si falta alguno, no compila. El orden es el de los menús. */
const MODULES: { [T in BlockType]: BlockModule<BlockOf<T>> } = {
  'paragraph': paragraph,
  'heading': heading,
  'document': documentBlock,
  'ordered-list': orderedList,
  'bullet-list': bulletList,
  'quote': quote,
  'callout': callout,
  'image': image,
  'video': video,
  'table': table,
  'code': code,
  'faq': faq,
  'cta': cta,
  'ad': ad,
  'divider': divider
};

export const GROUPS = [
  { id: 'text', label: 'Texto' },
  { id: 'lists', label: 'Listas' },
  { id: 'media', label: 'Multimedia' },
  { id: 'structure', label: 'Estructura' }
] as const;

export const moduleOf = (type: BlockType): BlockModule => MODULES[type] as BlockModule;

/** Bloque sin comprobar pero de un tipo conocido. */
export function isKnownBlock(item: unknown): item is Raw & { type: BlockType } {
  return !!item && typeof item === 'object' && 'type' in item
    && typeof item.type === 'string' && Object.hasOwn(MODULES, item.type);
}

/** Nombre visible. Los encabezados muestran su nivel: es como se eligen en los menús. */
export const labelOf = (type: BlockType, level?: unknown): string =>
  type === 'heading' ? `Encabezado H${headingLevel(level)}` : moduleOf(type).label;

/** Opción de los menús «Añadir bloque» y «Convertir en». */
export interface BlockOption {
  type: BlockType;
  label: string;
  group: BlockModule['group'];
  description: string;
  icon: string;
  /** Solo en los encabezados. */
  level?: number;
}

/** Bloques que solo se ofrecen en los artículos; en una página informativa no se pintarían. */
const ARTICLE_ONLY: readonly BlockType[] = ['document', 'ad'];

export function blockOptions(articleBlocks: boolean): BlockOption[] {
  return (Object.keys(MODULES) as BlockType[])
    .filter((type) => articleBlocks || !ARTICLE_ONLY.includes(type))
    .flatMap((type): BlockOption[] => {
      const { group, description, icon } = moduleOf(type);
      if (type !== 'heading') return [{ type, label: labelOf(type), group, description, icon }];
      return HEADING_LEVELS.map((item) => ({
        type, group, label: labelOf(type, item.level), icon: glyph(`H${item.level}`), ...item
      }));
    });
}
