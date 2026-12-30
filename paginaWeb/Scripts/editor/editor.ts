import type { Block } from './blocks.generated.ts';
import type { BlockContext, BlockType, Raw } from './blocks/definition.ts';
import { isKnownBlock, labelOf, moduleOf } from './blocks/index.ts';
import { captureCaret } from './caret.ts';
import type { EditorConfig } from './config.ts';
import { element, escapeHtml, focusFirstField, iconButton, isTextField, truncate } from './dom.ts';
import { BlockDrag } from './drag.ts';
import { History } from './history.ts';
import { ICONS } from './icons.ts';
import { InlineToolbar } from './inline-toolbar.ts';
import { clearIssue, markIssues, type ValidationIssue } from './issues.ts';
import { ALT, keyHint } from './keys.ts';
import { loadDocuments, type PickedDocument } from './libraries.ts';
import { openBlockMenu, openInserter } from './menus.ts';
import { Notices } from './notices.ts';
import { Popover } from './popover.ts';
import { plainText } from './richtext.ts';
import { Toolbar } from './toolbar.ts';

/** Bloque montado en el lienzo. */
export interface EditorBlock {
  readonly type: BlockType;
  readonly el: HTMLElement;
  read(): Block;
  refresh?: (() => void) | undefined;
}

/** Avisos del editor a quien lo monta. */
export interface EditorHooks {
  /** El cuerpo ha cambiado (en cada edición). */
  onChange?: (() => void) | undefined;
  /** Pasa de «sin cambios» a «con cambios», o al revés. No se llama en cada tecla. */
  onDirtyChange?: ((dirty: boolean) => void) | undefined;
}

/**
 * Editor del cuerpo de artículos y páginas. Mantiene el orden de los bloques y vuelca su JSON
 * en el campo del formulario, si lo hay; el servidor lo valida y lo sanea. Cada tipo de bloque está en `blocks/`.
 * `dispose()` retira todo lo que el editor deja fuera de su raíz.
 */
export class Editor implements BlockContext {
  readonly documents = new Map<string, PickedDocument>();
  readonly format: InlineToolbar;
  readonly history: History;
  readonly popover = new Popover();
  blocks: EditorBlock[] = [];
  selected: EditorBlock | null = null;

  private readonly lifetime = new AbortController();
  private readonly notices = new Notices();
  private readonly toolbar: Toolbar;
  private readonly drag = new BlockDrag(this);
  /** Último JSON volcado y el que se dio por guardado. */
  private current = '';
  private baseline = '';
  private dirty = false;
  private ready = false;
  private disposed = false;

  /** `initial` es el JSON de los bloques. El formulario que lo monta avisa de los cambios y de salir con ellos. */
  constructor(
    private readonly root: HTMLElement,
    private readonly canvas: HTMLElement,
    readonly config: EditorConfig,
    initial: string,
    private readonly hooks: EditorHooks = {}
  ) {
    this.format = new InlineToolbar(root, () => this.sync(), (message) => this.notify(message), this.signal);
    this.history = new History(() => this.snapshot(), (json) => this.restore(json), () => this.toolbar.update());
    this.toolbar = new Toolbar(this);
    canvas.before(this.toolbar.element, this.notices.status);
    root.append(this.format.element);
    // Recibe el foco al quitar un bloque, para que los atajos sigan funcionando.
    canvas.tabIndex = -1;

    this.load(this.parseSaved(initial));
    this.baseline = this.current;
    this.dirty = false;
    this.ready = true;
    this.toolbar.align();
    this.listen();
    if (this.config.articleBlocks) void this.loadDocuments();
  }

  get signal(): AbortSignal {
    return this.lifetime.signal;
  }

  // ── Lo que usan los formularios ───────────────────────────────────────

  /** El JSON de los bloques tal como están ahora. */
  toJson(): string {
    return JSON.stringify(this.blocks.map((block) => block.read()));
  }

