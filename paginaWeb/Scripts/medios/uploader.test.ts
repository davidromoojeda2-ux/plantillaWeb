import { afterEach, beforeEach, describe, expect, test, vi } from 'vitest';
import { unmount } from './registry.ts';
import { matchesAccept, mountUploader, readReply, uploaderStart, type Transport, Uploader } from './uploader.ts';

const png = (name: string) => new File(['x'], name, { type: 'image/png' });
const ok = (id: string) => ({ status: 200, body: JSON.stringify({ success: true, image: { id } }) });

function setup(options: { max?: number; accept?: string } = {}, transport?: Transport) {
  document.body.innerHTML = '<input name="__RequestVerificationToken" value="token-1"><div id="zone"><input type="file" multiple></div>';
  const calls: { method: string; args: unknown[] }[] = [];
  const dotnet = { invokeMethodAsync: vi.fn(async (method: string, ...args: unknown[]) => { calls.push({ method, args }); }) };
  const zone = document.getElementById('zone')!;
  const uploader = new Uploader(zone, dotnet, { url: '/admin/imagenes/subir-ajax', max: options.max ?? 10, accept: options.accept ?? 'image/*' }, transport);
  return { uploader, dotnet, calls, zone, names: (method: string) => calls.filter(c => c.method === method) };
}

