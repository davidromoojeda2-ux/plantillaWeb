import { afterEach, describe, expect, test } from 'vitest';
import { readConfig } from './config.ts';
import { mount, type EditorHandle } from './mount.ts';
import { button } from './testing.ts';

const handles: EditorHandle[] = [];

function start(blocks: unknown[]) {
  const host = document.createElement('div');
  host.dataset.articleBlocks = 'true';
  document.body.append(host);
  const handle = mount(host, JSON.stringify(blocks), readConfig(host), {});
  handles.push(handle);
  return { handle, cards: () => [...host.querySelectorAll<HTMLElement>('.cbe-block')] };
}

afterEach(() => {
  for (const handle of handles.splice(0)) handle.dispose();
  document.body.innerHTML = '';
});

describe('menú de un bloque', () => {
  test('ofrece ancho completo, mover y eliminar', () => {
    const { cards } = start([{ type: 'paragraph', text: 'uno' }, { type: 'paragraph', text: 'dos' }]);
    button(cards()[0]!, 'Opciones del bloque').click();
    const labels = [...document.querySelectorAll('.cbe-inserter-menu [role="menuitem"], .cbe-inserter-menu [role="menuitemcheckbox"]')]
      .map((item) => item.textContent ?? '');
    expect(labels.some((label) => label.startsWith('Ancho completo'))).toBe(true);
    expect(labels.some((label) => label.startsWith('Mover arriba'))).toBe(true);
    expect(labels.some((label) => label.startsWith('Mover abajo'))).toBe(true);
    expect(labels.some((label) => label.startsWith('Eliminar'))).toBe(true);
  });

  test('el ancho completo solo cambia la vista: el JSON no cambia', () => {
    const blocks = [{ type: 'paragraph', text: 'uno' }];
    const { handle, cards } = start(blocks);
    const before = handle.json();
    button(cards()[0]!, 'Opciones del bloque').click();
    const wide = document.querySelector<HTMLButtonElement>('.cbe-inserter-menu [role="menuitemcheckbox"]')!;
    wide.click();
    expect(cards()[0]!.classList.contains('is-wide')).toBe(true);
    expect(handle.json()).toBe(before);

    button(cards()[0]!, 'Opciones del bloque').click();
    const again = document.querySelector<HTMLButtonElement>('.cbe-inserter-menu [role="menuitemcheckbox"]')!;
    expect(again.getAttribute('aria-checked')).toBe('true');
    again.click();
    expect(cards()[0]!.classList.contains('is-wide')).toBe(false);
  });
});

describe('menú de inserción', () => {
  test('el filtro deja solo los bloques que coinciden', () => {
    start([{ type: 'paragraph', text: 'uno' }]);
    button(document.body, 'Añadir bloque').click();
    const filter = document.querySelector<HTMLInputElement>('.cbe-inserter-menu input[type="search"]')!;
    expect(filter.placeholder).toBe('Filtrar');
    filter.value = 'tabla';
    filter.dispatchEvent(new Event('input'));
    const visible = [...document.querySelectorAll<HTMLElement>('.cbe-inserter-option')].filter((option) => !option.hidden);
    expect(visible.map((option) => option.querySelector('.cbe-inserter-label')?.textContent)).toEqual(['Tabla']);
  });
});