  /** Hay cambios desde la última vez que se dio el cuerpo por guardado. */
  isDirty(): boolean {
    return this.toJson() !== this.baseline;
  }

  /** Da por guardado ese JSON. Si se siguió escribiendo después de leerlo, quedan cambios. */
  markSaved(json: string): void {
    this.baseline = json;
    this.current = this.toJson();
    this.setDirty(this.current !== json);
  }

  dispose(): void {
    if (this.disposed) return;
    this.disposed = true;
    this.lifetime.abort();
    this.popover.close();
    this.format.dispose();
    this.notices.dispose();
  }

  /** Lleva a un bloque, por ejemplo desde una observación. Devuelve `false` si no existe. */
  focusBlock(index: number): boolean {
    const block = this.blocks[index];
    if (!block) return false;

    this.select(block);
    // En un bloque más alto que la pantalla, centrarlo dejaría fuera la observación: se lleva a ella.
    const note = block.el.querySelector('.cbe-block-issue');
    const tall = block.el.offsetHeight > window.innerHeight;
    (tall && note ? note : block.el).scrollIntoView({ behavior: 'smooth', block: 'center' });
    focusFirstField(block.el, { preventScroll: true });
    block.el.style.transition = 'box-shadow 0.2s ease';
    block.el.style.boxShadow = '0 0 0 3px rgba(245, 158, 11, 0.55)';
    setTimeout(() => { block.el.style.boxShadow = ''; }, 1800);
    return true;
  }

  markIssues(issues: ValidationIssue[]): void {
    this.clearIssueMarks();
    if (Array.isArray(issues)) markIssues(this.blocks.map((block) => block.el), issues);
  }

  clearIssueMarks(): void {
    for (const block of this.blocks) clearIssue(block.el);
  }

  /** Sustituye el cuerpo por el de la corrección con IA. Se puede deshacer. */
  replaceBlocks(blocks: unknown, message = 'Cuerpo reemplazado por la corrección.'): void {
    if (!Array.isArray(blocks)) return;
    this.checkpoint();
    this.clearSelection();
    this.load(blocks);
    this.offerUndo(message);
  }

  // ── Lo que usan los bloques ───────────────────────────────────────────

  sync(): void {
    if (this.disposed) return;
    const json = this.toJson();
    const changed = json !== this.current;
    this.current = json;
    this.setDirty(json !== this.baseline);
    if (changed && this.ready) this.hooks.onChange?.();
  }

  private setDirty(dirty: boolean): void {
    if (dirty === this.dirty) return;
    this.dirty = dirty;
    if (this.ready) this.hooks.onDirtyChange?.(dirty);
  }

  checkpoint(): void {
    this.history.checkpoint();
  }

  notify(message: string): void {
    this.notices.notify(message);
  }

  offerUndo(message: string): void {
    this.notices.offer(message, 'Deshacer', () => this.undo());
  }

  confirm(message: string, title: string, acceptLabel = title): Promise<boolean> {
    return this.notices.confirm(message, { title, acceptLabel });
  }

  replaceFrom(field: HTMLElement): void {
    const block = this.blocks.find((item) => item.el.contains(field));
    if (block) openInserter(this, field, (option) => this.replace(block, option.type, { level: option.level }));
  }

  // ── Cambios en los bloques ────────────────────────────────────────────

  get isFull(): boolean {
    return this.blocks.length >= this.config.maxBlocks;
  }

  openInserterAfter(block: EditorBlock | null, anchor: HTMLElement): void {
    const index = block ? this.blocks.indexOf(block) + 1 : this.blocks.length;
    openInserter(this, anchor, (option) => this.insert(index, option.type, { level: option.level }));
  }

  /** Deja una marca donde irá un caso real. El servidor no deja aprobar ni publicar mientras quede alguna. */
  insertExperienceGap(): void {
    const index = this.selected ? this.blocks.indexOf(this.selected) + 1 : this.blocks.length;
    const gap = this.insert(index, 'paragraph', { text: EXPERIENCE_GAP });
    gap?.el.scrollIntoView({ block: 'nearest', behavior: 'smooth' });
  }

