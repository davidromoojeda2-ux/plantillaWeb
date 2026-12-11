import type { BulletListBlock, OrderedListBlock } from '../blocks.generated.ts';
import { richInput } from '../controls.ts';
import { actionButton, element, iconButton, truncate } from '../dom.ts';
import { glyph, ICONS } from '../icons.ts';
import { decorateListLead, plainText, sanitizeInline } from '../richtext.ts';
import { list, type BlockContext, type BlockModule } from './definition.ts';

export const orderedList = listModule<OrderedListBlock>(
  'ordered-list', 'ol', 'Lista numerada', 'Pasos o elementos en orden', glyph('1.'));
export const bulletList = listModule<BulletListBlock>(
  'bullet-list', 'ul', 'Lista con viñetas', 'Elementos sin orden', ICONS.bulletList);

function listModule<B extends OrderedListBlock | BulletListBlock>(
  type: B['type'], tag: 'ol' | 'ul', label: string, description: string, icon: string
): BlockModule<B> {
  const make = (items: string[]) => ({ type, items }) as B;

  return {
    label,
    group: 'lists',
    description,
    icon,

    normalize(raw, config) {
      const items = list(raw.items).slice(0, config.maxListItems).map((item) => String(item ?? ''));
      return make(items.length ? items : ['']);
    },

    build(block, context) {
      const body = element('div', 'cbe-block-body');
      const items = element(tag, 'cbe-list');
      items.dataset.field = 'items';
      block.items.forEach((item) => appendItem(context, items, item));

      const controls = element('div', 'cbe-list-controls');
      const add = actionButton('cbe-btn cbe-btn-small', `${ICONS.plus}<span>Añadir elemento</span>`,
        () => addItem(context, items));
      const remove = actionButton('cbe-btn cbe-btn-small cbe-btn-muted', 'Quitar último', () => {
        if (items.lastElementChild) void removeItem(context, items, items.lastElementChild);
      });
      remove.title = 'Quitar el último elemento de la lista';
      controls.append(add, remove);
      body.append(items, controls);

      return {
        body,
        read: () => make([...items.querySelectorAll(':scope > li .cbe-rich')]
          .map((item) => sanitizeInline(item.innerHTML))
          .filter((item) => plainText(item)))
      };
    },

    hasContent: (block) => block.items.length > 0,
    summary: (block) => plainText(block.items.join(' · ')),
    convert: ({ data, rich }) => ({ items: list(data.items).length ? data.items : [rich] })
  };
}

function appendItem(context: BlockContext, items: HTMLElement, value: string): HTMLElement | null {
  const { maxListItems } = context.config;
  if (items.children.length >= maxListItems) {
    context.notify(`La lista no puede superar los ${maxListItems} elementos.`);
    return null;
  }

  const item = element('li', 'cbe-list-item');
  const rich = richInput(context, value, 'Elemento de la lista...', () => addItem(context, items));
  rich.dataset.field = 'item';
  decorateListLead(rich);
  rich.addEventListener('blur', () => decorateListLead(rich));
  item.append(rich, iconButton('Eliminar elemento', ICONS.trash,
    () => void removeItem(context, items, item), 'cbe-icon-btn-danger cbe-list-remove'));
  items.append(item);
  return rich;
}

function addItem(context: BlockContext, items: HTMLElement): void {
  const added = appendItem(context, items, '');
  if (!added) return;
  added.focus();
  context.sync();
}

async function removeItem(context: BlockContext, items: HTMLElement, item: Element): Promise<void> {
  const rich = item.querySelector('.cbe-rich');
  const content = plainText(rich?.innerHTML ?? '');
  if (content) {
    const accepted = await context.confirm(
      `Se quitará el elemento “${truncate(content, 80)}” de la lista.`, 'Quitar elemento');
    if (!accepted || !item.isConnected) return;
  }

  context.checkpoint();
  if (items.children.length > 1) item.remove();
  else if (rich) rich.innerHTML = '';
  context.sync();
  if (content) context.offerUndo('Elemento de la lista quitado.');
}
