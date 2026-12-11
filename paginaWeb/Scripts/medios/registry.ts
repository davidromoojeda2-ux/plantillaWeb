// Lo que montan los componentes de Blazor. Cada pieza se identifica con el id que le da su componente,
// porque al desmontarse el elemento ya no existe y solo queda el id.

export interface DotNetRef {
  invokeMethodAsync(method: string, ...args: unknown[]): Promise<unknown>;
}

export interface Mounted {
  dispose(): void;
}

const mounted = new Map<string, Mounted>();

export function register(id: string, item: Mounted): void {
  mounted.get(id)?.dispose();
  mounted.set(id, item);
}

export function find<T extends Mounted>(id: string): T | undefined {
  return mounted.get(id) as T | undefined;
}

export function unmount(id: string): void {
  mounted.get(id)?.dispose();
  mounted.delete(id);
}