  move(block: EditorBlock, delta: number): void {
    const to = this.blocks.indexOf(block) + delta;
    if (to < 0 || to >= this.blocks.length) return;
    this.place(block, to);
    block.el.scrollIntoView({ block: 'nearest', behavior: 'smooth' });
  }

  /** Coloca un bloque en otra posición. */
  place(block: EditorBlock, to: number): void {
    const from = this.blocks.indexOf(block);
    if (from === to) return;
    // Al recolocarlo pierde el foco y el cursor: se guardan para no interrumpir la escritura.
    const restoreCaret = captureCaret(block.el);
    this.checkpoint();
    this.blocks.splice(from, 1);
    this.blocks.splice(to, 0, block);
    this.render();
    this.select(block);
    restoreCaret?.();
  }

  duplicate(block: EditorBlock): void {
    const copy = this.insert(this.blocks.indexOf(block) + 1, block.type, { ...block.read() });
    if (!copy) return;
    copy.el.scrollIntoView({ block: 'nearest', behavior: 'smooth' });
    this.offerUndo('Bloque duplicado.');
  }

  async requestRemove(block: EditorBlock): Promise<void> {
    const data = block.read();
    const module = moduleOf(block.type);
    const label = labelOf(block.type, 'level' in data && data.level);
    if (module.hasContent(data)) {
      const summary = truncate(module.summary(data, this).replace(/\s+/g, ' ').trim(), 90);
      const accepted = await this.confirm(
        `Se eliminará el bloque «${label}»${summary ? `: “${summary}”` : ''}. Podrás deshacerlo justo después.`,
        'Eliminar bloque');
      if (!accepted || !this.blocks.includes(block)) return;
    }

    this.remove(block);
    this.offerUndo(`Bloque «${label}» eliminado.`);
  }

  /** Convierte un bloque, avisando antes si se pierde contenido. */
  async requestConvert(block: EditorBlock, type: BlockType, level?: number): Promise<void> {
    const data = block.read();
    const module = moduleOf(block.type);
    const lost = WITHOUT_TEXT.includes(type) ? 'se perderá todo su contenido' : module.lostOnConvert;
    const warns = !!lost && type !== block.type && module.hasContent(data);
    const label = labelOf(type, level);
    if (warns) {
      const accepted = await this.notices.confirm(
        `Al convertir «${labelOf(block.type, 'level' in data && data.level)}» en «${label}» ${lost}. `
        + 'Podrás deshacerlo justo después.',
        { title: 'Convertir bloque', acceptLabel: 'Convertir', type: 'warning' });
      if (!accepted || !this.blocks.includes(block)) return;
    }

    this.checkpoint();
    const converted = this.create(type, { ...convert(data, type), ...(level && { level }) });
    this.swap(block, converted);
    if (warns) this.offerUndo(`Bloque convertido en «${label}».`);
  }

  undo(): void {
    if (this.history.undo()) this.notices.offer('Cambio deshecho.', 'Rehacer', () => this.redo());
  }

  redo(): void {
    if (this.history.redo()) this.notices.offer('Cambio rehecho.', 'Deshacer', () => this.undo());
  }

  private insert(index: number, type: BlockType, data: Raw): EditorBlock | null {
    if (this.isFull) {
      this.notify(`El cuerpo no puede superar los ${this.config.maxBlocks} bloques.`);
      return null;
    }
    this.checkpoint();
    const block = this.create(type, data);
    this.blocks.splice(index, 0, block);
    this.render();
    focusFirstField(block.el);
    this.select(block);
    return block;
  }

  private replace(block: EditorBlock, type: BlockType, data: Raw): void {
    if (!this.blocks.includes(block)) return;
    this.checkpoint();
    const replacement = this.create(type, data);
    this.swap(block, replacement);
    this.select(replacement);
    focusFirstField(replacement.el);
  }

