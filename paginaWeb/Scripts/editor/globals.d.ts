import type { ValidationIssue } from './issues.ts';
import type { PickedDocument, PickedImage } from './libraries.ts';

declare global {
  interface Window {
    /** Lo usa el formulario de artículo (_ArticleFormScripts). */
    contentBlocksEditor?: {
      focusBlock(index: number): boolean;
      markIssues(issues: ValidationIssue[]): void;
      clearIssueMarks(): void;
      replaceBlocks(blocks: unknown): void;
    };

    // Del panel: app-dialogs.js, _ImageManagerModal y document-manager.js.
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