describe('Uploader', () => {
  beforeEach(() => { URL.createObjectURL = () => 'blob:prueba'; URL.revokeObjectURL = () => {}; });
  afterEach(() => { document.body.innerHTML = ''; });

  test('avisa de los archivos puestos en cola y deja fuera los que pasan del máximo', async () => {
    const { uploader, names } = setup({ max: 2 });

    await uploader.add([png('a.png'), png('b.png'), png('c.png')]);

    const queued = names('OnQueued')[0]!.args[0] as { name: string }[];
    expect(queued.map(f => f.name)).toEqual(['a.png', 'b.png']);
    expect(names('OnRejected')[0]!.args[0]).toContain('«c.png» se ha quedado fuera');
  });

  test('rechaza lo que no es del tipo admitido', async () => {
    const { uploader, names } = setup({ accept: '.pdf,.docx' });

    await uploader.add([new File(['x'], 'foto.png', { type: 'image/png' }), new File(['x'], 'Guía.PDF')]);

    expect((names('OnQueued')[0]!.args[0] as unknown[]).length).toBe(1);
    expect(names('OnRejected')[0]!.args[0]).toContain('«foto.png» no es un tipo de archivo admitido');
  });

  test('sube de uno en uno con el token, la cabecera de petición asíncrona y los campos de cada archivo', async () => {
    const seen: { fields: Record<string, string>; headers: Record<string, string>; file: string; running: number }[] = [];
    let running = 0;
    const transport: Transport = async request => {
      running++;
      await Promise.resolve();
      seen.push({
        fields: Object.fromEntries([...request.form.entries()].filter(([, v]) => typeof v === 'string') as [string, string][]),
        headers: request.headers,
        file: (request.form.get('file') as File).name,
        running
      });
      running--;
      return ok(`id-${seen.length}`);
    };
    const { uploader, names } = setup({}, transport);
    await uploader.add([png('a.png'), png('b.png')]);

    await uploader.start({ f1: { alt: 'Tejado con paneles' }, f2: { alt: 'Inversor' } });

    expect(seen.map(s => s.file)).toEqual(['a.png', 'b.png']);
    expect(seen.every(s => s.running === 1)).toBe(true);
    expect(seen[0]!.headers).toEqual({ RequestVerificationToken: 'token-1', 'X-Requested-With': 'XMLHttpRequest' });
    expect(seen[0]!.fields).toEqual({ alt: 'Tejado con paneles' });
    expect(names('OnUploaded').map(c => c.args)).toEqual([['f1', 'id-1'], ['f2', 'id-2']]);
    expect(names('OnFinished')).toHaveLength(1);
  });

  test('el error de un archivo no corta los demás y se puede reintentar', async () => {
    let attempt = 0;
    const transport: Transport = async request => {
      attempt++;
      const name = (request.form.get('file') as File).name;
      return name === 'repetida.png' && attempt < 3
        ? { status: 400, body: JSON.stringify({ success: false, message: 'Ya existe una imagen con ese nombre.' }) }
        : ok(`id-${attempt}`);
    };
    const { uploader, names } = setup({}, transport);
    await uploader.add([png('repetida.png'), png('otra.png')]);

    await uploader.start({ f1: {}, f2: {} });
    expect(names('OnFailed')[0]!.args).toEqual(['f1', 'Ya existe una imagen con ese nombre.']);
    expect(names('OnUploaded').map(c => c.args[0])).toEqual(['f2']);

    await uploader.start({ f1: { customName: 'nueva.png' }, f2: {} });
    expect(names('OnUploaded').map(c => c.args[0])).toEqual(['f2', 'f1']);
  });

  test('sin token no sube nada y lo dice', async () => {
    const transport = vi.fn<Transport>();
    const { uploader, names } = setup({}, transport);
    document.querySelector('input[name="__RequestVerificationToken"]')!.remove();
    await uploader.add([png('a.png')]);

    await uploader.start({ f1: {} });

    expect(transport).not.toHaveBeenCalled();
    expect(names('OnFailed')[0]!.args[1]).toContain('sesión ha caducado');
  });

  test('si se corta la conexión avisa de ese archivo', async () => {
    const { uploader, names } = setup({}, async () => { throw new Error('red'); });
    await uploader.add([png('a.png')]);

    await uploader.start({ f1: {} });

    expect(names('OnFailed')[0]!.args[1]).toContain('Se cortó la conexión');
  });

  test('quitar un archivo de la cola evita que se suba', async () => {
    const transport = vi.fn<Transport>(async () => ok('x'));
    const { uploader } = setup({}, transport);
    await uploader.add([png('a.png'), png('b.png')]);

    uploader.remove('f1');
    await uploader.start({ f1: {}, f2: {} });

    expect(transport).toHaveBeenCalledTimes(1);
  });

  test('elegir archivos en el campo los pone en cola y lo vacía para poder elegir los mismos otra vez', async () => {
    const { zone, names } = setup();
    const input = zone.querySelector('input')!;
    Object.defineProperty(input, 'files', { value: [png('elegida.png')], configurable: true });

    input.dispatchEvent(new Event('change', { bubbles: true }));
    await vi.waitFor(() => expect(names('OnQueued')).toHaveLength(1));

    expect((names('OnQueued')[0]!.args[0] as { name: string }[])[0]!.name).toBe('elegida.png');
  });

  test('al desmontar cancela lo que está subiendo y no avisa de que terminó', async () => {
    let aborted = false;
    const transport: Transport = request => new Promise((_resolve, reject) => {
      request.signal.addEventListener('abort', () => { aborted = true; reject(new DOMException('cancelada', 'AbortError')); });
    });
    const { uploader, names } = setup({}, transport);
    await uploader.add([png('a.png')]);

    const pending = uploader.start({ f1: {} });
    await vi.waitFor(() => expect(names('OnProgress')).toHaveLength(1));
    uploader.dispose();
    await pending;

    expect(aborted).toBe(true);
    expect(names('OnFinished')).toHaveLength(0);
    expect(names('OnFailed')).toHaveLength(0);
  });

  test('lo que se añade mientras se sube no sale hasta que se pida, y con sus propios campos', async () => {
    const sent: { file: string; fields: Record<string, string> }[] = [];
    let uploader!: Uploader;
    const transport: Transport = async request => {
      sent.push({
        file: (request.form.get('file') as File).name,
        fields: Object.fromEntries([...request.form.entries()].filter(([, v]) => typeof v === 'string') as [string, string][])
      });
      if (sent.length === 1) await uploader.add([png('b.png')]);
      return ok(`id-${sent.length}`);
    };
    const made = setup({}, transport);
    uploader = made.uploader;
    await uploader.add([png('a.png')]);

    await uploader.start({ f1: { alt: 'Tejado' } });
    expect(sent.map(s => s.file)).toEqual(['a.png']);

    await uploader.start({ f1: { alt: 'Tejado' }, f2: { alt: 'Inversor' } });
    expect(sent.map(s => s.file)).toEqual(['a.png', 'b.png']);
    expect(sent[1]!.fields).toEqual({ alt: 'Inversor' });
  });

  describe('con el circuito cortado', () => {
    afterEach(() => { vi.useRealTimers(); });

    test('la cola termina aunque .NET no conteste y el resumen se repite hasta que lo confirme', async () => {
      vi.useFakeTimers();
      let finishCalls = 0;
      const sent: unknown[] = [];
      const dotnet = {
        invokeMethodAsync: vi.fn((method: string, ...args: unknown[]): Promise<unknown> => {
          if (method !== 'OnFinished') return new Promise(() => {}); // sin circuito, la respuesta no llega
          sent.push(args[0]);
          return ++finishCalls < 3 ? new Promise(() => {}) : Promise.resolve();
        })
      };
      document.body.innerHTML = '<input name="__RequestVerificationToken" value="t"><div id="zone"></div>';
      const uploader = new Uploader(document.getElementById('zone')!, dotnet, { url: '/x', max: 10, accept: 'image/*' }, async request => {
        return (request.form.get('file') as File).name === 'mala.png'
          ? { status: 400, body: '{"success":false,"message":"Ya existe."}' }
          : ok('m1');
      });
      (uploader as unknown as { entries: Map<string, unknown> }).entries.set('f1', { file: png('a.png'), preview: null, done: false });
      (uploader as unknown as { entries: Map<string, unknown> }).entries.set('f2', { file: png('mala.png'), preview: null, done: false });

      await uploader.start({ f1: {}, f2: {} }); // no se queda esperando a .NET

      expect(finishCalls).toBe(1);
      expect(sent[0]).toEqual([{ id: 'f1', mediaId: 'm1', error: null }, { id: 'f2', mediaId: null, error: 'Ya existe.' }]);
      await vi.advanceTimersByTimeAsync(3000);
      expect(finishCalls).toBe(2);
      await vi.advanceTimersByTimeAsync(3000);
      expect(finishCalls).toBe(3);
      await vi.advanceTimersByTimeAsync(30000);
      expect(finishCalls).toBe(3);
      uploader.dispose();
    });

    test('los archivos elegidos sin circuito aparecen al volver, salvo los que ya se quitaron', async () => {
      vi.useFakeTimers();
      const queued: string[][] = [];
      const dotnet = {
        invokeMethodAsync: vi.fn((_method: string, ...args: unknown[]): Promise<unknown> => {
          queued.push((args[0] as { name: string }[]).map(file => file.name));
          return queued.length < 2 ? new Promise(() => {}) : Promise.resolve();
        })
      };
      document.body.innerHTML = '<div id="zone"></div>';
      const uploader = new Uploader(document.getElementById('zone')!, dotnet, { url: '/x', max: 10, accept: 'image/*' }, async () => ok('m1'));

      void uploader.add([png('a.png'), png('b.png')]);
      uploader.remove('f1');
      await vi.advanceTimersByTimeAsync(20000);

      expect(queued).toEqual([['a.png', 'b.png'], ['b.png']]);
      uploader.dispose();
    });

    test('al empezar otra tanda no repite el aviso de la anterior', async () => {
      vi.useFakeTimers();
      const dotnet = { invokeMethodAsync: vi.fn((_method: string, ..._args: unknown[]): Promise<unknown> => new Promise(() => {})) };
      const finished = () => dotnet.invokeMethodAsync.mock.calls.filter(([method]) => method === 'OnFinished').length;
      document.body.innerHTML = '<input name="__RequestVerificationToken" value="t"><div id="zone"></div>';
      let sent = 0;
      const transport: Transport = () => (++sent === 1 ? Promise.resolve(ok('m1')) : new Promise(() => {})); // la segunda sigue subiendo
      const uploader = new Uploader(document.getElementById('zone')!, dotnet, { url: '/x', max: 10, accept: 'image/*' }, transport);
      void uploader.add([png('a.png'), png('b.png')]);

      await uploader.start({ f1: {} });
      expect(finished()).toBe(1);
      void uploader.start({ f2: {} });
      await vi.advanceTimersByTimeAsync(20000);

      expect(finished()).toBe(1);
      uploader.dispose();
    });

    test('al desmontar deja de repetir el aviso', async () => {
      vi.useFakeTimers();
      const dotnet = { invokeMethodAsync: vi.fn((): Promise<unknown> => new Promise(() => {})) };
      document.body.innerHTML = '<input name="__RequestVerificationToken" value="t"><div id="zone"></div>';
      const uploader = new Uploader(document.getElementById('zone')!, dotnet, { url: '/x', max: 10, accept: 'image/*' }, async () => ok('m1'));
      (uploader as unknown as { entries: Map<string, unknown> }).entries.set('f1', { file: png('a.png'), preview: null, done: false });

      await uploader.start({ f1: {} });
      const before = dotnet.invokeMethodAsync.mock.calls.length;
      uploader.dispose();
      await vi.advanceTimersByTimeAsync(20000);

      expect(dotnet.invokeMethodAsync.mock.calls.length).toBe(before);
    });
  });

  test('montado con su id, empieza y se desmonta por ese id', async () => {
    document.body.innerHTML = '<div id="zone"></div>';
    const calls: string[] = [];
    mountUploader('u1', document.getElementById('zone')!, { invokeMethodAsync: async (m: string) => { calls.push(m); } }, { url: '/x', max: 10, accept: 'image/*' });

    await uploaderStart('u1', {});
    unmount('u1');
    await uploaderStart('u1', {});

    expect(calls).toEqual(['OnFinished']);
  });
});

