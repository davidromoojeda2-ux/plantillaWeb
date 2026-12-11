// Ayudas de las pruebas: montan el editor como lo hace un formulario y lo manejan desde fuera.
import { vi } from 'vitest';
import { readConfig } from './config.ts';
import type { ValidationIssue } from './issues.ts';
import { mount } from './mount.ts';

export type Json = Record<string, unknown>;

export interface Screen {
  root: HTMLElement;
  editor: {
    focusBlock(index: number): boolean;
    markIssues(issues: ValidationIssue[]): void;
    clearIssueMarks(): void;
    replaceBlocks(blocks: unknown): void;
  };
  /** El cuerpo tal como se enviaría al servidor. */
  saved(): Json[];
  cards(): HTMLElement[];
  card(index: number): HTMLElement;
}

export function open(blocks: unknown, data: Record<string, string> = {}): Screen {
  document.body.className = '';
  document.body.innerHTML = '<input type="hidden" name="__RequestVerificationToken" value="ficha"><div></div>';
  const root = document.querySelector<HTMLElement>('div')!;
  Object.assign(root.dataset, {
    uploadUrl: '/admin/subir',
    articleId: 'a1',
    allowedImageHosts: 'img.unautonomo.com, cdn.unautonomo.com',
    ...data
  });
  const handle = mount(root, typeof blocks === 'string' ? blocks : JSON.stringify(blocks), readConfig(root));

  const cards = () => [...root.querySelectorAll<HTMLElement>('.cbe-block')];
  return {
    root,
    editor: {
      focusBlock: (index) => handle.focusBlock(index),
      markIssues: (issues) => handle.markIssues(issues),
      clearIssueMarks: () => handle.clearIssueMarks(),
      replaceBlocks: (replacement) => handle.replaceBlocks(JSON.stringify(replacement))
    },
    saved: () => JSON.parse(handle.json()) as Json[],
    cards,
    card: (index) => cards()[index]!
  };
}

export const field = (card: HTMLElement, name: string): HTMLElement =>
  card.querySelector<HTMLElement>(`[data-field="${name}"]`)!;

export function write(control: HTMLElement, value: string): void {
  if (control.classList.contains('cbe-rich')) control.innerHTML = value;
  else (control as HTMLInputElement).value = value;
  control.dispatchEvent(new Event('input', { bubbles: true }));
}

export function button(scope: ParentNode, text: string): HTMLButtonElement {
  const found = [...scope.querySelectorAll('button')].find(
    (item) => (item.textContent ?? '').includes(text) || item.getAttribute('aria-label')?.includes(text)
  );
  if (!found) throw new Error(`No hay ningún botón «${text}»`);
  return found;
}

export function press(target: HTMLElement, key: string, init: KeyboardEventInit = {}): KeyboardEvent {
  const event = new KeyboardEvent('keydown', { key, bubbles: true, cancelable: true, ...init });
  target.dispatchEvent(event);
  return event;
}

export const menu = (): HTMLElement => document.querySelector<HTMLElement>('.cbe-inserter-menu')!;
export const snackbar = (): HTMLElement =>
  [...document.querySelectorAll<HTMLElement>('.cbe-snackbar')].find((item) => !item.hidden)!;
export const status = (screen: Screen): string => screen.root.querySelector('.cbe-status')!.textContent ?? '';

/** Deja terminar las peticiones y los diálogos simulados. */
export const settle = (): Promise<void> => new Promise((resolve) => setTimeout(resolve, 5));

/** Abre «Opciones del bloque» y pulsa una opción. */
export async function blockAction(card: HTMLElement, text: string): Promise<void> {
  button(card, 'Opciones del bloque').click();
  button(menu(), text).click();
  await settle();
}

/** Sustituye el diálogo de confirmación del panel. */
export function answer(value: boolean) {
  const dialog = vi.fn((_message: string, _options?: unknown) => Promise.resolve(value));
  window.appConfirm = dialog;
  return dialog;
}

const everyType = {
  paragraph: { type: 'paragraph', text: 'Un <strong>párrafo</strong> con <a href="/guia">enlace</a>' },
  heading: { type: 'heading', level: 3, text: 'Un subtítulo' },
  orderedList: { type: 'ordered-list', items: ['Uno', 'Dos'] },
  bulletList: { type: 'bullet-list', items: ['Coste: 100 €', 'Otro'] },
  quote: { type: 'quote', text: 'Una cita', attribution: 'IDAE', sourceUrl: 'https://www.idae.es/' },
  callout: { type: 'callout', variant: 'warning', title: 'Ojo', text: 'Un aviso' },
  image: {
    type: 'image', imageId: 'i1', url: 'https://img.unautonomo.com/a.webp', alt: 'Un tejado',
    caption: 'Pie', credit: 'Agencia', width: 800, height: 600
  },
  document: { type: 'document', documentId: 'd1', title: 'Guía', description: 'En PDF' },
  table: { type: 'table', headers: ['Año', 'Ahorro'], rows: [['1', '300 €'], ['2', '']], caption: 'Ahorro' },
  code: { type: 'code', code: '{ "a": 1 }', language: 'json' },
  faq: { type: 'faq', questions: [{ question: '¿Cuánto dura?', answer: 'Unos <strong>25 años</strong>' }] },
  cta: { type: 'cta', title: 'Calcula', text: null, buttonText: 'Abrir', url: '/calculadora-solar' },
  video: { type: 'video', videoId: 'M7lc1UVf-VE', title: 'Un vídeo' },
  ad: { type: 'ad' },
  divider: { type: 'divider' }
} satisfies Record<string, Json>;

export const SAMPLE = everyType;
export const EVERY_TYPE: Json[] = Object.values(everyType);
