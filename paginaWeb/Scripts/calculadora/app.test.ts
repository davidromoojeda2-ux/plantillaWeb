import { afterEach, beforeEach, describe, expect, test, vi } from 'vitest';
import page from '../../../tests/Web.IntegrationTests/Instantaneas/calculadora-solar.verified.html?raw';
import { startCalculator } from './app.ts';
import type { Fetcher } from './api.ts';
import type { EstimateRequest } from './contract.ts';
import sample from './estimate.sample.json';
import type { Geolocator } from './location.ts';

const $ = <T extends HTMLElement>(selector: string) => document.querySelector<T>(selector)!;
const panel = (step: number) => $(`[data-panel="${step}"]`);
const visiblePanels = () => [1, 2, 3, 4, 5].filter(step => !panel(step).hidden);
const next = () => $('[data-next]').click();
const errorOf = (field: string) => $(`#error-${field}`);

function choose(name: string, value: string) {
  const input = $<HTMLInputElement>(`input[name="${name}"][value="${value}"]`);
  input.checked = true;
  input.dispatchEvent(new Event('change', { bubbles: true }));
}

function write(name: string, value: string) {
  const input = $<HTMLInputElement>(`[name="${name}"]`);
  input.value = value;
  input.dispatchEvent(new Event('input', { bubbles: true }));
}

const reply = (status = 200, body: unknown = sample.response) => new Response(JSON.stringify(body), { status });
let fetcher: ReturnType<typeof vi.fn<Fetcher>>;
const sent = (call = -1): EstimateRequest => JSON.parse(fetcher.mock.calls.at(call)![1].body as string);
const settle = () => vi.advanceTimersByTimeAsync(250);

function start(extra: { geolocator?: Geolocator; copy?: (text: string) => Promise<void>; save?: (file: Blob, name: string) => void } = {}) {
  startCalculator($('.calc'), { fetcher, ...extra });
}

async function reachResult() {
  next();
  next();
  write('locationId', 'sevilla');
  next();
  next();
  await settle();
}

beforeEach(() => {
  vi.useFakeTimers();
  document.body.innerHTML = /<main[\s\S]*<\/main>/.exec(page)![0];
  fetcher = vi.fn<Fetcher>(async () => reply());
});
afterEach(() => { vi.useRealTimers(); });

describe('recorrido', () => {
  test('lleva por los cinco pasos con el foco en cada título y calcula al final', async () => {
    start();
    expect(visiblePanels()).toEqual([1]);

    next();
    expect(visiblePanels()).toEqual([2]);
    expect(document.activeElement).toBe(panel(2).querySelector('h2'));

    next();
    write('locationId', 'sevilla');
    next();
    expect($('[data-next]').textContent).toBe('Ver mi estimación');
    expect(fetcher).not.toHaveBeenCalled();

    next();
    await settle();
    expect(visiblePanels()).toEqual([5]);
    expect(fetcher).toHaveBeenCalledOnce();
    expect(sent()).toMatchObject({ property: 'house', monthlyBill: 80, locationId: 'sevilla', battery: 'without' });
    expect($('[data-result]').textContent).toContain(sample.response.proposals[0]!.payback);
    expect($('[data-summary]').textContent).toContain('amortización');
    expect($('[data-next]').hidden).toBe(true);
  });

  test('no deja avanzar sin provincia ni saltar a pasos sin ver', () => {
    start();
    next();
    next();
    next();
    expect(visiblePanels()).toEqual([3]);
    expect(errorOf('locationId').hidden).toBe(false);
    expect($('[name="locationId"]').getAttribute('aria-invalid')).toBe('true');
    expect(document.activeElement).toBe($('[name="locationId"]'));
    expect($<HTMLButtonElement>('[data-go="4"]').disabled).toBe(true);

    write('locationId', 'madrid');
    expect(errorOf('locationId').hidden).toBe(true);
  });

  test('cambiar una respuesta conserva las demás y recalcula', async () => {
    start();
    await reachResult();

    $('[data-go="2"]').click();
    write('monthlyBill', '120');
    $('[data-go="5"]').click();
    await settle();

    expect(sent()).toMatchObject({ monthlyBill: 120, locationId: 'sevilla' });
    expect($('[data-trail-item="2"]').textContent).toContain('120 € al mes');
  });

  test('la cubierta plana no pregunta la orientación', async () => {
    start();
    choose('pitch', 'flat');
    expect($('[data-field="orientation"]').hidden).toBe(true);
    await reachResult();
    expect(sent()).not.toHaveProperty('orientation');
  });

  test('se puede indicar el consumo en kWh', async () => {
    start();
    choose('usage', 'kwh');
    expect($('[data-field="monthlyBill"]').hidden).toBe(true);
    write('annualKwh', '3.500');
    await reachResult();
    expect(sent()).toMatchObject({ annualKwh: 3500 });
  });

  test('el precio y la capacidad de la batería solo se ven y se envían con batería', async () => {
    const battery = () => $('[data-field="batteryCost"]');
    start();
    await reachResult();
    expect(battery().hidden).toBe(true);
    expect(sent()).not.toHaveProperty('batteryCost');

    $('[data-go="4"]').click();
    choose('battery', 'with');
    $('[data-go="5"]').click();
    expect(battery().hidden).toBe(false);
    write('batteryCost', '3.500');
    write('batteryCapacityKwh', '7,5');
    await settle();
    expect(sent()).toMatchObject({ battery: 'with', batteryCost: 3500, batteryCapacityKwh: 7.5 });

    $('[data-go="4"]').click();
    choose('battery', 'without');
    $('[data-go="5"]').click();
    await settle();
    expect(battery().hidden).toBe(true);
    expect(sent()).not.toHaveProperty('batteryCost');
    expect(sent()).not.toHaveProperty('batteryCapacityKwh');
  });

  test('la casilla de las ayudas solo aparece para un inmueble con alguna ayuda', async () => {
    const aid = () => $('[data-field="meetsAidRequirements"]');
    start();
    $<HTMLInputElement>('[name="meetsAidRequirements"]').checked = true;
    choose('property', 'business');
    expect(aid().hidden).toBe(true);
    await reachResult();
    expect(sent()).toMatchObject({ property: 'business', meetsAidRequirements: false });

    $('[data-go="1"]').click();
    choose('property', 'flat');
    $('[data-go="5"]').click();
    await settle();
    expect(aid().hidden).toBe(false);
    expect(sent()).toMatchObject({ property: 'flat', meetsAidRequirements: true });
  });

  test('el deslizador y el campo de la factura van a la par', () => {
    start();
    const range = $<HTMLInputElement>('#calc-bill-range');
    range.value = '150';
    range.dispatchEvent(new Event('input', { bubbles: true }));
    expect($<HTMLInputElement>('[name="monthlyBill"]').value).toBe('150');

    write('monthlyBill', '200');
    expect(range.value).toBe('200');
  });

  test('la dirección de la página no cambia', async () => {
    const before = location.href;
    start();
    await reachResult();
    expect(location.href).toBe(before);
  });
});

