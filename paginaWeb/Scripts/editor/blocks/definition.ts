import type { Block } from '../blocks.generated.ts';
import type { EditorConfig } from '../config.ts';
import type { InlineToolbar } from '../inline-toolbar.ts';
import type { PickedDocument } from '../libraries.ts';

export type BlockType = Block['type'];
export type BlockOf<T extends BlockType> = Extract<Block, { type: T }>;

/** Datos sin comprobar: lo guardado, lo que devuelve la IA o un bloque de otro tipo. */
export type Raw = Readonly<Record<string, unknown>>;

/** Lo que un bloque puede pedir al editor. */
export interface BlockContext {
  readonly config: EditorConfig;
  /** Se cancela al desmontar el editor: lo que cuelgue de la página debe soltarse con ella. */
  readonly signal: AbortSignal;
  readonly format: InlineToolbar;
  /** Documentos conocidos por id; se carga al abrir el editor. */
  readonly documents: Map<string, PickedDocument>;
  /** Vuelca los bloques en el campo que se envía. */
  sync(): void;
  /** Guarda el estado actual para poder deshacer el cambio que viene. */
  checkpoint(): void;
  notify(message: string): void;
  offerUndo(message: string): void;
  confirm(message: string, title: string, acceptLabel?: string): Promise<boolean>;
  /** Abre el menú de bloques; el elegido sustituye al bloque que contiene `field`. */
  replaceFrom(field: HTMLElement): void;
}

/** Controles de un bloque ya montado. */
export interface BlockView<B extends Block = Block> {
  body: HTMLElement;
  read(): B;
  /** Repinta lo que depende de datos que llegan tarde (catálogo de documentos). */
  refresh?(): void;
}

/** Todo lo que el editor sabe de un tipo de bloque. Añadir uno: un módulo aquí y su línea en `index.ts`. */
export interface BlockModule<B extends Block = Block> {
  label: string;
  group: 'text' | 'lists' | 'media' | 'structure';
  description: string;
  /** HTML constante. */
  icon: string;
  /** Completa y corrige datos sin comprobar. Con `{}` devuelve un bloque nuevo. */
  normalize(raw: Raw, config: EditorConfig): B;
  build(block: B, context: BlockContext): BlockView<B>;
  hasContent(block: B): boolean;
  /** Texto para reconocer el bloque al confirmar que se elimina. */
  summary(block: B, context: BlockContext): string;
  /** Datos del bloque nuevo al convertir otro. Si falta, se conservan los datos con el mismo nombre y `text`. */
  convert?(source: ConversionSource): Raw;
  /** Lo que se pierde al convertir este bloque en otro; si falta, no se avisa. */
  lostOnConvert?: string;
}

export interface ConversionSource {
  data: Raw;
  /** Texto del bloque de origen, con formato. */
  rich: string;
  /** Lo mismo sin formato; en una imagen, su texto alternativo. */
  plain: string;
}

export const text = (value: unknown): string => (value ? String(value) : '');
export const optional = (value: unknown): string | null => (value ? String(value) : null);
export const list = (value: unknown): unknown[] => (Array.isArray(value) ? value : []);
