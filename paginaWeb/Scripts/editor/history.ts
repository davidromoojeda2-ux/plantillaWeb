const LIMIT = 60;

/**
 * Deshacer y rehacer cambios de bloques. Guarda el JSON del cuerpo antes de cada cambio
 * (insertar, quitar, mover, convertir, IA). Dentro de un campo manda el deshacer del navegador.
 */
export class History {
  private past: string[] = [];
  private future: string[] = [];

  constructor(
    private readonly snapshot: () => string,
    private readonly restore: (json: string) => void,
    private readonly changed: () => void
  ) {}

  get canUndo(): boolean {
    return this.past.length > 0;
  }

  get canRedo(): boolean {
    return this.future.length > 0;
  }

  checkpoint(): void {
    const state = this.snapshot();
    if (this.past.at(-1) !== state) this.past.push(state);
    if (this.past.length > LIMIT) this.past.shift();
    this.future = [];
    this.changed();
  }

  /** Escribir después de deshacer invalida lo que se podía rehacer. */
  forgetFuture(): void {
    if (!this.canRedo) return;
    this.future = [];
    this.changed();
  }

  undo(): boolean {
    return this.step(this.past, this.future);
  }

  redo(): boolean {
    return this.step(this.future, this.past);
  }

  private step(from: string[], to: string[]): boolean {
    const state = from.pop();
    if (state === undefined) return false;
    to.push(this.snapshot());
    this.restore(state);
    this.changed();
    return true;
  }
}
