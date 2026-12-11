import type { Editor, EditorBlock } from './editor.ts';

/** Reordenar bloques arrastrándolos por el asa. */
export class BlockDrag {
  private dragged: EditorBlock | null = null;

  constructor(private readonly editor: Editor) {}

  attach(block: EditorBlock, handle: HTMLElement): void {
    const card = block.el;
    handle.addEventListener('dragstart', (event) => {
      this.dragged = block;
      card.classList.add('is-dragging');
      if (!event.dataTransfer) return;
      event.dataTransfer.effectAllowed = 'move';
      event.dataTransfer.setData('text/plain', card.dataset.index ?? '');
    });
    handle.addEventListener('dragend', () => this.finish());

    card.addEventListener('dragover', (event) => {
      if (!this.dragged || this.dragged === block) return;
      event.preventDefault();
      if (event.dataTransfer) event.dataTransfer.dropEffect = 'move';
      const after = isLowerHalf(card, event);
      card.classList.toggle('is-drop-after', after);
      card.classList.toggle('is-drop-before', !after);
    });
    card.addEventListener('dragleave', (event) => {
      if (event.relatedTarget instanceof Node && card.contains(event.relatedTarget)) return;
      card.classList.remove('is-drop-before', 'is-drop-after');
    });
    card.addEventListener('drop', (event) => {
      const { dragged } = this;
      if (!dragged || dragged === block) return;
      event.preventDefault();
      this.finish();

      const from = this.editor.blocks.indexOf(dragged);
      const target = this.editor.blocks.indexOf(block) + (isLowerHalf(card, event) ? 1 : 0);
      if (from >= 0) this.editor.place(dragged, from < target ? target - 1 : target);
    });
  }

  private finish(): void {
    this.dragged = null;
    for (const { el } of this.editor.blocks) el.classList.remove('is-dragging', 'is-drop-before', 'is-drop-after');
  }
}

function isLowerHalf(card: HTMLElement, event: DragEvent): boolean {
  const { top, height } = card.getBoundingClientRect();
  return event.clientY > top + height / 2;
}
