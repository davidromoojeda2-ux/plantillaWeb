import { describe, expect, test, vi } from 'vitest';
import type { EstimateRequest } from './contract.ts';
import sample from './estimate.sample.json';
import { createReportDownloader } from './report.ts';

const REQUEST: EstimateRequest = sample.request;
const pdf = (disposition?: string) => new Response('%PDF-1.7', {
  status: 200, headers: { 'Content-Type': 'application/pdf', ...(disposition ? { 'Content-Disposition': disposition } : {}) }
});

describe('createReportDownloader', () => {
  test('envía las respuestas y devuelve el archivo con el nombre del servidor', async () => {
    const fetcher = vi.fn(async (_url: string, _init: RequestInit) =>
      pdf("attachment; filename=estimacion-solar-2026-12-10.pdf; filename*=UTF-8''estimacion-solar-2026-12-10.pdf"));
    const outcome = await createReportDownloader('/informe', fetcher)(REQUEST);

    expect(outcome).toMatchObject({ kind: 'ok', name: 'estimacion-solar-2026-12-10.pdf' });
    expect(outcome.kind === 'ok' && await outcome.file.text()).toBe('%PDF-1.7');
    const [url, init] = fetcher.mock.calls[0]!;
    expect(url).toBe('/informe');
    expect(JSON.parse(init.body as string)).toEqual(REQUEST);
  });

  test('sin nombre del servidor usa uno reconocible', async () => {
    expect(await createReportDownloader('/i', async () => pdf())(REQUEST)).toMatchObject({ name: 'estimacion-solar.pdf' });
  });

  test('un 400 señala su campo y un 429 enseña el mensaje del servidor', async () => {
    const reply = (status: number, body: unknown) => async () => new Response(JSON.stringify(body), { status });
    expect(await createReportDownloader('/i', reply(400, { title: 'x', errors: { panels: ['No caben.'] } }))(REQUEST))
      .toEqual({ kind: 'invalid', field: 'panels', message: 'No caben.' });
    expect(await createReportDownloader('/i', reply(429, { title: 'Espera un minuto.' }))(REQUEST))
      .toEqual({ kind: 'failed', message: 'Espera un minuto.' });
  });

  test.each([
    ['sin conexión', async () => { throw new TypeError('red'); }],
    ['error del servidor', async () => new Response('<html>', { status: 502 })],
    ['algo que no es un PDF', async () => new Response('<html>', { status: 200, headers: { 'Content-Type': 'text/html' } })]
  ])('%s: pide reintentar sin detalles técnicos', async (_, fetcher) => {
    expect(await createReportDownloader('/i', fetcher)(REQUEST))
      .toMatchObject({ kind: 'failed', message: expect.stringContaining('Tu resultado sigue aquí') });
  });

  test('a los 10 segundos deja de esperar', async () => {
    vi.useFakeTimers();
    const pending = createReportDownloader('/i', (_, init) =>
      new Promise((_resolve, reject) => init.signal!.addEventListener('abort', () => reject(new Error('cancelada')))))(REQUEST);
    await vi.advanceTimersByTimeAsync(10_000);
    expect(await pending).toMatchObject({ kind: 'failed' });
    vi.useRealTimers();
  });
});
