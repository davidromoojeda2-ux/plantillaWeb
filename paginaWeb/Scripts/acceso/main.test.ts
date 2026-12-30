import { beforeEach, describe, expect, test, vi } from 'vitest';

const KEY = 'borrador:articulo:7:ana';
const NOW = 1_800_000_000_000;

const shared = (fields: Record<string, string>) => JSON.stringify({ fields, body: '[]', version: 'v1', savedAt: NOW - 1000 });
const inTab = (savedAt: number) => JSON.stringify({ fields: { experienceSituation: 'Chalet de Marta' }, savedAt });

/** Abre la página de acceso. */
async function open(signedOut: boolean, at = NOW): Promise<void> {
  vi.setSystemTime(at);
  document.body.dataset.signedOut = String(signedOut);
  vi.resetModules();
  await import('./main.ts');
}

describe('página de acceso', () => {
  beforeEach(() => {
    vi.useFakeTimers();
    localStorage.clear();
    sessionStorage.clear();
  });

  test('después de salir borra el caso de la pestaña y conserva la copia del artículo', async () => {
    localStorage.setItem(KEY, shared({ title: 'Otro' }));
    sessionStorage.setItem(KEY, inTab(NOW - 1000));
    sessionStorage.setItem('ajeno', 'x');
    await open(true);
    expect(sessionStorage.getItem(KEY)).toBeNull();
    expect(sessionStorage.getItem('ajeno')).toBe('x');
    expect(JSON.parse(localStorage.getItem(KEY)!).fields).toEqual({ title: 'Otro' });
  });

  test('si la sesión caducó sin salir, el caso se conserva para recuperarlo', async () => {
    sessionStorage.setItem(KEY, inTab(NOW - 1000));
    await open(false);
    expect(sessionStorage.getItem(KEY)).toContain('Marta');
  });

  test('si se salió en otra pestaña, borra lo que se escribió antes de salir', async () => {
    await open(true);
    sessionStorage.setItem(KEY, inTab(NOW - 1000));
    sessionStorage.setItem('borrador:articulo:8:ana', inTab(NOW + 1000));
    await open(false, NOW + 2000);
    expect(sessionStorage.getItem(KEY)).toBeNull();
    expect(sessionStorage.getItem('borrador:articulo:8:ana')).toContain('Marta');
  });

  test('una marca de salida en el futuro (reloj adelantado) no borra lo que se escriba después', async () => {
    localStorage.setItem('panel:salida', String(NOW + 86_400_000));
    await open(false);
    sessionStorage.setItem(KEY, inTab(NOW + 1000));
    await open(false, NOW + 2000);
    expect(sessionStorage.getItem(KEY)).toContain('Marta');
  });

  test('quita el caso de las copias que guardaron las versiones anteriores', async () => {
    localStorage.setItem(KEY, shared({ title: 'Otro', experienceSituation: 'Chalet de Marta', experiencePermission: 'true' }));
    await open(false);
    expect(JSON.parse(localStorage.getItem(KEY)!).fields).toEqual({ title: 'Otro' });
  });
});
