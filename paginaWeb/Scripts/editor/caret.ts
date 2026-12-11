/**
 * Guarda el foco y el cursor si están dentro de `container`. Devuelve cómo recuperarlos
 * después de mover el nodo, o `null` si el foco está en otro sitio.
 */
export function captureCaret(container: HTMLElement): (() => void) | null {
  const active = document.activeElement;
  if (!(active instanceof HTMLElement) || !container.contains(active)) return null;

  if (active instanceof HTMLTextAreaElement || active instanceof HTMLInputElement) {
    const { selectionStart, selectionEnd } = active;
    return () => {
      active.focus({ preventScroll: true });
      if (selectionStart !== null) active.setSelectionRange(selectionStart, selectionEnd);
    };
  }

  const selection = document.getSelection();
  const range = selection?.rangeCount && active.contains(selection.anchorNode) ? selection.getRangeAt(0) : null;
  // El Range se altera al mover el nodo: se guardan los puntos.
  const saved = range && ([range.startContainer, range.startOffset, range.endContainer, range.endOffset] as const);
  return () => {
    active.focus({ preventScroll: true });
    if (saved) selection?.setBaseAndExtent(...saved);
  };
}
