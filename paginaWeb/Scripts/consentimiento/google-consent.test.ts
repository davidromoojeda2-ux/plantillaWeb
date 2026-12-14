import { afterEach, beforeEach, expect, test, vi } from 'vitest';
import { openGoogleMessage, revealWhenGdprApplies, type GoogleFcCallback } from './google-consent.ts';

const $ = <T extends HTMLElement>(selector: string) => document.querySelector<T>(selector)!;

/** Lo que haría Funding Choices al cargar: ejecutar lo encolado con la respuesta de `__tcfapi`. */
function googleLoads(gdprApplies: boolean | undefined, success = true) {
  const showRevocationMessage = vi.fn();
  window.__tcfapi = (_command, _version, callback) => callback({ ...(gdprApplies === undefined ? {} : { gdprApplies }) }, success);
  window.googlefc = { ...window.googlefc, showRevocationMessage };
  flush();
  return showRevocationMessage;
}

function flush() {
  const queue: GoogleFcCallback[] = window.googlefc?.callbackQueue ?? [];
  for (const callback of queue.splice(0)) {
    callback.CONSENT_DATA_READY?.();
    callback.CONSENT_API_READY?.();
  }
}

function click(element: HTMLElement) {
  const event = new MouseEvent('click', { bubbles: true, cancelable: true });
  element.dispatchEvent(event);
  return event;
}

beforeEach(() => {
  document.body.innerHTML = `
    <ul><li data-google-consent hidden><a id="pie" href="/info/politica-de-cookies#preferencias" data-google-consent-open>Configurar cookies</a></li></ul>
    <a id="boton" href="/info/politica-de-cookies#preferencias" data-google-consent data-google-consent-open hidden>Configurar cookies</a>
    <a id="otro" href="/contacto">Contacto</a>`;
  document.addEventListener('click', openGoogleMessage);
});

afterEach(() => {
  document.removeEventListener('click', openGoogleMessage);
  delete window.googlefc;
  delete window.__tcfapi;
});

test('los enlaces siguen ocultos mientras Google no carga', () => {
  revealWhenGdprApplies();

  expect($('li').hidden).toBe(true);
  expect($('#boton').hidden).toBe(true);
  expect(window.googlefc?.callbackQueue).toHaveLength(1);
});

test('se muestran cuando Google informa de que el RGPD se aplica', () => {
  revealWhenGdprApplies();
  googleLoads(true);

  expect($('li').hidden).toBe(false);
  expect($('#boton').hidden).toBe(false);
});

test.each([
  ['el RGPD no se aplica', false, true],
  ['Google no dice si se aplica', undefined, true],
  ['la llamada a __tcfapi falla', true, false]
])('siguen ocultos si %s', (_case, gdprApplies, success) => {
  revealWhenGdprApplies();
  googleLoads(gdprApplies, success);

  expect($('li').hidden).toBe(true);
  expect($('#boton').hidden).toBe(true);
});

test('sin enlaces en la página no encola nada', () => {
  document.body.innerHTML = '<p>Sin enlaces</p>';
  revealWhenGdprApplies();

  expect(window.googlefc).toBeUndefined();
});

test('al pulsar «Configurar cookies» se reabre el mensaje de Google sin salir de la página', () => {
  revealWhenGdprApplies();
  const showRevocationMessage = googleLoads(true);

  const event = click($('#pie'));
  flush();

  expect(event.defaultPrevented).toBe(true);
  expect(showRevocationMessage).toHaveBeenCalledOnce();
});

test('sin Google cargado el enlace lleva a la política de cookies', () => {
  const event = click($('#boton'));

  expect(event.defaultPrevented).toBe(false);
  expect(window.googlefc).toBeUndefined();
});

test('los demás enlaces no se tocan', () => {
  revealWhenGdprApplies();
  const showRevocationMessage = googleLoads(true);

  const event = click($('#otro'));
  flush();

  expect(event.defaultPrevented).toBe(false);
  expect(showRevocationMessage).not.toHaveBeenCalled();
});
