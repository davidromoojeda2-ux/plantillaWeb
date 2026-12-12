// Generado por EditorContractTests desde Application/DTOs/ContentBlocks. No lo edites a mano.

export interface ParagraphBlock {
  type: 'paragraph';
  text: string;
}

export interface HeadingBlock {
  type: 'heading';
  level: number;
  text: string;
}

export interface OrderedListBlock {
  type: 'ordered-list';
  items: string[];
}

export interface BulletListBlock {
  type: 'bullet-list';
  items: string[];
}

export interface QuoteBlock {
  type: 'quote';
  text: string;
  attribution: string | null;
  sourceUrl: string | null;
}

export interface CalloutBlock {
  type: 'callout';
  variant: string;
  title: string | null;
  text: string;
}

export interface ImageBlock {
  type: 'image';
  imageId: string | null;
  url: string | null;
  alt: string;
  caption: string | null;
  credit: string | null;
  width: number | null;
  height: number | null;
}

export interface DocumentBlock {
  type: 'document';
  documentId: string | null;
  title: string | null;
  description: string | null;
}

export interface TableBlock {
  type: 'table';
  headers: string[];
  rows: string[][];
  caption: string | null;
}

export interface CodeBlock {
  type: 'code';
  code: string;
  language: string | null;
}

export interface DividerBlock {
  type: 'divider';
}

export interface FaqBlock {
  type: 'faq';
  questions: FaqItem[];
}

export interface CtaBlock {
  type: 'cta';
  title: string | null;
  text: string | null;
  buttonText: string;
  url: string;
}

export interface VideoBlock {
  type: 'video';
  videoId: string;
  title: string;
}

export interface AdBlock {
  type: 'ad';
}

export interface FaqItem {
  question: string;
  answer: string;
}

export type Block =
  | ParagraphBlock
  | HeadingBlock
  | OrderedListBlock
  | BulletListBlock
  | QuoteBlock
  | CalloutBlock
  | ImageBlock
  | DocumentBlock
  | TableBlock
  | CodeBlock
  | DividerBlock
  | FaqBlock
  | CtaBlock
  | VideoBlock
  | AdBlock;
