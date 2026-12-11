import type { FaqBlock, FaqItem } from '../blocks.generated.ts';
import { plainInput, richInput } from '../controls.ts';
import { actionButton, element, fieldGroup, iconButton, truncate } from '../dom.ts';
import { glyph, ICONS } from '../icons.ts';
import { plainText, sanitizeInline } from '../richtext.ts';
import { list, text, type BlockContext, type BlockModule, type Raw } from './definition.ts';

const EMPTY: FaqItem = { question: '', answer: '' };

export const faq: BlockModule<FaqBlock> = {
  label: 'Preguntas frecuentes',
  group: 'structure',
  description: 'Preguntas con respuesta desplegable',
  icon: glyph('?'),
  lostOnConvert: 'se perderán las preguntas y sus respuestas',

  normalize(raw, config) {
    const questions = list(raw.questions).slice(0, config.maxListItems).map((item) => {
      const { question, answer } = (item ?? {}) as Raw;
      return { question: text(question), answer: text(answer) };
    });
    return { type: 'faq', questions: questions.length ? questions : [EMPTY] };
  },

  build(block, context) {
    const body = element('div', 'cbe-block-body');
    const items = element('div', 'cbe-faq');
    for (const item of block.questions) items.append(buildItem(context, items, item));

    const add = actionButton('cbe-btn cbe-btn-small', `${ICONS.plus}<span>Añadir pregunta</span>`, () => {
      if (items.children.length >= context.config.maxListItems) {
        context.notify(`No puede haber más de ${context.config.maxListItems} preguntas.`);
        return;
      }
      const item = buildItem(context, items, EMPTY);
      items.append(item);
      context.sync();
      item.querySelector('input')?.focus();
    });
    const controls = element('div', 'cbe-list-controls');
    controls.append(add);
    body.append(items, controls);

    return {
      body,
      read: () => ({
        type: 'faq',
        questions: [...items.children].map(readItem).filter((item) => item.question || plainText(item.answer))
      })
    };
  },

  hasContent: (block) => block.questions.length > 0,
  summary: (block) => block.questions.map((item) => item.question).join(' · '),
  convert: ({ rich }) => ({ questions: [{ question: '', answer: rich }] })
};

function buildItem(context: BlockContext, items: HTMLElement, { question, answer }: FaqItem): HTMLElement {
  const item = element('div', 'cbe-faq-item');
  const questionInput = plainInput(context, 'question', question, '¿Cuánto cuesta instalar placas solares?');
  const answerInput = richInput(context, answer, 'Respuesta breve y completa...');
  answerInput.dataset.field = 'answer';
  item.append(
    fieldGroup('Pregunta', questionInput),
    fieldGroup('Respuesta', answerInput),
    iconButton('Eliminar pregunta', ICONS.trash, () => void removeItem(context, items, item), 'cbe-icon-btn-danger'));
  return item;
}

function readItem(item: Element): FaqItem {
  return {
    question: item.querySelector<HTMLInputElement>('[data-field="question"]')!.value.trim(),
    answer: sanitizeInline(item.querySelector('[data-field="answer"]')!.innerHTML)
  };
}

async function removeItem(context: BlockContext, items: HTMLElement, item: HTMLElement): Promise<void> {
  const { question, answer } = readItem(item);
  const content = question || plainText(answer);
  if (content) {
    const accepted = await context.confirm(`Se quitará la pregunta “${truncate(content, 80)}”.`, 'Quitar pregunta');
    if (!accepted || !item.isConnected) return;
  }

  context.checkpoint();
  if (items.children.length > 1) item.remove();
  else item.replaceWith(buildItem(context, items, EMPTY));
  context.sync();
  if (content) context.offerUndo('Pregunta quitada.');
}
