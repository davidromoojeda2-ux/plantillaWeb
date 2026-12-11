// Subida de archivos de la biblioteca: se eligen o se arrastran, se suben de uno en uno por HTTP
// (con el token antifalsificación) y el componente de Blazor recibe el avance de cada archivo.
import { find, register, type DotNetRef, type Mounted } from './registry.ts';

export interface UploaderOptions {
  url: string;
  max: number;
  /** Lo mismo que el atributo accept: «image/*» o «.pdf,.docx». */
  accept: string;
  /** Campos que van con todos los archivos, como el artículo desde el que se sube. */
  extra?: Record<string, string>;
}

export interface UploadRequest {
  url: string;
  form: FormData;
  headers: Record<string, string>;
  onProgress(percent: number): void;
  signal: AbortSignal;
}

export interface UploadReply {
  status: number;
  body: string;
}

export type Transport = (request: UploadRequest) => Promise<UploadReply>;

interface Entry {
  file: File;
  preview: string | null;
  done: boolean;
  /** Lo que salió del último intento, para que .NET pueda ponerse al día si se perdió algún aviso. */
  mediaId?: string;
  error?: string;
}

/** Resultado de un archivo, tal como se manda a .NET al terminar la tanda. */
export interface UploadSummary {
  id: string;
  mediaId: string | null;
  error: string | null;
}

/** Cada cuánto se repite un aviso que no se puede perder mientras .NET no lo confirme (circuito cortado). */
const RETRY_MS = 3000;

const TOKEN_FIELD = 'input[name="__RequestVerificationToken"]';

export function matchesAccept(file: { name: string; type: string }, accept: string): boolean {
  const rules = accept.split(',').map(rule => rule.trim().toLowerCase()).filter(Boolean);
  if (rules.length === 0) return true;
  const name = file.name.toLowerCase();
  const type = file.type.toLowerCase();
  return rules.some(rule =>
    rule.endsWith('/*') ? type.startsWith(rule.slice(0, -1)) : rule.startsWith('.') ? name.endsWith(rule) : type === rule);
}

/** Qué dijo el servidor, con un mensaje que se entienda cuando no hay JSON. */
export function readReply(reply: UploadReply): { ok: true; mediaId: string } | { ok: false; message: string } {
  let json: { success?: boolean; message?: string; error?: string; image?: { id?: string }; document?: { id?: string } } = {};
  try {
    json = JSON.parse(reply.body) as typeof json;
  } catch {
    // Una página de error no es JSON: se explica por el código.
  }

  if (reply.status >= 200 && reply.status < 300 && json.success !== false) {
    return { ok: true, mediaId: json.image?.id ?? json.document?.id ?? '' };
  }

  const known = json.message ?? json.error;
  if (known) return { ok: false, message: known };
  if (reply.status === 401) return { ok: false, message: 'Tu sesión ha caducado. Inicia sesión en otra pestaña y vuelve a pulsar Subir: aquí no se pierde nada.' };
  if (reply.status === 403) return { ok: false, message: 'No tienes permiso para subir archivos.' };
  if (reply.status === 413) return { ok: false, message: 'El archivo pesa más de lo que admite el servidor.' };
  return { ok: false, message: 'No se pudo subir el archivo. Inténtalo de nuevo.' };
}

export const xhrTransport: Transport = request =>
  new Promise((resolve, reject) => {
    const xhr = new XMLHttpRequest();
    xhr.open('POST', request.url);
    for (const [name, value] of Object.entries(request.headers)) xhr.setRequestHeader(name, value);
    xhr.upload.onprogress = event => {
      if (event.lengthComputable) request.onProgress(Math.round((event.loaded / event.total) * 100));
    };
    xhr.onload = () => resolve({ status: xhr.status, body: xhr.responseText });
    xhr.onerror = () => reject(new Error('red'));
    xhr.onabort = () => reject(new DOMException('cancelada', 'AbortError'));
    request.signal.addEventListener('abort', () => xhr.abort());
    xhr.send(request.form);
  });

export class Uploader implements Mounted {
  private readonly entries = new Map<string, Entry>();
  private readonly abort = new AbortController();
  private running = false;
  private counter = 0;
  private turn = 0;

  constructor(
    private readonly root: HTMLElement,
    private readonly dotnet: DotNetRef,
    private readonly options: UploaderOptions,
    private readonly transport: Transport = xhrTransport
  ) {
    root.addEventListener('change', this.onChange);
    root.addEventListener('dragover', this.onDragOver);
    root.addEventListener('drop', this.onDrop);
  }

  private readonly onChange = (event: Event): void => {
    const input = event.target;
    if (!(input instanceof HTMLInputElement) || input.type !== 'file') return;
    const files = [...(input.files ?? [])];
    input.value = '';
    void this.add(files);
  };

  private readonly onDragOver = (event: DragEvent): void => {
    if (event.dataTransfer?.types.includes('Files')) event.preventDefault();
  };

  private readonly onDrop = (event: DragEvent): void => {
    if (!event.dataTransfer?.files.length) return;
    event.preventDefault();
    void this.add([...event.dataTransfer.files]);
  };