  private swap(block: EditorBlock, replacement: EditorBlock): void {
    const wasSelected = this.selected === block;
    this.blocks[this.blocks.indexOf(block)] = replacement;
    this.render();
    if (wasSelected) this.select(replacement);
  }

  private remove(block: EditorBlock): void {
    this.checkpoint();
    const index = this.blocks.indexOf(block);
    this.blocks.splice(index, 1);
    if (this.blocks.length === 0) this.blocks.push(this.create('paragraph', {}));
    this.render();
    this.select(this.blocks[Math.min(index, this.blocks.length - 1)]!);
    this.canvas.focus({ preventScroll: true });
  }

  // ── Lienzo ────────────────────────────────────────────────────────────

  private create(type: BlockType, data: Raw): EditorBlock {
    const module = moduleOf(type);
    const normalized = module.normalize(data, this.config);
    const view = module.build(normalized, this);
    const level = 'level' in normalized ? normalized.level : undefined;
    const label = labelOf(type, level);

    const el = element('article', 'cbe-block');
    el.dataset.type = type;
    if (level) el.dataset.level = String(level);
    const block: EditorBlock = { type, el, read: view.read, refresh: view.refresh };

    const add = iconButton('Insertar bloque después', ICONS.plus,
      () => this.openInserterAfter(block, add), 'cbe-side-btn cbe-side-add');
    const handle = element('span', 'cbe-drag-handle', '<span></span>'.repeat(6));
    handle.title = `Arrastrar para mover (o ${keyHint(ALT, 'Shift', '↑/↓')})`;
    handle.setAttribute('aria-hidden', 'true');
    handle.draggable = true;
    const options = iconButton(`Opciones del bloque (${label})`, ICONS.more,
      () => openBlockMenu(this, options, block), 'cbe-side-btn');
    const side = element('div', 'cbe-block-side');
    side.append(add, handle, options);
    const tag = element('span', 'cbe-block-type', escapeHtml(label));
    tag.setAttribute('aria-hidden', 'true');
    el.append(side, tag, view.body);

    el.addEventListener('pointerdown', () => this.select(block));
    el.addEventListener('focusin', () => this.select(block));
    this.drag.attach(block, handle);
    return block;
  }

  /** Pinta los bloques en su orden y vuelca el JSON. */
  private render(): void {
    this.canvas.replaceChildren(...this.blocks.map((block) => block.el));
    this.blocks.forEach((block, index) => { block.el.dataset.index = String(index); });
    this.toolbar.update();
    this.sync();
  }

  private select(block: EditorBlock): void {
    if (this.selected === block) return;
    this.clearSelection();
    this.selected = block;
    block.el.classList.add('is-selected');
  }

  private clearSelection(): void {
    this.selected?.el.classList.remove('is-selected');
    this.selected = null;
  }

  // ── Carga e historial ─────────────────────────────────────────────────

  private parseSaved(initial: string): unknown[] {
    const saved = initial.trim();
    if (!saved) return [];
    try {
      const parsed: unknown = JSON.parse(saved);
      if (Array.isArray(parsed)) return parsed;
      this.notify('El cuerpo guardado no es una lista de bloques.');
    } catch (error) {
      console.warn('No se pudo leer el JSON del cuerpo editorial', error);
      this.notify('El cuerpo guardado no es un JSON válido. Se ha iniciado un editor vacío.');
    }
    return [];
  }

  /** Monta los bloques conocidos; siempre queda al menos un párrafo. */
  private load(items: unknown[]): void {
    const known = items.filter(isKnownBlock).slice(0, this.config.maxBlocks);
    this.blocks = known.map((item) => this.create(item.type, item));
    if (this.blocks.length === 0) this.blocks.push(this.create('paragraph', {}));
    this.render();
  }

