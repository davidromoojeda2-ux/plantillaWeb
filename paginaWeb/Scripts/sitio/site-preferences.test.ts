import { afterEach, beforeEach, expect, test, vi } from 'vitest';
// El aviso propio está desactivado (cambio consentimiento-solo-google): la prueba usa la portada de antes,
// con el aviso, para que el código comentado siga probado.
import page from './fixtures/portada-con-aviso-cookies.html?raw';
import preferencesScript from '../../wwwroot/js/site-preferences.js?raw';

const NAV_HEIGHT = 68;
const ROW = 20;
const HALFWAY = 1000;
const $ = <T extends HTMLElement>(selector: string) => document.querySelector<T>(selector)!;
const root = document.documentElement;
const focus = HTMLElement.prototype.focus;

/** Fila que ocupa cada elemento en la página simulada; por defecto, la de su orden de lectura. */
let rows = new Map<Element, number>();
const inView = (element: Element) => {
  const { top, height } = element.getBoundingClientRect();
  return height > 0 && top >= NAV_HEIGHT && top < innerHeight;
};
const scrollToShow = (element: Element) => { root.scrollTop = rows.get(element)! * ROW - innerHeight / 2; };
/** Adonde lleva el tabulador desde el elemento enfocado. */
const nextControl = () => [...document.querySelectorAll('main :is(a[href], button, input), .site-footer a[href]')]
  .find(control => document.activeElement!.compareDocumentPosition(control) & Node.DOCUMENT_POSITION_FOLLOWING)!;

// happy-dom ni maqueta ni se desplaza: cada elemento de `main` y del pie ocupa una fila, y `focus()` sigue
// las reglas del navegador (solo enfoca lo enfocable y se desplaza hasta ello salvo con `preventScroll`).
beforeEach(() => {
  vi.useFakeTimers();
  localStorage.clear();
  document.body.innerHTML = /<body[^>]*>([\s\S]*)<\/body>/.exec(page)![1]!.replace(/<script[\s\S]*?<\/script>/g, '');
  rows = new Map([...document.querySelectorAll('main *, .site-footer, .site-footer *')].map((element, row) => [element, row]));
  root.scrollTop = 0;

  vi.spyOn(Element.prototype, 'getBoundingClientRect').mockImplementation(function (this: Element) {
    if (this.matches('.site-nav')) return new DOMRect(0, 0, innerWidth, NAV_HEIGHT);
    const row = rows.get(this);
    return row === undefined ? new DOMRect() : new DOMRect(0, NAV_HEIGHT + row * ROW - root.scrollTop, innerWidth, ROW);
  });
  vi.spyOn(HTMLElement.prototype, 'focus').mockImplementation(function (this: HTMLElement, options) {
    if (!this.matches('a[href], button, input, [tabindex]')) return;
    focus.call(this, options);
    if (!options?.preventScroll && rows.has(this) && !inView(this)) scrollToShow(this);
  });
  vi.spyOn(document, 'addEventListener');
  new Function(preferencesScript)();
});
afterEach(() => {
  for (const [type, listener] of vi.mocked(document.addEventListener).mock.calls) {
    document.removeEventListener(type, listener as EventListener);
  }
  vi.restoreAllMocks();
  vi.useRealTimers();
});

const NECESSARY = '#siteNotice [data-preferences-necessary]';
const ACCEPT_ALL = '#siteNotice [data-preferences-accept-all]';

test.each([
  ['Solo necesarias', 'arriba del todo', NECESSARY, 0],
  ['Solo necesarias', 'a media página', NECESSARY, HALFWAY],
  ['Aceptar todas', 'arriba del todo', ACCEPT_ALL, 0],
  ['Aceptar todas', 'a media página', ACCEPT_ALL, HALFWAY]
])('«%s» %s no mueve la página y deja el foco en lo que se lee', (_button, _place, selector, scroll) => {
  root.scrollTop = scroll;
  $(selector).click();

  expect(root.scrollTop).toBe(scroll);
  expect(document.activeElement!.matches('main :is(h1, h2, h3, h4, p)')).toBe(true);
  expect(inView(document.activeElement!)).toBe(true);
  expect(inView(nextControl())).toBe(true);
});

test('en dos columnas, el siguiente tabulador no vuelve al principio de la segunda', () => {
  root.scrollTop = HALFWAY;
  const firstInView = [...document.querySelectorAll('main :is(h1, h2, h3, h4, p)')].find(inView)!;
  const secondColumn = [...document.querySelectorAll('main a[href]')]
    .find(link => firstInView.compareDocumentPosition(link) & Node.DOCUMENT_POSITION_FOLLOWING)!;
  rows.set(secondColumn, 0);
  $(NECESSARY).click();

  expect(inView(document.activeElement!)).toBe(true);
  expect(inView(nextControl())).toBe(true);
});

test('al final de la página el foco se queda en el pie', () => {
  root.scrollTop = rows.get($('.site-footer'))! * ROW;
  const before = root.scrollTop;
  $(NECESSARY).click();

  expect(root.scrollTop).toBe(before);
  expect($('.site-footer').contains(document.activeElement)).toBe(true);
});

test('si no empieza ningún texto a la vista, el foco va al último que se ha leído', () => {
  const [, second, ...rest] = document.querySelectorAll('main :is(h1, h2, h3, h4, p)');
  rest.forEach(block => block.remove());
  $('.site-footer').remove();
  root.scrollTop = HALFWAY;
  $(NECESSARY).click();

  expect(root.scrollTop).toBe(HALFWAY);
  expect(document.activeElement).toBe(second);
});

test('el texto enfocado no se queda enfocable al salir de él', () => {
  $(NECESSARY).click();
  const block = document.activeElement as HTMLElement;
  expect(block.getAttribute('tabindex')).toBe('-1');

  block.blur();
  expect(block.hasAttribute('tabindex')).toBe(false);
});

test('al guardar desde el panel, el foco vuelve al enlace que lo abrió', () => {
  const trigger = $('.site-footer__cookies');
  scrollToShow(trigger);
  const before = root.scrollTop;
  trigger.focus();
  trigger.click();
  $('[data-preferences-save]').click();

  expect(root.scrollTop).toBe(before);
  expect(document.activeElement).toBe(trigger);
});

test('si el panel se abrió desde el aviso, el foco va a lo que se lee', () => {
  root.scrollTop = HALFWAY;
  const trigger = $('#siteNotice [data-site-preferences]');
  trigger.focus();
  trigger.click();
  $('[data-preferences-save]').click();

  expect(root.scrollTop).toBe(HALFWAY);
  expect($('main').contains(document.activeElement)).toBe(true);
  expect(inView(document.activeElement!)).toBe(true);
});

test('con el panel recién abierto, Mayús+Tab va a su último control y no a la página', () => {
  // happy-dom no tiene `offsetParent`, con el que el script descarta los controles ocultos.
  $('[data-ads-consent]').remove();
  $('.site-footer__cookies').click();
  expect(document.activeElement).toBe($('.site-preferences__dialog'));

  const event = new KeyboardEvent('keydown', { key: 'Tab', shiftKey: true, cancelable: true });
  document.dispatchEvent(event);

  expect(event.defaultPrevented).toBe(true);
  expect(document.activeElement).toBe($('#sitePreferences [data-preferences-accept-all]'));
});
