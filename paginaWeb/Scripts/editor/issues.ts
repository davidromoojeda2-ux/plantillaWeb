import { element } from './dom.ts';

/** Observación de la validación del artículo. */
export interface ValidationIssue {
  severity?: string;
  message?: string;
  blockIndexes?: number[];
}

/** Marca en rojo (errores) o ámbar (avisos) los bloques señalados y escribe dentro la observación. */
export function markIssues(cards: HTMLElement[], issues: ValidationIssue[]): void {
  cards.forEach((card, index) => {
    const found = issues.filter((issue) => issue.blockIndexes?.includes(index) && issue.message?.trim());
    if (found.length === 0) return;

    const severity = found.some((issue) => issue.severity === 'error') ? 'error' : 'warning';
    card.classList.add(`has-issue-${severity}`);

    const list = element('ul', 'cbe-block-issue-list');
    for (const message of new Set(found.map((issue) => issue.message!.trim()))) {
      const item = element('li');
      item.textContent = message;
      list.append(item);
    }
    const note = element('div', `cbe-block-issue cbe-block-issue-${severity}`);
    note.setAttribute('role', 'note');
    note.append(element('p', 'cbe-block-issue-title',
      severity === 'error' ? 'Observación detectada (error)' : 'Observación detectada (aviso)'), list);
    card.append(note);
  });
}

export function clearIssue(card: HTMLElement): void {
  card.classList.remove('has-issue-error', 'has-issue-warning');
  card.querySelector('.cbe-block-issue')?.remove();
}