describe('readReply', () => {
  test.each([
    [200, '{"success":true,"document":{"id":"d1"}}', { ok: true, mediaId: 'd1' }],
    [400, '{"success":false,"message":"Tipo no admitido."}', { ok: false, message: 'Tipo no admitido.' }],
    [400, '{"error":"Ya existe."}', { ok: false, message: 'Ya existe.' }],
    [401, '', { ok: false, message: 'Tu sesión ha caducado. Inicia sesión en otra pestaña y vuelve a pulsar Subir: aquí no se pierde nada.' }],
    [403, '<html>', { ok: false, message: 'No tienes permiso para subir archivos.' }],
    [413, '', { ok: false, message: 'El archivo pesa más de lo que admite el servidor.' }],
    [502, '<html>', { ok: false, message: 'No se pudo subir el archivo. Inténtalo de nuevo.' }]
  ])('respuesta %i', (status, body, expected) => {
    expect(readReply({ status, body })).toEqual(expected);
  });
});

describe('matchesAccept', () => {
  test.each([
    ['foto.png', 'image/png', 'image/*', true],
    ['informe.PDF', '', '.pdf,.docx', true],
    ['foto.png', 'image/png', '.pdf', false],
    ['cualquiera.xyz', '', '', true]
  ])('%s con «%s»', (name, type, accept, expected) => {
    expect(matchesAccept({ name, type }, accept)).toBe(expected);
  });
});