  async add(files: File[]): Promise<void> {
    const queued: { id: string; name: string; size: number; preview: string | null }[] = [];
    const rejected: string[] = [];

    for (const file of files) {
      if (!matchesAccept(file, this.options.accept)) {
        rejected.push(`«${file.name}» no es un tipo de archivo admitido.`);
      } else if ([...this.entries.values()].filter(entry => !entry.done).length >= this.options.max) {
        rejected.push(`Solo puedes subir ${this.options.max} archivos a la vez: «${file.name}» se ha quedado fuera.`);
      } else {
        const id = `f${++this.counter}`;
        const preview = file.type.startsWith('image/') && typeof URL.createObjectURL === 'function' ? URL.createObjectURL(file) : null;
        this.entries.set(id, { file, preview, done: false });
        queued.push({ id, name: file.name, size: file.size, preview });
      }
    }

    if (queued.length > 0) await this.deliver('OnQueued', () => queued.filter(file => this.entries.has(file.id)));
    if (rejected.length > 0) await this.dotnet.invokeMethodAsync('OnRejected', rejected.join(' '));
  }

  /**
   * Sube los archivos pedidos (los ids de `fields`), de uno en uno. Lo que falló se reintenta con la siguiente llamada;
   * lo añadido después de empezar espera a su propio «Subir», con sus campos.
   * La cola no espera a .NET: con el circuito cortado sus respuestas no llegan, así que los avisos se mandan sin esperar
   * y el resultado de todos se concilia al final.
   */
  async start(fields: Record<string, Record<string, string>>): Promise<void> {
    if (this.running) return;
    this.running = true;
    const turn = ++this.turn;
    try {
      for (const id of Object.keys(fields)) {
        const entry = this.entries.get(id);
        if (!entry || entry.done || this.abort.signal.aborted) continue;
        await this.upload(id, entry, fields[id] ?? {});
      }
    } finally {
      this.running = false;
    }
    void this.deliver('OnFinished', () => this.summary(), () => turn === this.turn);
  }

  /** Avisa a .NET sin esperar su respuesta: si el circuito está cortado, la promesa no se resuelve nunca. */
  private notify(method: string, ...args: unknown[]): void {
    try {
      this.dotnet.invokeMethodAsync(method, ...args).catch(() => {});
    } catch {
      // Sin circuito no hay a quién avisar; el resumen final lo pondrá al día.
    }
  }

  private summary(): UploadSummary[] {
    return [...this.entries]
      .filter(([, entry]) => entry.done || entry.error)
      .map(([id, entry]) => ({ id, mediaId: entry.done ? (entry.mediaId ?? '') : null, error: entry.done ? null : (entry.error ?? null) }));
  }

  /** Avisa a .NET y lo repite hasta que lo confirme, se desmonte la zona o deje de hacer falta. .NET tolera recibirlo repetido. */
  private async deliver(method: string, payload: () => unknown, needed: () => boolean = () => true): Promise<void> {
    while (!this.abort.signal.aborted && needed()) {
      let timer: ReturnType<typeof setTimeout> | undefined;
      const answered = await Promise.race([
        this.dotnet.invokeMethodAsync(method, payload()).then(() => true, () => true),
        new Promise<boolean>(resolve => { timer = setTimeout(() => resolve(false), RETRY_MS); })
      ]);
      clearTimeout(timer);
      if (answered) return;
    }
  }

  private async upload(id: string, entry: Entry, fields: Record<string, string>): Promise<void> {
    delete entry.error;
    const token = document.querySelector<HTMLInputElement>(TOKEN_FIELD)?.value;
    if (!token) {
      entry.error = 'La sesión ha caducado. Recarga la página y vuelve a intentarlo.';
      this.notify('OnFailed', id, entry.error);
      return;
    }

    const form = new FormData();
    for (const [name, value] of Object.entries({ ...this.options.extra, ...fields })) form.append(name, value);
    form.append('file', entry.file, entry.file.name);

    this.notify('OnProgress', id, 0);
    try {
      const reply = await this.transport({
        url: this.options.url,
        form,
        headers: { RequestVerificationToken: token, 'X-Requested-With': 'XMLHttpRequest' },
        onProgress: percent => this.notify('OnProgress', id, percent),
        signal: this.abort.signal
      });
      const outcome = readReply(reply);
      if (outcome.ok) {
        entry.done = true;
        entry.mediaId = outcome.mediaId;
        this.notify('OnUploaded', id, outcome.mediaId);
      } else {
        entry.error = outcome.message;
        this.notify('OnFailed', id, outcome.message);
      }
    } catch (error) {
      if (error instanceof DOMException && error.name === 'AbortError') return;
      entry.error = 'Se cortó la conexión. Comprueba tu red y vuelve a intentarlo.';
      this.notify('OnFailed', id, entry.error);
    }
  }

  remove(id: string): void {
    const entry = this.entries.get(id);
    if (entry?.preview) URL.revokeObjectURL(entry.preview);
    this.entries.delete(id);
  }

  clear(): void {
    for (const id of [...this.entries.keys()]) this.remove(id);
  }

  dispose(): void {
    this.abort.abort();
    this.clear();
    this.root.removeEventListener('change', this.onChange);
    this.root.removeEventListener('dragover', this.onDragOver);
    this.root.removeEventListener('drop', this.onDrop);
  }
}

export function mountUploader(id: string, root: HTMLElement, dotnet: DotNetRef, options: UploaderOptions): void {
  register(id, new Uploader(root, dotnet, options));
}

export function uploaderStart(id: string, fields: Record<string, Record<string, string>>): Promise<void> {
  return find<Uploader>(id)?.start(fields) ?? Promise.resolve();
}

export function uploaderRemove(id: string, fileId: string): void {
  find<Uploader>(id)?.remove(fileId);
}

export function uploaderClear(id: string): void {
  find<Uploader>(id)?.clear();
}