describe('resultado', () => {
  test('afinar varios datos seguidos hace un solo cálculo', async () => {
    start();
    await reachResult();
    write('energyPrice', '0,1');
    write('energyPrice', '0,18');
    await settle();

    expect(fetcher).toHaveBeenCalledTimes(2);
    expect(sent()).toMatchObject({ energyPrice: 0.18 });
  });

  test('un error del servidor lleva al paso del dato y lo enfoca', async () => {
    fetcher.mockResolvedValueOnce(reply(400, { title: 'x', errors: { monthlyBill: ['Entre 15 y 1.000 €.'] } }));
    start();
    write('monthlyBill', '5');
    await reachResult();

    expect(visiblePanels()).toEqual([2]);
    expect(errorOf('monthlyBill').textContent).toBe('Entre 15 y 1.000 €.');
    expect(document.activeElement).toBe($('[name="monthlyBill"]'));
  });

  test('un error al afinar se señala en su campo, sin dejar un resultado que no corresponde', async () => {
    start();
    await reachResult();
    fetcher.mockResolvedValueOnce(reply(400, { title: 'x', errors: { quote: ['Indica el número de placas.'] } }));
    write('quote', '6000');
    await settle();

    expect(visiblePanels()).toEqual([5]);
    expect($<HTMLDetailsElement>('[data-refine]').open).toBe(true);
    expect(errorOf('quote').textContent).toBe('Indica el número de placas.');
    expect($('[data-result]').childElementCount).toBe(0);
    expect($('[data-copy]').hidden).toBe(true);
  });

  test('mientras se escribe, un error se señala sin quitar el foco', async () => {
    start();
    await reachResult();
    fetcher.mockResolvedValueOnce(reply(400, { title: 'x', errors: { panels: ['Indica cuántas placas.'] } }));
    $('[name="quote"]').focus();
    write('quote', '6000');
    await settle();

    expect(errorOf('panels').textContent).toBe('Indica cuántas placas.');
    expect(document.activeElement).toBe($('[name="quote"]'));
    expect($('[data-summary]').textContent).toBe('Indica cuántas placas.');

    // Al borrar el presupuesto, las placas dejan de hacer falta.
    write('quote', '');
    await settle();
    expect(errorOf('panels').hidden).toBe(true);
  });

  test('si el servidor falla, conserva las respuestas y deja reintentar', async () => {
    fetcher.mockRejectedValueOnce(new TypeError('red'));
    start();
    await reachResult();

    expect($('[data-failure]').hidden).toBe(false);
    expect($<HTMLSelectElement>('[name="locationId"]').value).toBe('sevilla');

    $('[data-retry]').click();
    await settle();
    expect($('[data-failure]').hidden).toBe(true);
    expect($('[data-result]').childElementCount).toBeGreaterThan(0);
  });

  test('copia el resumen del servidor, y lo dice si no puede', async () => {
    const copy = vi.fn(async (_: string) => {});
    start({ copy });
    await reachResult();
    $('[data-copy]').click();
    await settle();
    expect(copy).toHaveBeenCalledWith(sample.response.summary);
    expect($('[data-copied]').textContent).toBe('Resumen copiado.');

    copy.mockRejectedValueOnce(new Error('sin permiso'));
    $('[data-copy]').click();
    await settle();
    expect($('[data-copied]').textContent).toContain('No se ha podido copiar');
  });
});

