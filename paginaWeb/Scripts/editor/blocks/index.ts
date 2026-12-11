import { bulletList, orderedList } from './list.ts';
import { callout } from './callout.ts';
import { code } from './code.ts';
import type { BlockModule, BlockOf, BlockType, Raw } from './definition.ts';
import { divider } from './divider.ts';
import { documentBlock } from './document.ts';
import { heading, HEADING_LEVELS, headingLevel } from './heading.ts';
import { image } from './image.ts';
import { paragraph } from './paragraph.ts';
import { quote } from './quote.ts';
import { table } from './table.ts';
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
  'table': table,
  'code': code,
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

export function blockOptions(documentsEnabled: boolean): BlockOption[] {
  return (Object.keys(MODULES) as BlockType[])
    .filter((type) => type !== 'document' || documentsEnabled)
    .flatMap((type): BlockOption[] => {
      const { group, description, icon } = moduleOf(type);
      if (type !== 'heading') return [{ type, label: labelOf(type), group, description, icon }];
      return HEADING_LEVELS.map((item) => ({
        type, group, label: labelOf(type, item.level), icon: glyph(`H${item.level}`), ...item
      }));
    });
}
