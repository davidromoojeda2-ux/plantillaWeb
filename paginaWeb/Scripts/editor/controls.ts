import type { BlockContext } from './blocks/definition.ts';
import { element } from './dom.ts';
import { sanitizeInline } from './richtext.ts';

export function plainInput(
  context: BlockContext, field: string, value: string | null, placeholder: string
): HTMLInputElement {
  const input = element('input', 'cbe-input');
  input.type = 'text';
  input.value = value ?? '';
  input.placeholder = placeholder;
  input.dataset.field = field;
  input.autocomplete = 'off';
  input.addEventListener('input', () => context.sync());
  return input;
}

/** Campo para una dirección: ruta del sitio o https. La comprueba el servidor al guardar. */
export function linkInput(
  context: BlockContext, field: string, value: string | null, placeholder: string
): HTMLInputElement {
  const input = plainInput(context, field, value, placeholder);
  input.inputMode = 'url';
  input.maxLength = context.config.maxUrlLength;
  input.setAttribute('aria-label', placeholder);
  return input;
}

/** Campo de texto con formato. Sin `onEnter`, Intro inserta un salto de línea. */
export function richInput(
  context: BlockContext, value: string, placeholder: string,
  onEnter: () => void = () => { document.execCommand('insertLineBreak'); }
): HTMLElement {
  const rich = element('div', 'cbe-rich');
  rich.contentEditable = 'true';
  rich.dataset.field = 'text';
  rich.dataset.placeholder = placeholder;
  rich.setAttribute('role', 'textbox');
  rich.setAttribute('aria-multiline', 'true');
  rich.innerHTML = sanitizeInline(value);

  rich.addEventListener('input', () => context.sync());
  rich.addEventListener('focus', () => context.format.activate(rich));
  rich.addEventListener('blur', () => context.format.scheduleHide());
  rich.addEventListener('keydown', (event) => {
    if (event.key === 'Enter' && !event.shiftKey) {
      event.preventDefault();
      onEnter();
      context.sync();
      return;
    }

    if ((!event.ctrlKey && !event.metaKey) || event.altKey) return;
    const key = event.key.toLowerCase();
    if (event.shiftKey && key === 'h') {
      event.preventDefault();
      context.format.apply('mark', rich);
    } else if (!event.shiftKey && key === 'k') {
      event.preventDefault();
      context.format.apply('createLink', rich);
    }
  });
  rich.addEventListener('paste', (event) => {
    const html = event.clipboardData?.getData('text/html');
    const plain = event.clipboardData?.getData('text/plain');
    if (html || plain) event.preventDefault();
    if (html) document.execCommand('insertHTML', false, sanitizeInline(html));
    else if (plain) document.execCommand('insertText', false, plain);
    context.sync();
  });
  return rich;
}
