import { afterEach, beforeEach, expect, test, vi } from 'vitest';
import page from '../../../tests/Web.IntegrationTests/Instantaneas/portada.verified.html?raw';
import siteScript from '../../wwwroot/js/site.js?raw';

const $ = <T extends HTMLElement>(selector: string) => document.querySelector<T>(selector)!;
const button = () => $('#nav-categorias-btn');
const menu = () => $('[data-dropdown]');

/** Lo que se ve y lo que anuncia el botón, que deben coincidir siempre. */
function isOpen() {
  const visible = menu().classList.contains('is-open');
  expect(button().getAttribute('aria-expanded')).toBe(String(visible));
  return visible;
}

const point = (type: 'pointerenter' | 'pointerleave', pointerType = 'mouse') =>
  menu().dispatchEvent(new PointerEvent(type, { pointerType }));
const press = (key: string) => document.dispatchEvent(new KeyboardEvent('keydown', { key }));

beforeEach(() => {
  vi.useFakeTimers();
  document.body.innerHTML = /<header class="site-nav"[\s\S]*?<\/header>/.exec(page)![0] + '<main><a href="/otra">Otra</a></main>';
  new Function(siteScript)();
});
afterEach(() => { vi.useRealTimers(); });

test('el botón abre y cierra al momento', () => {
  button().click();
  expect(isOpen()).toBe(true);
  button().click();
  expect(isOpen()).toBe(false);
});

test('Esc cierra y deja el foco en el botón', () => {
  button().click();
  $('#nav-categorias a').focus();
  press('Escape');
  expect(isOpen()).toBe(false);
  expect(document.activeElement).toBe(button());
});

test('el ratón lo abre solo si se detiene', () => {
  point('pointerenter');
  vi.advanceTimersByTime(100);
  point('pointerleave');
  vi.advanceTimersByTime(1000);
  expect(isOpen()).toBe(false);

  point('pointerenter');
  vi.advanceTimersByTime(150);
  expect(isOpen()).toBe(true);
});

test('el clic que llega justo tras abrirlo con el ratón no lo cierra', () => {
  point('pointerenter');
  vi.advanceTimersByTime(150);
  button().click();
  expect(isOpen()).toBe(true);

  vi.advanceTimersByTime(400);
  button().click();
  expect(isOpen()).toBe(false);
});

test('al salir el ratón espera un momento antes de cerrar', () => {
  point('pointerenter');
  vi.advanceTimersByTime(150);
  point('pointerleave');
  vi.advanceTimersByTime(200);
  point('pointerenter');
  vi.advanceTimersByTime(1000);
  expect(isOpen()).toBe(true);

  point('pointerleave');
  vi.advanceTimersByTime(300);
  expect(isOpen()).toBe(false);
});

test('el dedo no lo abre al pasar', () => {
  point('pointerenter', 'touch');
  vi.advanceTimersByTime(1000);
  expect(isOpen()).toBe(false);
});

test('se cierra al pulsar fuera y al salir con el tabulador', () => {
  button().click();
  $('main').click();
  expect(isOpen()).toBe(false);

  button().click();
  $('#nav-categorias a').focus();
  $('main a').focus();
  expect(isOpen()).toBe(false);
});
