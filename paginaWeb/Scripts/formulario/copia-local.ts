/** Campos del formulario por nombre (`data-draft-field`), siempre como texto. */
export type Fields = Record<string, string>;

/** Lo que se guarda: los campos, el cuerpo en JSON y la versión del contenido sobre la que se escribió. */
export interface Content {
  fields: Fields;
  body: string;
  version: string | null;
}

export interface Draft extends Content {
  /** Milisegundos desde 1970. */
  savedAt: number;
}

const PREFIX = 'borrador:';
export const MAX_AGE_MS = 7 * 24 * 60 * 60 * 1000;
export const DELAY_MS = 1000;

/** `localStorage` puede faltar o lanzar (modo privado, política del navegador). */
function storage(): Storage | null {
  try {
    return window.localStorage;
  } catch {
    return null;
  }
}

function parse(raw: string | null, now: number): Draft | null {
  if (!raw) return null;
  try {
    const draft = JSON.parse(raw) as Partial<Draft> | null;
    if (!draft || typeof draft.body !== 'string' || typeof draft.savedAt !== 'number') return null;
    const valid = !!draft.fields && typeof draft.fields === 'object'
      && (draft.version === null || typeof draft.version === 'string');
    return valid && now - draft.savedAt < MAX_AGE_MS ? draft as Draft : null;
  } catch {
    return null;
  }
}

/** Borra las copias caducadas o ilegibles de cualquier contenido. */
export function sweepExpired(now: () => number = Date.now): void {
  const store = storage();
  if (!store) return;
  try {
    const keys = Array.from({ length: store.length }, (_, index) => store.key(index))
      .filter((key): key is string => !!key?.startsWith(PREFIX));
    for (const key of keys) {
      if (!parse(store.getItem(key), now())) store.removeItem(key);
    }
  } catch {
    // Sin acceso al almacenamiento no hay nada que limpiar.
  }
}

/**
 * Copia local de lo escrito en un formulario, una por contenido y persona (`key`).
 * No sale del navegador. Nunca lanza: si no se puede guardar, simplemente no hay copia.
 */
export class LocalCopy {
  private timer = 0;
  private capture: (() => Content | null) | null = null;

  constructor(private readonly key: string, private readonly now: () => number = Date.now) {}

  /** La copia, si existe y no ha caducado. */
  read(): Draft | null {
    const store = storage();
    if (!store) return null;
    try {
      const draft = parse(store.getItem(PREFIX + this.key), this.now());
      if (!draft) store.removeItem(PREFIX + this.key);
      return draft;
    } catch {
      return null;
    }
  }

  clear(): void {
    this.cancel();
    try {
      storage()?.removeItem(PREFIX + this.key);
    } catch {
      // Nada que borrar.
    }
  }

  /** Guarda un segundo después de la última llamada. Si `capture` devuelve `null`, ya no hay cambios y se borra la copia. */
  schedule(capture: () => Content | null): void {
    this.capture = capture;
    clearTimeout(this.timer);
    this.timer = window.setTimeout(() => this.flush(), DELAY_MS);
  }

  /** Guarda ya lo que esté pendiente. */
  flush(): void {
    const { capture } = this;
    if (!capture) return;
    this.cancel();
    const content = capture();
    if (!content) {
      this.clear();
      return;
    }
    try {
      storage()?.setItem(PREFIX + this.key, JSON.stringify({ ...content, savedAt: this.now() } satisfies Draft));
    } catch {
      // Almacenamiento lleno o bloqueado: se sigue sin copia.
    }
  }

  cancel(): void {
    clearTimeout(this.timer);
    this.capture = null;
  }
}
