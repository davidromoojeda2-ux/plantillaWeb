import type { PickedDocument, PickedImage } from './libraries.ts';

declare global {
  interface Window {
    // Del panel: app-dialogs.js, y los selectores de medios que registra el formulario (formulario/main.ts).
    appConfirm?: (message: string, options?: DialogOptions) => Promise<boolean>;
    appPrompt?: (message: string, value: string, options?: DialogOptions) => Promise<string | null>;
    openMediaLibraryModalForInline?: (callback: (image: PickedImage) => void) => void;
    openDocumentPicker?: (callback: (document: PickedDocument) => void) => void;
  }

  interface DialogOptions {
    type?: string;
    title?: string;
    acceptLabel?: string;
    cancelLabel?: string;
    requireValue?: boolean;
  }
}
