import { afterEach, beforeEach, describe, expect, test, vi } from 'vitest';
import { createEstimator } from './api.ts';
import type { EstimateRequest } from './contract.ts';
import sample from './estimate.sample.json';

const REQUEST: EstimateRequest = sample.request;
const reply = (status: number, body: unknown) => new Response(JSON.stringify(body), { status });

/** Servidor que no contesta hasta que se cancela la petición. */
const silent = (_: string, init: RequestInit) =>
  new Promise<Response>((_resolve, reject) => init.signal!.addEventListener('abort', () => reject(new Error('cancelada'))));

describe('createEstimator', () => {
  beforeEach(() => { vi.useFakeTimers(); });
  afterEach(() => { vi.useRealTimers(); });

  test('envía las respuestas en JSON y devuelve la estimación', async () => {
    const fetcher = vi.fn(async (_url: string, _init: RequestInit) => reply(200, sample.response));
    const outcome = await createEstimator('/calcular', fetcher)(REQUEST);

    expect(outcome).toEqual({ kind: 'ok', estimate: sample.response });
    const [url, init] = fetcher.mock.calls[0]!;
    expect(url).toBe('/calcular');
    expect(JSON.parse(init.body as string)).toEqual(REQUEST);
  });

  test('un 400 señala su campo', async () => {
    const body = { title: 'Fuera de rango.', errors: { monthlyBill: ['De 15 a 1.000 €.'] } };
    expect(await createEstimator('/c', async () => reply(400, body))(REQUEST))
      .toEqual({ kind: 'invalid', field: 'monthlyBill', message: 'De 15 a 1.000 €.' });
  });

  test('un 429 enseña el mensaje del servidor', async () => {
    expect(await createEstimator('/c', async () => reply(429, { title: 'Espera un minuto.' }))(REQUEST))
      .toEqual({ kind: 'failed', message: 'Espera un minuto.' });
  });

  test.each([
    ['sin conexión', async () => { throw new TypeError('red'); }],
    ['error del servidor', async () => new Response('<html>', { status: 502 })],
    ['respuesta ilegible', async () => new Response('<html>', { status: 200 })]
  ])('%s: pide reintentar sin detalles técnicos', async (_, fetcher) => {
    const outcome = await createEstimator('/c', fetcher)(REQUEST);
    expect(outcome).toMatchObject({ kind: 'failed', message: expect.stringContaining('Tus respuestas siguen aquí') });
  });

  test('a los 10 segundos deja de esperar', async () => {
    const pending = createEstimator('/c', silent)(REQUEST);
    await vi.advanceTimersByTimeAsync(10_000);
    expect(await pending).toMatchObject({ kind: 'failed' });
  });

  test('una petición nueva descarta la anterior, aunque la anterior conteste después', async () => {
    let answerFirst = (_: Response) => {};
    const fetcher = vi.fn<(url: string, init: RequestInit) => Promise<Response>>()
      .mockImplementationOnce(() => new Promise(resolve => { answerFirst = resolve; }))
      .mockImplementationOnce(async () => reply(200, sample.response));
    const estimate = createEstimator('/c', fetcher);

    const first = estimate(REQUEST);
    const second = estimate(REQUEST);
    answerFirst(reply(200, { ...sample.response, intro: 'vieja' }));

    expect((await second).kind).toBe('ok');
    expect(await first).toEqual({ kind: 'replaced' });
    expect(fetcher.mock.calls[0]![1].signal!.aborted).toBe(true);
  });
});
