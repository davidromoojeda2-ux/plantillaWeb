import { afterEach, expect, test, vi } from 'vitest';
import { findProvince, locate, type Province } from './location.ts';

const PROVINCES: Province[] = [
  { id: 'madrid', name: 'Madrid', latitude: 40.42, longitude: -3.7 },
  { id: 'girona', name: 'Girona', latitude: 41.98, longitude: 2.82 },
  { id: 'cadiz', name: 'Cádiz', latitude: 36.53, longitude: -6.29 },
  { id: 'ceuta', name: 'Ceuta', latitude: 35.89, longitude: -5.31 },
  { id: 'melilla', name: 'Melilla', latitude: 35.29, longitude: -2.94 },
  { id: 'las-palmas', name: 'Las Palmas', latitude: 28.12, longitude: -15.43 },
  { id: 'santa-cruz', name: 'Santa Cruz de Tenerife', latitude: 28.47, longitude: -16.25 }
];

afterEach(() => { vi.useRealTimers(); });

const answering = (latitude: number, longitude: number) => ({
  getCurrentPosition: (done: PositionCallback) => done({ coords: { latitude, longitude } } as GeolocationPosition)
});
const failing = (code: number) => ({
  getCurrentPosition: (_: PositionCallback, fail?: PositionErrorCallback | null) => fail?.({ code } as GeolocationPositionError)
});

test.each([
  ['Arrecife', 28.96, -13.55, 'las-palmas'],
  ['Ceuta', 35.888, -5.32, 'ceuta'],
  ['Melilla', 35.292, -2.938, 'melilla'],
  ['Alcalá de Henares', 40.48, -3.36, 'madrid']
])('%s', (_, latitude, longitude, expected) => {
  expect(findProvince({ latitude, longitude }, PROVINCES)?.id).toBe(expected);
});

test('París queda fuera', () => {
  expect(findProvince({ latitude: 48.86, longitude: 2.35 }, PROVINCES)).toBeNull();
});

test('devuelve la posición cuando se concede el permiso', async () => {
  expect(await locate(answering(40, -3))).toEqual({ latitude: 40, longitude: -3 });
});

test('distingue el permiso denegado de los demás fallos', async () => {
  expect(await locate(failing(1))).toBe('denied');
  expect(await locate(failing(2))).toBe('unavailable');
});

test('si nadie contesta al aviso del navegador, se rinde a los 10 segundos', async () => {
  vi.useFakeTimers();
  const pending = locate({ getCurrentPosition: () => {} });
  await vi.advanceTimersByTimeAsync(10_000);
  expect(await pending).toBe('unavailable');
});
