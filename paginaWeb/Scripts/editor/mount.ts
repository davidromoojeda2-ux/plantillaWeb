import type { EditorConfig } from './config.ts';
import { element } from './dom.ts';
import { Editor, type EditorHooks } from './editor.ts';
import type { ValidationIssue } from './issues.ts';

export type { EditorHooks } from './editor.ts';

/** Lo que el formulario puede hacer con un editor montado. */
export interface EditorHandle {
  /** Los bloques como JSON, tal como están ahora. */
  json(): string;
  /** Da por guardado ese JSON, que es el que se envió: lo escrito después sigue contando como cambio. */
  markSaved(json: string): void;
  isDirty(): boolean;
  /** Sustituye el cuerpo (se puede deshacer). Devuelve `false` si el JSON no es una lista de bloques. */
  replaceBlocks(json: string): boolean;
  markIssues(issues: ValidationIssue[]): void;
  clearIssueMarks(): void;
  /** Lleva a un bloque. Devuelve `false` si no existe. */
  focusBlock(index: number): boolean;
  /** Retira del documento todo lo que el editor haya puesto, también fuera de `host`. */
  dispose(): void;
}

/**
 * Monta un editor dentro de `host`, que debe estar vacío y no repintarse (Blazor no debe tocarlo).
 * Las ventanas de medios se piden a `window.openMediaLibraryModalForInline` y `window.openDocumentPicker`.
 */
export function mount(host: HTMLElement, json: string, config: EditorConfig, hooks: EditorHooks = {}): EditorHandle {
  const canvas = element('div', 'cbe-canvas');
  canvas.id = 'editorCanvas';
  canvas.setAttribute('data-cbe-canvas', '');
  host.replaceChildren(canvas);
  const editor = new Editor(host, canvas, config, json, hooks);

  return {
    json: () => editor.toJson(),
    markSaved: (saved) => editor.markSaved(saved),
    isDirty: () => editor.isDirty(),
    replaceBlocks(replacement) {
      const blocks = parseList(replacement);
      if (!blocks) return false;
      editor.replaceBlocks(blocks, 'Cuerpo reemplazado.');
      return true;
    },
    markIssues: (issues) => editor.markIssues(issues),
    clearIssueMarks: () => editor.clearIssueMarks(),
    focusBlock: (index) => editor.focusBlock(index),
    dispose() {
      editor.dispose();
      host.replaceChildren();
    }
  };
}

function parseList(json: string): unknown[] | null {
  try {
    const parsed: unknown = JSON.parse(json);
    return Array.isArray(parsed) ? parsed : null;
  } catch {
    return null;
  }
}
