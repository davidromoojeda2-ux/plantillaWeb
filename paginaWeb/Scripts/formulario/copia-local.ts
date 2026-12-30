/** Campos del formulario por nombre (`data-draft-field`), siempre como texto. */
export type Fields = Record<string, string>;

/** Lo que se guarda: los campos, el cuerpo en JSON y la versión del contenido sobre la que se escribió. */
export interface Content {
  fields: Fields;
  body: string;
  version: string | null;
  /** Campos con datos que pueden ser de otra persona: solo duran lo que la pestaña (`sessionStorage`). */
  privateFields?: Fields;
}

export interface Draft extends Omit<Content, 'privateFields'> {
  /** Milisegundos desde 1970. */
  savedAt: number;
}

const PREFIX = 'borrador:';
/** Cuándo se salió del panel por última vez, para todas las pestañas. */
const SIGNED_OUT = 'panel:salida';
export const MAX_AGE_MS = 7 * 24 * 60 * 60 * 1000;
export const DELAY_MS = 1000;

/** El almacenamiento puede faltar o lanzar (modo privado, política del navegador). */
function storage(kind: 'localStorage' | 'sessionStorage' = 'localStorage'): Storage | null {
  try {
    return window[kind];
  } catch {
    return null;
  }
}

const draftKeys = (store: Storage): string[] =>
  Array.from({ length: store.length }, (_, index) => store.key(index)).filter((key): key is string => !!key?.startsWith(PREFIX));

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

/** Los campos privados de la copia, si siguen en esta pestaña y son del mismo guardado. */
function readPrivate(key: string, savedAt: number): Fields {
  try {
    const kept = JSON.parse(storage('sessionStorage')?.getItem(key) ?? 'null') as { fields?: Fields; savedAt?: number } | null;
    return kept?.savedAt === savedAt && kept.fields && typeof kept.fields === 'object' ? kept.fields : {};
  } catch {
    return {};
  }
}

/** Anota que se ha salido del panel y borra lo privado de esta pestaña. Lo de las demás lo borra `sweepExpired` al pasar por ellas. */
export function signOut(now: () => number = Date.now): void {
  try {
    storage()?.setItem(SIGNED_OUT, String(now()));
  } catch {
    // Sin la marca, al menos se limpia esta pestaña.
  }
  forgetPrivate(Infinity);
}

/** Cuándo se salió por última vez, o 0. */
function signedOutAt(): number {
  try {
    return Number(storage()?.getItem(SIGNED_OUT) ?? 0) || 0;
  } catch {
    return 0;
  }
}

/** Borra de esta pestaña lo privado que se guardó hasta ese momento. */
function forgetPrivate(until: number): void {
  const store = storage('sessionStorage');
  if (!store) return;
  try {
    for (const key of draftKeys(store)) {
      if (savedAtOf(store.getItem(key)) <= until) store.removeItem(key);
    }
  } catch {
    // Sin acceso al almacenamiento no hay nada que limpiar.
  }
}

function savedAtOf(raw: string | null): number {
  try {
    const savedAt = (JSON.parse(raw ?? 'null') as { savedAt?: unknown } | null)?.savedAt;
    return typeof savedAt === 'number' ? savedAt : 0;
  } catch {
    return 0;
  }
}

/**
 * Borra las copias caducadas o ilegibles de cualquier contenido, quita de las demás los campos privados que guardaban
 * las versiones anteriores del panel y olvida lo privado de antes de la última salida.
 */
export function sweepExpired(now: () => number = Date.now, isPrivate: (name: string) => boolean = () => false): void {
  const store = storage();
  if (!store) return;
  try {
    const left = signedOutAt();
    forgetPrivate(left);
    // Se salió con el reloj adelantado: sin corregirla, la marca borraría lo que se escriba hasta esa hora.
    if (left > now()) store.setItem(SIGNED_OUT, String(now()));
    for (const key of draftKeys(store)) {
      const draft = parse(store.getItem(key), now());
      if (!draft) {
        store.removeItem(key);
        storage('sessionStorage')?.removeItem(key);
        continue;
      }
      const names = Object.keys(draft.fields).filter(isPrivate);
      if (names.length === 0) continue;
      for (const name of names) delete draft.fields[name];
      // Se borra antes: si no se pudiera volver a guardar, es mejor perder la copia que dejar los datos.
      store.removeItem(key);
      store.setItem(key, JSON.stringify(draft));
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

  private readonly openedAt: number;

  constructor(private readonly key: string, private readonly now: () => number = Date.now) {
    this.openedAt = now();
  }

  /** La copia, si existe y no ha caducado. */
  read(): Draft | null {
    const store = storage();
    if (!store) return null;
    try {
      const draft = parse(store.getItem(PREFIX + this.key), this.now());
      if (!draft) {
        this.remove();
        return null;
      }
      return { ...draft, fields: { ...draft.fields, ...readPrivate(PREFIX + this.key, draft.savedAt) } };
    } catch {
      return null;
    }
  }

  clear(): void {
    this.cancel();
    this.remove();
  }

  private remove(): void {
    for (const kind of ['localStorage', 'sessionStorage'] as const) {
      try {
        storage(kind)?.removeItem(PREFIX + this.key);
      } catch {
        // Nada que borrar.
      }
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
    const { privateFields, ...shared } = content;
    const savedAt = this.now();
    try {
      storage()?.setItem(PREFIX + this.key, JSON.stringify({ ...shared, savedAt } satisfies Draft));
      // Si se salió del panel en otra pestaña con este formulario abierto, lo privado ya no se guarda.
      if (signedOutAt() > this.openedAt) storage('sessionStorage')?.removeItem(PREFIX + this.key);
      else if (privateFields && Object.keys(privateFields).length > 0)
        storage('sessionStorage')?.setItem(PREFIX + this.key, JSON.stringify({ fields: privateFields, savedAt }));
    } catch {
      // Almacenamiento lleno o bloqueado: se sigue sin copia.
    }
  }

  cancel(): void {
    clearTimeout(this.timer);
    this.capture = null;
  }
}