  private snapshot(): string {
    this.sync();
    return this.current;
  }

  private restore(json: string): void {
    const index = this.selected ? this.blocks.indexOf(this.selected) : -1;
    this.popover.close();
    this.format.hide();
    this.selected = null;
    this.load(JSON.parse(json) as unknown[]);
    if (index >= 0) this.select(this.blocks[Math.min(index, this.blocks.length - 1)]!);
    this.canvas.focus({ preventScroll: true });
  }

  private async loadDocuments(): Promise<void> {
    const items = await loadDocuments(this.config.articleId);
    if (this.disposed) return;
    for (const item of items) this.documents.set(item.id, item);
    for (const block of this.blocks) block.refresh?.();
  }

  // ── Eventos de la página ──────────────────────────────────────────────

  private listen(): void {
    const { signal } = this;
    window.addEventListener('resize', () => this.toolbar.align(), { signal });
    document.addEventListener('keydown', (event) => this.onShortcut(event), { signal });
    document.addEventListener('pointerdown', (event) => {
      const target = event.target as Node;
      if (this.root.contains(target) || this.popover.contains(target)) return;
      this.clearSelection();
      this.popover.close();
    }, { signal });
    this.canvas.addEventListener('pointerdown', (event) => {
      if (event.target === this.canvas) this.clearSelection();
    });
    this.canvas.addEventListener('input', (event) => {
      // La observación deja de valer al editar el bloque; el servidor decide al volver a validar.
      const card = (event.target as Element).closest<HTMLElement>('.cbe-block');
      if (card) clearIssue(card);
      this.history.forgetFuture();
    });
  }

  private onShortcut(event: KeyboardEvent): void {
    if (this.notices.confirming || event.defaultPrevented || event.isComposing || isDialogOpen()) return;
    const target = event.target as Node;
    const onPage = target === document.body || target === document.documentElement;
    if (!onPage && !this.root.contains(target)) return;

    const mod = event.ctrlKey || event.metaKey;
    const key = event.key.toLowerCase();
    if (mod && !event.altKey && (key === 'z' || key === 'y')) {
      if (isTextField(target)) return;
      const redo = key === 'y' || event.shiftKey;
      if (redo ? !this.history.canRedo : !this.history.canUndo) return;
      event.preventDefault();
      if (redo) this.redo();
      else this.undo();
      return;
    }

    const block = this.selected;
    if (!block || !event.altKey || !event.shiftKey || mod) return;
    if (event.key === 'ArrowUp' || event.key === 'ArrowDown') {
      event.preventDefault();
      this.move(block, event.key === 'ArrowUp' ? -1 : 1);
    } else if (event.code === 'KeyD') {
      event.preventDefault();
      this.duplicate(block);
    } else if (event.key === 'Delete' || event.key === 'Backspace') {
      event.preventDefault();
      void this.requestRemove(block);
    }
  }
}

/** La forma de la marca la reconoce `PendingMarkers` en el servidor. */
const EXPERIENCE_GAP =
  '[EXPERIENCIA PENDIENTE: caso real con la situación, el problema, la solución, el resultado y la lección]';

/** Bloques que no pueden guardar el texto de otro. */
const WITHOUT_TEXT: readonly BlockType[] = ['divider', 'ad', 'video'];

function convert(data: Block, type: BlockType): Raw {
  const raw: Raw = { ...data };
  const rich = String(raw.text || (Array.isArray(raw.items) && raw.items.join('<br>')) || raw.code || '');
  const source = { data: raw, rich, plain: plainText(rich) || String(raw.alt ?? '') };
  return moduleOf(type).convert?.(source) ?? { ...raw, text: rich };
}

/** Con un diálogo del panel abierto, los atajos no son para el editor. */
function isDialogOpen(): boolean {
  const dialog = document.getElementById('appDialog');
  return (!!dialog && !dialog.classList.contains('hidden')) || !!document.querySelector('dialog[open]');
}
