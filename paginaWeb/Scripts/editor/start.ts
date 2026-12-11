import { readConfig } from './config.ts';
import { Editor } from './editor.ts';

/** Monta los editores de la página (vista _ContentBlocksEditor). */
export function start(): void {
  for (const root of document.querySelectorAll<HTMLElement>('[data-content-blocks-editor]')) {
    const canvas = root.querySelector<HTMLElement>('[data-cbe-canvas]');
    const input = document.getElementById(root.dataset.inputId ?? 'BlocksJsonInput');
    if (canvas && input instanceof HTMLTextAreaElement) {
      window.contentBlocksEditor = new Editor(root, canvas, readConfig(root), input.value, input);
    }
  }
}
