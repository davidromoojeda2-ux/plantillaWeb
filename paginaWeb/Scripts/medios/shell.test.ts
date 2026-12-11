import { afterEach, describe, expect, test, vi } from 'vitest';
import { unmount } from './registry.ts';
import { copyText, openDialog, replaceUrl } from './shell.ts';

describe('openDialog', () => {
  afterEach(() => { unmount('d1'); document.body.innerHTML = ''; });

  function setup() {
    document.body.innerHTML = '<button id="opener">Abrir</button><dialog id="d"><button id="inside">Dentro</button></dialog>';
    const opener = document.getElementById('opener') as HTMLButtonElement;
    const dialog = document.getElementById('d') as HTMLDialogElement;
    opener.focus();
    const dotnet = { invokeMethodAsync: vi.fn(async () => undefined) };
    openDialog('d1', dialog, dotnet);
    return { opener, dialog, dotnet };
  }

  test('se abre como modal', () => {
    const { dialog } = setup();
    expect(dialog.open).toBe(true);
  });

  test('Escape no cierra por su cuenta: pide cerrar al componente', () => {
    const { dialog, dotnet } = setup();
    const event = new Event('cancel', { cancelable: true });

    dialog.dispatchEvent(event);

    expect(event.defaultPrevented).toBe(true);
    expect(dotnet.invokeMethodAsync).toHaveBeenCalledWith('RequestClose');
  });

  test('cancelar el explorador de archivos de dentro no cierra la ventana', () => {
    document.body.innerHTML = '<dialog id="d"><input id="file" type="file"></dialog>';
    const dialog = document.getElementById('d') as HTMLDialogElement;
    const dotnet = { invokeMethodAsync: vi.fn(async () => undefined) };
    openDialog('d1', dialog, dotnet);
    const event = new Event('cancel', { bubbles: true, cancelable: true });

    document.getElementById('file')!.dispatchEvent(event);

    expect(dotnet.invokeMethodAsync).not.toHaveBeenCalled();
    expect(event.defaultPrevented).toBe(false);
  });

  test('si el navegador la cierra por su cuenta, vuelve a abrirse: solo la cierra el componente', () => {
    // Chromium deja de atender a preventDefault() si se pulsa Escape varias veces seguidas sin otra interacción.
    const { dialog, dotnet } = setup();

    dialog.close();
    expect(dialog.open).toBe(true);

    unmount('d1');
    expect(dialog.open).toBe(false);
    expect(dotnet.invokeMethodAsync).not.toHaveBeenCalled();
  });

  test('al desmontar, el foco vuelve a quien la abrió', () => {
    const { opener, dialog } = setup();
    (document.getElementById('inside') as HTMLElement).focus();

    unmount('d1');

    expect(dialog.open).toBe(false);
    expect(document.activeElement).toBe(opener);
  });
});

describe('replaceUrl', () => {
  test('cambia la dirección sin añadir entradas al historial', () => {
    const before = history.length;

    replaceUrl('/admin/imagenes?page=2&tag=paneles');

    expect(location.pathname + location.search).toBe('/admin/imagenes?page=2&tag=paneles');
    expect(history.length).toBe(before);
  });

  test('no sale del sitio', () => {
    replaceUrl('/admin/imagenes');
    replaceUrl('https://otro.example/robo');

    expect(location.pathname).toBe('/admin/imagenes');
  });
});

describe('copyText', () => {
  test('copia al portapapeles', async () => {
    const writeText = vi.fn(async () => undefined);
    vi.stubGlobal('navigator', { clipboard: { writeText } });

    expect(await copyText('https://cdn/imagen.webp')).toBe(true);
    expect(writeText).toHaveBeenCalledWith('https://cdn/imagen.webp');
    vi.unstubAllGlobals();
  });

  test('dice que no si el navegador lo impide', async () => {
    vi.stubGlobal('navigator', { clipboard: { writeText: async () => { throw new Error('denegado'); } } });

    expect(await copyText('x')).toBe(false);
    vi.unstubAllGlobals();
  });
});