describe('informe en PDF', () => {
  const pdf = () => new Response('%PDF', {
    headers: { 'Content-Type': 'application/pdf', 'Content-Disposition': 'attachment; filename=estimacion-solar-2026-12-10.pdf' }
  });
  const button = () => $<HTMLButtonElement>('[data-report]');
  const status = () => $('[data-copied]').textContent;

  test('el botón solo aparece con un resultado', async () => {
    start({ save: vi.fn() });
    expect(button().hidden).toBe(true);
    await reachResult();
    expect(button().hidden).toBe(false);

    $('[data-go="2"]').click();
    expect(button().hidden).toBe(true);
  });

  test('descarga el informe de las respuestas que se ven, una sola vez', async () => {
    const save = vi.fn();
    start({ save });
    await reachResult();
    const shown = sent();
    let answer = (_: Response) => {};
    fetcher.mockReturnValueOnce(new Promise(resolve => { answer = resolve; }));

    button().click();
    button().click();
    expect(status()).toBe('Preparando el PDF…');
    expect($('[data-copied]').parentElement).toBe(button().parentElement); // en la misma barra fija: siempre a la vista
    expect(button().getAttribute('aria-disabled')).toBe('true');
    answer(pdf());
    await settle();

    expect(fetcher).toHaveBeenCalledTimes(2);
    expect(fetcher.mock.lastCall![0]).toMatch(/\/informe$/);
    expect(sent()).toEqual(shown);
    expect(save).toHaveBeenCalledExactlyOnceWith(expect.any(Blob), 'estimacion-solar-2026-12-10.pdf');
    expect(status()).toBe('PDF descargado.');
    expect(button().hasAttribute('aria-disabled')).toBe(false);
  });

  test('si falla, conserva el resultado y se puede repetir', async () => {
    const save = vi.fn();
    start({ save });
    await reachResult();
    fetcher.mockResolvedValueOnce(reply(502, {}));
    button().click();
    await settle();
    expect(status()).toContain('Tu resultado sigue aquí');
    expect($('[data-result]').childElementCount).toBeGreaterThan(0);

    fetcher.mockResolvedValueOnce(pdf());
    button().click();
    await settle();
    expect(save).toHaveBeenCalledOnce();
  });

  test('un dato no válido se señala en su campo sin perder el resultado', async () => {
    start({ save: vi.fn() });
    await reachResult();
    fetcher.mockResolvedValueOnce(reply(400, { title: 'x', errors: { panels: ['No caben.'] } }));
    button().click();
    await settle();
    expect(errorOf('panels').textContent).toBe('No caben.');
    expect($('[data-result]').childElementCount).toBeGreaterThan(0);
  });
});

describe('ubicación', () => {
  const at = (latitude: number, longitude: number): Geolocator =>
    ({ getCurrentPosition: done => done({ coords: { latitude, longitude } } as GeolocationPosition) });
  const province = () => {
    const { options, selectedIndex } = $<HTMLSelectElement>('[name="locationId"]');
    return options[selectedIndex]!.textContent;
  };

  test('sin geolocalización en el navegador, el botón no aparece', () => {
    start();
    expect($('[data-locate]').hidden).toBe(true);
  });

  test('desde Arrecife elige Las Palmas, pide confirmarlo y no envía coordenadas', async () => {
    const geolocator = at(28.96, -13.55);
    const spy = vi.spyOn(geolocator, 'getCurrentPosition');
    start({ geolocator });
    expect(spy).not.toHaveBeenCalled();

    $('[data-locate]').click();
    await settle();
    expect($('[data-location-status]').textContent).toBe('Hemos elegido Las Palmas. ¿Es correcto? Si no, cámbiala en la lista.');
    expect(province()).toBe('Las Palmas');
    expect(fetcher).not.toHaveBeenCalled();

    next(); next(); next(); next();
    await settle();
    expect(fetcher.mock.calls[0]![1].body).not.toMatch(/28\.9|13\.5|latitud/);
  });

  test('fuera de España pide elegir en la lista', async () => {
    start({ geolocator: at(48.86, 2.35) });
    $('[data-locate]').click();
    await settle();
    expect(province()).toBe('Elige tu provincia');
    expect($('[data-location-status]').textContent).toContain('fuera de España');
  });

  test('con el permiso denegado lo explica en una frase', async () => {
    start({ geolocator: { getCurrentPosition: (_, fail) => fail?.({ code: 1 } as GeolocationPositionError) } });
    $('[data-locate]').click();
    await settle();
    expect($('[data-location-status]').textContent).toContain('permiso');
    expect($<HTMLButtonElement>('[data-locate]').disabled).toBe(false);
  });
});
