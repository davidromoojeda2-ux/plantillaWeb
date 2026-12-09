/**
 * Editor de bloques tipados para artículos y páginas informativas.
 *
 * El editor mantiene el contrato JSON que consume
 * `Application.DTOs.ContentBlocks` y escribe el valor en el textarea oculto
 * `BlocksJsonInput`. La sanitización definitiva y los límites se aplican en el
 * servidor; aquí solo se filtran los fragmentos inline para que la previsualización
 * no introduzca etiquetas activas.
 */
(function () {
    'use strict';

    const BLOCK_TYPES = [
        { type: 'paragraph', label: 'Párrafo', group: 'text', description: 'Texto corrido con formato' },
        { type: 'heading', label: 'Encabezado', group: 'text', description: 'Título de sección' },
        { type: 'document', label: 'Documento', group: 'media', description: 'Archivo descargable de la biblioteca' },
        { type: 'ordered-list', label: 'Lista numerada', group: 'lists', description: 'Pasos o elementos en orden' },
        { type: 'bullet-list', label: 'Lista con viñetas', group: 'lists', description: 'Elementos sin orden' },
        { type: 'quote', label: 'Cita', group: 'text', description: 'Declaración destacada con autor' },
        { type: 'callout', label: 'Callout', group: 'text', description: 'Aviso, consejo o nota destacada' },
        { type: 'image', label: 'Imagen', group: 'media', description: 'Foto con texto alternativo y pie' },
        { type: 'table', label: 'Tabla', group: 'structure', description: 'Datos en filas y columnas' },
        { type: 'code', label: 'Código', group: 'structure', description: 'Fragmento de código o texto fijo' },
        { type: 'divider', label: 'Separador', group: 'structure', description: 'Línea para separar secciones' }
    ];

    const BLOCK_GROUPS = [
        { id: 'text', label: 'Texto' },
        { id: 'lists', label: 'Listas' },
        { id: 'media', label: 'Multimedia' },
        { id: 'structure', label: 'Estructura' }
    ];

    const TYPE_LABEL = Object.fromEntries(BLOCK_TYPES.map(item => [item.type, item.label]));
    const TYPE_INFO = Object.fromEntries(BLOCK_TYPES.map(item => [item.type, item]));
    const IS_MAC = /Mac|iPhone|iPad/i.test(navigator.platform || navigator.userAgent || '');
    const MOD_KEY = IS_MAC ? '⌘' : 'Ctrl';
    const ALT_KEY = IS_MAC ? '⌥' : 'Alt';
    const HISTORY_LIMIT = 60;
    // Tipos cuyo contenido no sobrevive completo al convertirlos en otro tipo.
    const LOSSY_SOURCE_TYPES = new Set(['table', 'image', 'document']);

    const SHORTCUTS = [
        { keys: [MOD_KEY, 'Z'], label: 'Deshacer cambios de bloques (fuera de un campo de texto)' },
        { keys: [MOD_KEY, 'Y'], label: 'Rehacer cambios de bloques' },
        { keys: ['/'], label: 'En un párrafo vacío: insertar un bloque' },
        { keys: [ALT_KEY, 'Shift', '↑'], label: 'Mover el bloque arriba' },
        { keys: [ALT_KEY, 'Shift', '↓'], label: 'Mover el bloque abajo' },
        { keys: [ALT_KEY, 'Shift', 'D'], label: 'Duplicar el bloque' },
        { keys: [ALT_KEY, 'Shift', 'Supr'], label: 'Eliminar el bloque' },
        { keys: [MOD_KEY, 'B'], label: 'Negrita' },
        { keys: [MOD_KEY, 'I'], label: 'Cursiva' },
        { keys: [MOD_KEY, 'U'], label: 'Subrayado' },
        { keys: [MOD_KEY, 'Shift', 'H'], label: 'Resaltar texto' },
        { keys: [MOD_KEY, 'K'], label: 'Insertar o editar enlace' }
    ];

    function keyHint(...keys) {
        return keys.join('+');
    }

    function isTextField(node) {
        if (!node || node.nodeType !== Node.ELEMENT_NODE) return false;
        if (node.isContentEditable) return true;
        if (node.tagName === 'TEXTAREA') return true;
        if (node.tagName !== 'INPUT') return false;
        return !['hidden', 'file', 'button', 'submit', 'checkbox', 'radio'].includes(node.type);
    }
    const ALLOWED_INLINE_TAGS = new Set(['strong', 'b', 'em', 'i', 'u', 's', 'mark', 'a', 'code', 'br']);
    const DANGEROUS_TAGS = new Set(['script', 'style', 'iframe', 'object', 'embed', 'svg', 'math', 'template', 'noscript']);
    const LINK_SCHEMES = new Set(['http:', 'https:', 'mailto:']);
    const CALLOUT_VARIANTS = ['info', 'tip', 'warning', 'success'];

    const ICONS = {
        up: '<svg viewBox="0 0 24 24" fill="none" stroke="currentColor" aria-hidden="true"><path stroke-linecap="round" stroke-linejoin="round" stroke-width="2.5" d="M5 15l7-7 7 7"/></svg>',
        down: '<svg viewBox="0 0 24 24" fill="none" stroke="currentColor" aria-hidden="true"><path stroke-linecap="round" stroke-linejoin="round" stroke-width="2.5" d="M19 9l-7 7-7-7"/></svg>',
        trash: '<svg viewBox="0 0 24 24" fill="none" stroke="currentColor" aria-hidden="true"><path stroke-linecap="round" stroke-linejoin="round" stroke-width="2" d="M19 7l-.867 12.142A2 2 0 0116.138 21H7.862a2 2 0 01-1.995-1.858L5 7m5 4v6m4-6v6m1-10V4a1 1 0 00-1-1h-4a1 1 0 00-1 1v3M4 7h16"/></svg>',
        plus: '<svg viewBox="0 0 24 24" fill="none" stroke="currentColor" aria-hidden="true"><path stroke-linecap="round" stroke-linejoin="round" stroke-width="2.5" d="M12 4.5v15m7.5-7.5h-15"/></svg>',
        more: '<svg viewBox="0 0 24 24" fill="currentColor" aria-hidden="true"><circle cx="5" cy="12" r="1.7"/><circle cx="12" cy="12" r="1.7"/><circle cx="19" cy="12" r="1.7"/></svg>',
        bold: '<svg viewBox="0 0 24 24" fill="currentColor" aria-hidden="true"><path d="M15.6 10.79c.97-.67 1.65-1.77 1.65-2.79 0-2.26-1.75-4-4-4H7v14h7.04c2.09 0 3.71-1.7 3.71-3.79 0-1.52-.86-2.82-2.15-3.42zM10 6.5h3c.83 0 1.5.67 1.5 1.5s-.67 1.5-1.5 1.5h-3v-3zm3.5 9H10v-3h3.5c.83 0 1.5.67 1.5 1.5s-.67 1.5-1.5 1.5z"/></svg>',
        italic: '<svg viewBox="0 0 24 24" fill="currentColor" aria-hidden="true"><path d="M10 4v3h2.21l-3.42 8H6v3h8v-3h-2.21l3.42-8H18V4z"/></svg>',
        underline: '<svg viewBox="0 0 24 24" fill="none" stroke="currentColor" aria-hidden="true"><path stroke-linecap="round" stroke-linejoin="round" stroke-width="2" d="M7 4v6a5 5 0 0010 0V4M4 20h16"/></svg>',
        strike: '<svg viewBox="0 0 24 24" fill="none" stroke="currentColor" aria-hidden="true"><path stroke-linecap="round" stroke-linejoin="round" stroke-width="2" d="M4 12h16"/><path stroke-linecap="round" stroke-linejoin="round" stroke-width="2" d="M16.5 6.5C15.6 5.2 14 4.5 12 4.5c-2.5 0-4.5 1.2-4.5 3 0 1.5 1.2 2.5 3.2 3M7.5 17.5c.9 1.3 2.5 2 4.5 2 2.5 0 4.5-1.2 4.5-3 0-1.4-1-2.4-2.8-2.9"/></svg>',
        highlight: '<svg viewBox="0 0 24 24" fill="none" stroke="currentColor" aria-hidden="true"><path stroke-linecap="round" stroke-linejoin="round" stroke-width="2" d="M9.5 14.5L15 9l4 4-5.5 5.5H9.5z"/><path stroke-linecap="round" stroke-linejoin="round" stroke-width="2" d="M6 21h12"/></svg>',
        link: '<svg viewBox="0 0 24 24" fill="none" stroke="currentColor" aria-hidden="true"><path stroke-linecap="round" stroke-linejoin="round" stroke-width="2" d="M13.828 10.172a4 4 0 00-5.656 0l-4 4a4 4 0 105.656 5.656l1.102-1.101m-.758-4.899a4 4 0 005.656 0l4-4a4 4 0 00-5.656-5.656l-1.1 1.1"/></svg>',
        image: '<svg viewBox="0 0 24 24" fill="none" stroke="currentColor" aria-hidden="true"><path stroke-linecap="round" stroke-linejoin="round" stroke-width="2" d="M4 16l4.586-4.586a2 2 0 012.828 0L16 16m-2-2l1.586-1.586a2 2 0 012.828 0L20 14m-6-6h.01M6 20h12a2 2 0 002-2V6a2 2 0 00-2-2H6a2 2 0 00-2 2v12a2 2 0 002 2z"/></svg>',
        document: '<svg viewBox="0 0 24 24" fill="none" stroke="currentColor" aria-hidden="true"><path stroke-linecap="round" stroke-linejoin="round" stroke-width="2" d="M9 12h6m-6 4h6m2 5H7a2 2 0 01-2-2V5a2 2 0 012-2h5.586a1 1 0 01.707.293l5.414 5.414a1 1 0 01.293.707V19a2 2 0 01-2 2z"/></svg>',
        upload: '<svg viewBox="0 0 24 24" fill="none" stroke="currentColor" aria-hidden="true"><path stroke-linecap="round" stroke-linejoin="round" stroke-width="2" d="M4 16v1a3 3 0 003 3h10a3 3 0 003-3v-1m-4-8l-4-4m0 0L8 8m4-4v12"/></svg>',
        undo: '<svg viewBox="0 0 24 24" fill="none" stroke="currentColor" aria-hidden="true"><path stroke-linecap="round" stroke-linejoin="round" stroke-width="2" d="M9 14L4 9l5-5"/><path stroke-linecap="round" stroke-linejoin="round" stroke-width="2" d="M4 9h10.5a5.5 5.5 0 010 11H11"/></svg>',
        redo: '<svg viewBox="0 0 24 24" fill="none" stroke="currentColor" aria-hidden="true"><path stroke-linecap="round" stroke-linejoin="round" stroke-width="2" d="M15 14l5-5-5-5"/><path stroke-linecap="round" stroke-linejoin="round" stroke-width="2" d="M20 9H9.5a5.5 5.5 0 000 11H13"/></svg>',
        copy: '<svg viewBox="0 0 24 24" fill="none" stroke="currentColor" aria-hidden="true"><rect x="9" y="9" width="11" height="11" rx="2" stroke-width="2"/><path stroke-linecap="round" stroke-linejoin="round" stroke-width="2" d="M5 15V6a2 2 0 012-2h9"/></svg>',
        keyboard: '<svg viewBox="0 0 24 24" fill="none" stroke="currentColor" aria-hidden="true"><rect x="2.5" y="6" width="19" height="12" rx="2" stroke-width="2"/><path stroke-linecap="round" stroke-width="2" d="M6.5 10h.01M10 10h.01M13.5 10h.01M17 10h.01M8 14h8"/></svg>',
        search: '<svg viewBox="0 0 24 24" fill="none" stroke="currentColor" aria-hidden="true"><circle cx="11" cy="11" r="6.5" stroke-width="2"/><path stroke-linecap="round" stroke-width="2" d="M20 20l-4.2-4.2"/></svg>'
    };

    function element(tag, className, html) {
        const node = document.createElement(tag);
        if (className) node.className = className;
        if (html !== undefined && html !== null) node.innerHTML = html;
        return node;
    }

    function escapeHtml(value) {
        return String(value ?? '')
            .replace(/&/g, '&amp;')
            .replace(/</g, '&lt;')
            .replace(/>/g, '&gt;')
            .replace(/"/g, '&quot;')
            .replace(/'/g, '&#039;');
    }

    function toInt(value, fallback) {
        const parsed = Number.parseInt(value, 10);
        return Number.isFinite(parsed) && parsed > 0 ? parsed : fallback;
    }

    function plainTextFromHtml(html) {
        const container = document.createElement('div');
        // Los saltos de línea y cierres de bloque deben separar palabras; si no,
        // "contactoTitular" al convertir un párrafo multilínea en encabezado.
        container.innerHTML = String(html ?? '')
            .replace(/<\s*br\s*\/?>/gi, ' ')
            .replace(/<\s*\/\s*(p|div|li|h[1-6]|blockquote)\s*>/gi, ' ');
        return (container.textContent || '').replace(/\u00a0/g, ' ').replace(/\s+/g, ' ').trim();
    }

    function isSafeHref(value) {
        const href = String(value ?? '').trim();
        if (!href) return false;
        if (href.startsWith('//') || href.includes('\\')) return false;
        if (href.startsWith('/') || href.startsWith('#')) return true;

        try {
            const url = new URL(href, window.location.origin);
            return LINK_SCHEMES.has(url.protocol) && !url.username && !url.password;
        } catch {
            return false;
        }
    }

    /**
     * Destaca visualmente el término inicial de un elemento de lista cuando tiene
     * la forma «Etiqueta: descripción». Solo se aplica mientras se edita: el
     * sanitizador retira el span al guardar, por lo que el JSON no cambia.
     */
    function decorateListLead(rich) {
        if (!rich || rich.querySelector('.cbe-list-lead')) return;

        const first = rich.firstChild;
        if (!first || first.nodeType !== Node.TEXT_NODE) return;

        const text = first.textContent || '';
        const colon = text.indexOf(':');
        if (colon <= 0) return;

        const lead = text.slice(0, colon);
        if (!lead.trim() || lead.length > 80) return;
        if (!/\p{L}/u.test(lead)) return;
        if (/https?|www\./i.test(lead)) return;

        const span = document.createElement('span');
        span.className = 'cbe-list-lead';
        span.textContent = text.slice(0, colon + 1);
        first.textContent = text.slice(colon + 1);
        rich.insertBefore(span, first);
    }

    /**
     * Deja únicamente el subconjunto inline que el servidor acepta para RichText.
     * No sustituye la sanitización del servidor; solo evita inyectar markup activo
     * mientras se edita o se pega contenido.
     */
    function sanitizeInline(html) {
        const source = String(html ?? '');
        if (!source.trim()) return '';

        const documentFragment = new DOMParser().parseFromString(
            `<body>${source}</body>`, 'text/html');
        if (!documentFragment.body) return '';

        cleanInlineChildren(documentFragment.body);
        return documentFragment.body.innerHTML;
    }

    function cleanInlineChildren(parent) {
        for (const node of Array.from(parent.childNodes)) {
            if (node.nodeType === Node.TEXT_NODE) continue;
            if (node.nodeType !== Node.ELEMENT_NODE) {
                node.remove();
                continue;
            }

            const tag = node.tagName.toLowerCase();
            if (DANGEROUS_TAGS.has(tag)) {
                node.remove();
                continue;
            }

            if (!ALLOWED_INLINE_TAGS.has(tag)) {
                cleanInlineChildren(node);
                while (node.firstChild) parent.insertBefore(node.firstChild, node);
                node.remove();
                continue;
            }

            if (tag === 'a') {
                const href = node.getAttribute('href') || '';
                for (const attribute of Array.from(node.attributes)) {
                    if (!['href', 'title'].includes(attribute.name.toLowerCase())) {
                        node.removeAttribute(attribute.name);
                    }
                }

                if (href && isSafeHref(href)) {
                    node.setAttribute('href', href);
                    if (/^https?:/i.test(href)) {
                        node.setAttribute('target', '_blank');
                        node.setAttribute('rel', 'noopener noreferrer');
                    } else {
                        node.removeAttribute('target');
                        node.removeAttribute('rel');
                    }
                } else {
                    node.removeAttribute('href');
                    node.removeAttribute('target');
                    node.removeAttribute('rel');
                }
            } else {
                for (const attribute of Array.from(node.attributes)) {
                    node.removeAttribute(attribute.name);
                }
            }

            cleanInlineChildren(node);
        }
    }

    function defaultsFor(type) {
        switch (type) {
            case 'heading':
                return { level: 2, text: '' };
            case 'ordered-list':
            case 'bullet-list':
                return { items: [''] };
            case 'quote':
                return { text: '', attribution: null };
            case 'callout':
                return { variant: 'info', title: null, text: '' };
            case 'image':
                return {
                    imageId: null, url: null, alt: '', caption: null, credit: null,
                    width: null, height: null
                };
            case 'document':
                return { documentId: null, title: null, description: null };
            case 'table':
                return {
                    headers: ['Columna 1', 'Columna 2', 'Columna 3'],
                    rows: [['', '', '']],
                    caption: null
                };
            case 'code':
                return { code: '', language: null };
            case 'divider':
                return {};
            default:
                return { text: '' };
        }
    }

    class ContentBlocksEditor {
        constructor(root, input) {
            this.root = root;
            this.input = input;
            this.canvas = root.querySelector('[data-cbe-canvas]');
            this.blocks = [];
            this.activeEditable = null;
            this.inlineToolbar = null;
            this.hideTimer = null;
            this.selectionTimer = null;
            this.noticeTimer = null;
            this.selectedBlock = null;
            this.inserterMenu = null;
            this.inserterMenuCleanup = null;
            this.draggedBlock = null;
            this.ignoreSelectionUntil = 0;
            this.dirty = false;
            this.initialized = false;
            this.undoStack = [];
            this.redoStack = [];
            this.toolbar = null;
            this.snackbar = null;
            this.snackbarTimer = null;
            this.confirmOpen = false;

            this.allowedImageHosts = (root.dataset.allowedImageHosts || '')
                .split(',').map(host => host.trim().toLowerCase()).filter(Boolean);
            this.uploadUrl = root.dataset.uploadUrl || '/admin/articulos/upload-inline';
            this.articleId = root.dataset.articleId || '';
            this.enableDocumentBlock = root.dataset.documentBlockEnabled === 'true';
            this.documentsById = new Map();
            this.maxBlocks = toInt(root.dataset.maxBlocks, 100);
            this.maxListItems = toInt(root.dataset.maxListItems, 50);
            this.maxTableRows = toInt(root.dataset.maxTableRows, 50);
            this.maxTableColumns = toInt(root.dataset.maxTableColumns, 10);
            this.maxUrlLength = toInt(root.dataset.maxUrlLength, 2048);
        }

        init() {
            if (!this.canvas) return;

            this.toolbar = this.createEditorToolbar();
            this.root.insertBefore(this.toolbar, this.canvas);

            this.status = element('div', 'cbe-status');
            this.status.setAttribute('role', 'status');
            this.status.setAttribute('aria-live', 'polite');
            this.root.insertBefore(this.status, this.canvas);

            this.inlineToolbar = this.createInlineToolbar();
            this.root.appendChild(this.inlineToolbar);

            // El lienzo recibe el foco tras borrar un bloque, para que los atajos
            // (Ctrl+Z) sigan funcionando aunque el campo editado ya no exista.
            this.canvas.tabIndex = -1;

            const initial = this.parseInitial();
            if (initial.length === 0) {
                this.addBlock('paragraph', defaultsFor('paragraph'), false, false);
            } else {
                initial.forEach(item => this.addBlock(item.type, item, false, false));
            }

            this.sync();
            this.initialized = true;
            this.updateToolbarState();
            this.alignStickyToolbar();
            window.addEventListener('resize', () => this.alignStickyToolbar());
            this.loadDocumentCatalog();
            document.addEventListener('keydown', event => this.handleShortcut(event));

            const form = this.input.closest('form');
            form?.addEventListener('submit', () => {
                this.sync();
                this.dirty = false;
            });

            // Evita perder cambios si se abandona la página sin guardar.
            window.addEventListener('beforeunload', event => {
                if (!this.dirty) return;
                event.preventDefault();
                event.returnValue = '';
            });

            document.addEventListener('selectionchange', () => this.handleSelectionChange());

            document.addEventListener('pointerdown', event => {
                if (this.root.contains(event.target)) return;
                if (this.inserterMenu?.contains(event.target)) return;
                this.clearSelectedBlock();
                this.closeInserterMenu();
            });

            // Al pulsar fuera de la burbuja, desaparece de inmediato: si se
            // queda encima del texto, impide hacer clic en el contenido de al lado.
            document.addEventListener('pointerdown', event => {
                if (!this.inlineToolbar || this.inlineToolbar.hidden) return;
                if (this.inlineToolbar.contains(event.target)) return;
                this.hideInlineToolbarNow();
            }, true);

            this.canvas.addEventListener('pointerdown', event => {
                if (event.target === this.canvas) this.clearSelectedBlock();
            });

            // La marca de validación deja de ser vigente en cuanto se edita el bloque;
            // al revalidar, el servidor vuelve a decidir si sigue teniendo observaciones.
            this.canvas.addEventListener('input', event => {
                const card = event.target.closest?.('.cbe-block');
                if (card) this.clearBlockIssue(card);
                // Escribir después de deshacer invalida lo que se podía rehacer.
                if (this.redoStack.length) {
                    this.redoStack = [];
                    this.updateToolbarState();
                }
            });

            document.addEventListener('scroll', () => {
                if (this.inlineToolbar && !this.inlineToolbar.hidden) {
                    this.scheduleHideInlineToolbar();
                }
            }, { passive: true, capture: true });
        }

        /**
         * Barra fija sobre el lienzo: concentra las acciones globales (añadir,
         * deshacer, rehacer), el contador de bloques y la ayuda de atajos, para
         * que no dependan de descubrir los controles ocultos de cada bloque.
         */
        createEditorToolbar() {
            const bar = element('div', 'cbe-toolbar');
            bar.setAttribute('role', 'toolbar');
            bar.setAttribute('aria-label', 'Acciones del editor');

            const add = element('button', 'cbe-toolbar-btn cbe-toolbar-btn-primary',
                `${ICONS.plus}<span>Añadir bloque</span>`);
            add.type = 'button';
            add.title = 'Insertar un bloque después del bloque seleccionado';
            add.addEventListener('click', () => {
                const index = this.selectedBlock
                    ? this.blocks.indexOf(this.selectedBlock) + 1
                    : this.blocks.length;
                this.openInserterMenu(add, index);
            });

            const undo = this.toolbarIconButton(
                `Deshacer (${keyHint(MOD_KEY, 'Z')})`, ICONS.undo, () => this.undo());
            const redo = this.toolbarIconButton(
                `Rehacer (${keyHint(MOD_KEY, 'Y')})`, ICONS.redo, () => this.redo());

            const counter = element('span', 'cbe-toolbar-counter');
            counter.setAttribute('aria-live', 'polite');

            const help = this.toolbarIconButton('Atajos de teclado', ICONS.keyboard,
                () => this.openShortcutsPanel(help));

            const history = element('div', 'cbe-toolbar-group');
            history.append(undo, redo);

            bar.append(add, element('span', 'cbe-toolbar-separator'), history,
                element('span', 'cbe-toolbar-spacer'), counter, help);

            this.toolbarAdd = add;
            this.toolbarUndo = undo;
            this.toolbarRedo = redo;
            this.toolbarCounter = counter;
            return bar;
        }

        toolbarIconButton(label, icon, handler) {
            const button = element('button', 'cbe-toolbar-btn cbe-toolbar-icon', icon);
            button.type = 'button';
            button.title = label;
            button.setAttribute('aria-label', label);
            button.addEventListener('click', handler);
            return button;
        }

        updateToolbarState() {
            if (!this.toolbar) return;
            this.toolbarUndo.disabled = this.undoStack.length === 0;
            this.toolbarRedo.disabled = this.redoStack.length === 0;

            const count = this.blocks.length;
            const atLimit = count >= this.maxBlocks;
            this.toolbarCounter.textContent =
                `${count} / ${this.maxBlocks} bloque${this.maxBlocks === 1 ? '' : 's'}`;
            this.toolbarCounter.title = atLimit
                ? 'Has alcanzado el máximo de bloques'
                : `Quedan ${this.maxBlocks - count} bloques disponibles`;
            this.toolbarCounter.classList.toggle('is-near-limit',
                !atLimit && count >= Math.ceil(this.maxBlocks * 0.9));
            this.toolbarCounter.classList.toggle('is-at-limit', atLimit);
            this.toolbarAdd.disabled = atLimit;
        }

        /** Coloca la barra justo debajo de la cabecera fija del panel. */
        alignStickyToolbar() {
            if (!this.toolbar) return;
            const header = this.root.closest('main')?.querySelector(':scope > header');
            const offset = header && getComputedStyle(header).position === 'sticky'
                ? header.offsetHeight : 0;
            this.toolbar.style.top = `${offset}px`;
        }

        openShortcutsPanel(anchor) {
            this.closeInserterMenu();
            const panel = element('div', 'cbe-inserter-menu cbe-shortcuts-panel');
            panel.setAttribute('role', 'dialog');
            panel.setAttribute('aria-label', 'Atajos de teclado');

            const header = element('div', 'cbe-shortcuts-header');
            header.appendChild(element('p', 'cbe-menu-heading', 'Atajos de teclado'));
            const close = element('button', 'cbe-icon-btn', '×');
            close.type = 'button';
            close.setAttribute('aria-label', 'Cerrar');
            close.addEventListener('click', () => {
                this.closeInserterMenu();
                anchor.focus();
            });
            header.appendChild(close);

            const list = element('dl', 'cbe-shortcuts-list');
            SHORTCUTS.forEach(item => {
                const keys = element('dt', 'cbe-shortcut-keys',
                    item.keys.map(key => `<kbd>${escapeHtml(key)}</kbd>`).join('<span>+</span>'));
                const label = element('dd', 'cbe-shortcut-label', escapeHtml(item.label));
                list.append(keys, label);
            });

            panel.append(header, list);
            this.presentMenu(anchor, panel);
        }

        createInlineToolbar() {
            const bar = element('div', 'cbe-inline-toolbar');
            bar.hidden = true;
            bar.setAttribute('role', 'toolbar');
            bar.setAttribute('aria-label', 'Formato de texto');
            const formatButton = (cmd, icon, label, keys, extra = '') => {
                const hint = keys ? ` (${keyHint(...keys)})` : '';
                return `<button type="button" class="cbe-format-btn${extra}" data-cmd="${cmd}" title="${label}${hint}" aria-label="${label}" aria-pressed="false">${icon}</button>`;
            };
            bar.innerHTML = `
                <div class="cbe-inline-group">
                    ${formatButton('bold', ICONS.bold, 'Negrita', [MOD_KEY, 'B'])}
                    ${formatButton('italic', ICONS.italic, 'Cursiva', [MOD_KEY, 'I'])}
                    ${formatButton('underline', ICONS.underline, 'Subrayado', [MOD_KEY, 'U'])}
                    ${formatButton('strikeThrough', ICONS.strike, 'Tachado', null)}
                </div>
                <span class="cbe-inline-separator" aria-hidden="true"></span>
                <div class="cbe-inline-group">
                    ${formatButton('mark', ICONS.highlight, 'Resaltar texto', [MOD_KEY, 'Shift', 'H'], ' cbe-format-btn-highlight')}
                    ${formatButton('createLink', ICONS.link, 'Insertar o editar enlace', [MOD_KEY, 'K'])}
                </div>
            `;

            bar.querySelectorAll('button[data-cmd]').forEach(button => {
                button.addEventListener('mousedown', event => {
                    event.preventDefault();
                    this.applyInlineCommand(button.dataset.cmd);
                });
            });

            // No se cancela el pointerdown de los botones: hacerlo suprime el
            // mousedown posterior en Chromium y el comando nunca se ejecutaría.
            // Solo se cierra la burbuja al pulsar su fondo (fuera de un botón).
            bar.addEventListener('pointerdown', event => {
                if (event.target.closest('button')) return;
                this.hideInlineToolbarNow();
            });
            return bar;
        }

        parseInitial() {
            const raw = (this.input.value || '').trim();
            if (!raw) return [];

            try {
                const parsed = JSON.parse(raw);
                if (!Array.isArray(parsed)) {
                    this.notify('El cuerpo guardado no es una lista de bloques.');
                    return [];
                }

                return parsed.filter(item =>
                    item && typeof item === 'object' && TYPE_LABEL[item.type]);
            } catch (error) {
                console.warn('No se pudo leer el JSON del cuerpo editorial', error);
                this.notify('El cuerpo guardado no es un JSON válido. Se ha iniciado un editor vacío.');
                return [];
            }
        }

        addBlock(type, data, focus = true, runSync = true) {
            return this.insertBlockAt(this.blocks.length, type, data, focus, runSync);
        }

        insertBlockAt(index, type, data, focus = true, runSync = true) {
            if (this.blocks.length >= this.maxBlocks) {
                this.notify(`El cuerpo no puede superar los ${this.maxBlocks} bloques.`);
                return null;
            }

            if (runSync) this.checkpoint();
            const block = this.createBlock(type, data);
            const target = Math.max(0, Math.min(index, this.blocks.length));
            this.blocks.splice(target, 0, block);
            this.renderCanvas();

            if (runSync) this.sync();
            if (focus) {
                this.focusFirstField(block.el);
                this.selectBlock(block);
            }
            return block;
        }

        blockTypeOptions() {
            const options = [];
            BLOCK_TYPES
                .filter(item => item.type !== 'document' || this.enableDocumentBlock)
                .forEach(item => {
                    if (item.type === 'heading') {
                        [2, 3].forEach(level => {
                            options.push({
                                type: 'heading',
                                level,
                                label: `Encabezado H${level}`,
                                group: item.group,
                                description: level === 2 ? 'Título de sección principal' : 'Subtítulo dentro de una sección'
                            });
                        });
                    } else {
                        options.push({
                            type: item.type,
                            level: null,
                            label: item.label,
                            group: item.group,
                            description: item.description
                        });
                    }
                });
            return options;
        }

        /**
         * Menú para insertar un bloque: agrupado por categoría, con icono y
         * descripción, buscador y navegación con flechas.
         * Con `replaceBlock` el bloque elegido sustituye a ese bloque (se usa al
         * pulsar «/» en un párrafo vacío) en lugar de insertarse a continuación.
         */
        openInserterMenu(anchor, index, { replaceBlock = null } = {}) {
            this.closeInserterMenu();

            const menu = element('div', 'cbe-inserter-menu cbe-inserter-menu-rich');
            menu.setAttribute('role', 'menu');
            menu.setAttribute('aria-label', 'Insertar bloque');

            const searchWrap = element('label', 'cbe-inserter-search', ICONS.search);
            const search = document.createElement('input');
            search.type = 'search';
            search.placeholder = 'Buscar tipo de bloque...';
            search.setAttribute('aria-label', 'Buscar tipo de bloque');
            search.autocomplete = 'off';
            searchWrap.appendChild(search);
            menu.appendChild(searchWrap);

            const empty = element('p', 'cbe-inserter-empty', 'Ningún bloque coincide con la búsqueda.');
            empty.hidden = true;

            const options = this.blockTypeOptions();
            const sections = [];
            BLOCK_GROUPS.forEach(group => {
                const groupOptions = options.filter(option => option.group === group.id);
                if (groupOptions.length === 0) return;

                const section = element('div', 'cbe-inserter-group');
                section.setAttribute('role', 'group');
                section.setAttribute('aria-label', group.label);
                section.appendChild(element('p', 'cbe-menu-heading', escapeHtml(group.label)));

                groupOptions.forEach(option => {
                    const button = element('button', 'cbe-inserter-item cbe-inserter-option',
                        `<span class="cbe-inserter-icon">${this.typeIconMarkup(option.type, { level: option.level })}</span>`
                        + `<span class="cbe-inserter-copy"><span class="cbe-inserter-label">${escapeHtml(option.label)}</span>`
                        + `<span class="cbe-inserter-desc">${escapeHtml(option.description || '')}</span></span>`);
                    button.type = 'button';
                    button.setAttribute('role', 'menuitem');
                    button.dataset.search = `${option.label} ${option.description || ''} ${option.type}`
                        .normalize('NFD').replace(/[̀-ͯ]/g, '').toLowerCase();
                    button.addEventListener('click', () => {
                        this.closeInserterMenu();
                        const data = option.type === 'heading'
                            ? Object.assign(defaultsFor('heading'), { level: option.level })
                            : defaultsFor(option.type);
                        if (replaceBlock && this.blocks.includes(replaceBlock)) {
                            this.replaceBlockWith(replaceBlock, option.type, data);
                        } else {
                            this.insertBlockAt(index, option.type, data);
                        }
                    });
                    section.appendChild(button);
                });

                sections.push(section);
                menu.appendChild(section);
            });
            menu.appendChild(empty);

            search.addEventListener('input', () => {
                const term = search.value.normalize('NFD').replace(/[̀-ͯ]/g, '')
                    .toLowerCase().trim();
                let visible = 0;
                sections.forEach(section => {
                    let sectionVisible = 0;
                    section.querySelectorAll('.cbe-inserter-option').forEach(button => {
                        const match = !term || button.dataset.search.includes(term);
                        button.hidden = !match;
                        if (match) sectionVisible += 1;
                    });
                    section.hidden = sectionVisible === 0;
                    visible += sectionVisible;
                });
                empty.hidden = visible > 0;
            });

            search.addEventListener('keydown', event => {
                if (event.key === 'Enter') {
                    event.preventDefault();
                    menu.querySelector('.cbe-inserter-option:not([hidden])')?.click();
                } else if (event.key === 'ArrowDown') {
                    event.preventDefault();
                    menu.querySelector('.cbe-inserter-option:not([hidden])')?.focus();
                }
            });

            this.presentMenu(anchor, menu, { focusTarget: search });
        }

        /** Sustituye un bloque por otro de un tipo nuevo (con sus valores por defecto). */
        replaceBlockWith(block, type, data) {
            const index = this.blocks.indexOf(block);
            if (index < 0) return;

            this.checkpoint();
            const newBlock = this.createBlock(type, data);
            this.blocks[index] = newBlock;
            if (this.selectedBlock === block) this.selectedBlock = null;
            this.renderCanvas();
            this.sync();
            this.selectBlock(newBlock);
            this.focusFirstField(newBlock.el);
        }

        openBlockMenu(anchor, block) {
            this.closeInserterMenu();

            const menu = element('div', 'cbe-inserter-menu');
            menu.setAttribute('role', 'menu');
            menu.setAttribute('aria-label', 'Opciones del bloque');

            const heading = element('p', 'cbe-menu-heading', 'Convertir en');
            menu.appendChild(heading);

            const currentLevel = Number(
                block.el.querySelector('[data-field="level"]')?.value) === 3 ? 3 : 2;

            this.blockTypeOptions().forEach(option => {
                const isCurrent = option.type === block.type
                    && (option.type !== 'heading' || option.level === currentLevel);

                const button = element('button',
                    `cbe-inserter-item${isCurrent ? ' is-current' : ''}`,
                    `${this.typeIconMarkup(option.type, { level: option.level })}<span>${escapeHtml(option.label)}</span>`);
                button.type = 'button';
                button.setAttribute('role', 'menuitemradio');
                button.setAttribute('aria-checked', isCurrent ? 'true' : 'false');
                button.addEventListener('click', () => {
                    this.closeInserterMenu();
                    if (option.type === 'heading') {
                        if (block.type === 'heading' && currentLevel === option.level) return;
                        this.requestChangeType(block, 'heading', { level: option.level });
                        return;
                    }
                    if (option.type !== block.type) this.requestChangeType(block, option.type);
                });
                menu.appendChild(button);
            });

            menu.appendChild(element('div', 'cbe-menu-separator'));

            const blockIndex = this.blocks.indexOf(block);
            const actions = [
                {
                    label: 'Mover arriba',
                    icon: ICONS.up,
                    hint: keyHint(ALT_KEY, 'Shift', '↑'),
                    disabled: blockIndex <= 0,
                    run: () => this.moveBlock(block, -1)
                },
                {
                    label: 'Mover abajo',
                    icon: ICONS.down,
                    hint: keyHint(ALT_KEY, 'Shift', '↓'),
                    disabled: blockIndex >= this.blocks.length - 1,
                    run: () => this.moveBlock(block, 1)
                },
                {
                    label: 'Duplicar bloque',
                    icon: ICONS.copy,
                    hint: keyHint(ALT_KEY, 'Shift', 'D'),
                    disabled: this.blocks.length >= this.maxBlocks,
                    run: () => this.duplicateBlock(block)
                },
                {
                    label: 'Eliminar bloque',
                    icon: ICONS.trash,
                    hint: keyHint(ALT_KEY, 'Shift', 'Supr'),
                    danger: true,
                    run: () => this.requestRemoveBlock(block)
                }
            ];

            actions.forEach(action => {
                const button = element('button',
                    `cbe-inserter-item cbe-menu-action${action.danger ? ' is-danger' : ''}`,
                    `${action.icon}<span>${action.label}</span>`
                    + (action.hint ? `<kbd class="cbe-menu-kbd">${escapeHtml(action.hint)}</kbd>` : ''));
                button.type = 'button';
                button.setAttribute('role', 'menuitem');
                button.disabled = !!action.disabled;
                button.addEventListener('click', () => {
                    this.closeInserterMenu();
                    action.run();
                });
                menu.appendChild(button);
            });

            this.presentMenu(anchor, menu);
        }

        presentMenu(anchor, menu, { focusTarget = null } = {}) {
            document.body.appendChild(menu);

            const rect = anchor.getBoundingClientRect();
            const viewportWidth = window.visualViewport?.width || window.innerWidth;
            const viewportHeight = window.visualViewport?.height || window.innerHeight;
            const width = menu.offsetWidth;
            // Junto a un botón pequeño se centra en él; junto a un campo ancho
            // (al pulsar «/») se alinea con su borde izquierdo.
            const preferred = rect.width > 120 ? rect.left : rect.left - width / 2;
            const left = Math.min(
                Math.max(8, preferred),
                Math.max(8, viewportWidth - width - 8));
            menu.style.left = `${left}px`;

            const menuHeight = menu.offsetHeight;
            const below = rect.bottom + 6;
            let top = below + menuHeight > viewportHeight - 8
                ? rect.top - menuHeight - 6
                : below;
            top = Math.max(8, Math.min(top, viewportHeight - menuHeight - 8));
            menu.style.top = `${top}px`;

            const onPointerDown = event => {
                if (menu.contains(event.target) || anchor.contains(event.target)) return;
                this.closeInserterMenu();
            };
            const onKeyDown = event => {
                if (event.key === 'Escape') {
                    event.preventDefault();
                    this.closeInserterMenu();
                    anchor.focus();
                    return;
                }
                if (!menu.contains(document.activeElement)) return;
                this.navigateMenu(menu, event);
            };

            document.addEventListener('pointerdown', onPointerDown, true);
            document.addEventListener('keydown', onKeyDown);
            this.inserterMenuCleanup = () => {
                document.removeEventListener('pointerdown', onPointerDown, true);
                document.removeEventListener('keydown', onKeyDown);
            };
            this.inserterMenu = menu;
            (focusTarget || menu.querySelector('button:not([disabled])'))?.focus();
        }

        /** Navegación con flechas, Inicio y Fin entre las opciones visibles del menú. */
        navigateMenu(menu, event) {
            if (!['ArrowDown', 'ArrowUp', 'Home', 'End'].includes(event.key)) return;
            // El buscador gestiona sus propias teclas (incluida la flecha abajo).
            if (event.target.tagName === 'INPUT') return;

            const items = Array.from(menu.querySelectorAll('button[role^="menuitem"]'))
                .filter(button => !button.disabled && button.offsetParent !== null);
            if (items.length === 0) return;

            event.preventDefault();
            const current = items.indexOf(document.activeElement);
            let next;
            if (event.key === 'Home') next = 0;
            else if (event.key === 'End') next = items.length - 1;
            else if (event.key === 'ArrowDown') next = current < 0 ? 0 : (current + 1) % items.length;
            else if (current <= 0) {
                // Desde la primera opción, la flecha arriba vuelve al buscador si existe.
                const search = menu.querySelector('input[type="search"]');
                if (search && current === 0) {
                    search.focus();
                    return;
                }
                next = items.length - 1;
            } else next = current - 1;

            items[next].focus();
        }

        closeInserterMenu() {
            if (this.inserterMenuCleanup) {
                this.inserterMenuCleanup();
                this.inserterMenuCleanup = null;
            }
            this.inserterMenu?.remove();
            this.inserterMenu = null;
        }

        renderCanvas() {
            if (!this.canvas) return;
            this.canvas.innerHTML = '';

            this.blocks.forEach(block => {
                this.canvas.appendChild(block.el);
            });

            this.refreshIndices();
            this.updateToolbarState();
        }

        /**
         * Lleva al usuario a un bloque concreto (por ejemplo, al pulsar una
         * observación de la validación). Devuelve false si el índice no existe.
         */
        focusBlock(index) {
            const block = this.blocks[index];
            if (!block || !block.el) return false;

            this.selectBlock(block);
            block.el.scrollIntoView({ behavior: 'smooth', block: 'center' });
            this.focusFirstField(block.el);

            const previous = block.el.style.boxShadow;
            block.el.style.transition = 'box-shadow 0.2s ease';
            block.el.style.boxShadow = '0 0 0 3px rgba(245, 158, 11, 0.55)';
            setTimeout(() => {
                block.el.style.boxShadow = previous || '';
            }, 1800);

            return true;
        }

        /**
         * Reemplaza el cuerpo completo del artículo. Lo usa la corrección con IA
         * después de revisar y normalizar los bloques devueltos por el modelo.
         */
        replaceBlocks(blocks) {
            if (!Array.isArray(blocks)) return;

            const items = blocks.filter(item =>
                item && typeof item === 'object' && TYPE_LABEL[item.type]);
            const source = items.length > 0 ? items : [{ type: 'paragraph' }];

            // La corrección con IA puede deshacerse como cualquier otro cambio.
            this.checkpoint();
            this.clearSelectedBlock();
            this.blocks = [];
            source.forEach(item => {
                if (this.blocks.length >= this.maxBlocks) return;
                this.blocks.push(this.createBlock(item.type, item));
            });

            this.renderCanvas();
            this.sync();
            this.dirty = true;
            this.showSnackbar('Cuerpo reemplazado por la corrección.', {
                actionLabel: 'Deshacer',
                action: () => this.undo()
            });
        }

        /**
         * Marca con rojo (errores) o ámbar (avisos) los bloques señalados por la
         * validación y muestra dentro de cada bloque la observación detectada.
         * Reemplaza las marcas y notas de la validación anterior. El resumen del
         * panel de validación se conserva para mantener la vista global.
         *
         * @param {Array<{severity?: string, message?: string, blockIndexes?: number[]}>} issues
         */
        markIssues(issues) {
            this.clearIssueMarks();
            if (!Array.isArray(issues)) return;

            const issuesByIndex = new Map();
            issues.forEach(issue => {
                const indexes = Array.isArray(issue.blockIndexes) ? issue.blockIndexes : [];
                const message = String(issue.message ?? '').trim();
                if (indexes.length === 0 || !message) return;

                const severity = issue.severity === 'error' ? 'error' : 'warning';
                indexes.forEach(index => {
                    const record = issuesByIndex.get(index) || { severity: 'warning', messages: [] };
                    if (severity === 'error') record.severity = 'error';
                    if (!record.messages.includes(message)) record.messages.push(message);
                    issuesByIndex.set(index, record);
                });
            });

            issuesByIndex.forEach((record, index) => {
                const block = this.blocks[index];
                if (!block || !block.el) return;

                block.el.classList.add(
                    record.severity === 'error' ? 'has-issue-error' : 'has-issue-warning');
                this.renderBlockIssue(block, record);
            });
        }

        /** Inserta la nota con las observaciones detectadas dentro del bloque. */
        renderBlockIssue(block, record) {
            const note = element(
                'div', `cbe-block-issue cbe-block-issue-${record.severity}`);
            note.setAttribute('role', 'note');

            const title = element(
                'p',
                'cbe-block-issue-title',
                record.severity === 'error'
                    ? 'Observación detectada (error)'
                    : 'Observación detectada (aviso)');

            const list = element('ul', 'cbe-block-issue-list');
            record.messages.forEach(message => {
                const item = document.createElement('li');
                item.textContent = message;
                list.appendChild(item);
            });

            note.append(title, list);
            block.el.appendChild(note);
        }

        /** Quita las marcas de validación de todos los bloques. */
        clearIssueMarks() {
            this.blocks.forEach(block => {
                block.el?.classList.remove('has-issue-error', 'has-issue-warning');
                block.el?.querySelector('.cbe-block-issue')?.remove();
            });
        }

        /** Quita la marca y la nota de un bloque concreto (por ejemplo, al editarlo). */
        clearBlockIssue(card) {
            if (!card) return;
            card.classList.remove('has-issue-error', 'has-issue-warning');
            card.querySelector('.cbe-block-issue')?.remove();
        }

        selectBlock(block) {
            if (!block || this.selectedBlock === block) return;
            this.selectedBlock?.el.classList.remove('is-selected');
            this.selectedBlock = block;
            block.el.classList.add('is-selected');
        }

        clearSelectedBlock() {
            this.selectedBlock?.el.classList.remove('is-selected');
            this.selectedBlock = null;
        }

        createBlock(type, data) {
            const block = { type, el: null };
            const normalized = this.normaliseData(type, data);
            const card = element('article', 'cbe-block');
            card.dataset.type = type;
            if (type === 'heading') {
                card.dataset.level = String(Number(normalized.level) === 3 ? 3 : 2);
            }

            const side = this.buildBlockSideControls(block, type, normalized);
            const body = this.buildBlockBody(block, type, normalized);
            // Etiqueta visible del tipo de bloque (antes solo estaba en un tooltip).
            const typeTag = element('span', 'cbe-block-type', escapeHtml(this.typeDisplayLabel(type, normalized)));
            typeTag.setAttribute('aria-hidden', 'true');
            card.append(side, typeTag, body);
            block.el = card;

            card.addEventListener('pointerdown', () => this.selectBlock(block));
            card.addEventListener('focusin', () => this.selectBlock(block));
            this.attachBlockDrag(block);
            return block;
        }

        buildBlockSideControls(block, type, data) {
            const side = element('div', 'cbe-block-side');

            const add = this.iconButton(
                'Insertar bloque después',
                ICONS.plus,
                () => this.openInserterMenu(add, this.blocks.indexOf(block) + 1),
                'cbe-side-btn cbe-side-add');

            const handle = element('span', 'cbe-drag-handle', '<span></span>'.repeat(6));
            handle.title = `Arrastrar para mover (o ${keyHint(ALT_KEY, 'Shift', '↑/↓')})`;
            handle.setAttribute('aria-hidden', 'true');
            handle.draggable = true;

            const typeButton = this.iconButton(
                `Opciones del bloque (${this.typeDisplayLabel(type, data)})`,
                ICONS.more,
                () => this.openBlockMenu(typeButton, block),
                'cbe-side-btn');

            side.append(add, handle, typeButton);
            return side;
        }

        attachBlockDrag(block) {
            const handle = block.el.querySelector('.cbe-drag-handle');
            if (!handle) return;

            handle.addEventListener('dragstart', event => {
                this.draggedBlock = block;
                block.el.classList.add('is-dragging');
                if (event.dataTransfer) {
                    event.dataTransfer.effectAllowed = 'move';
                    event.dataTransfer.setData('text/plain', String(this.blocks.indexOf(block)));
                }
            });

            handle.addEventListener('dragend', () => this.finishBlockDrag());

            block.el.addEventListener('dragover', event => {
                if (!this.draggedBlock || this.draggedBlock === block) return;
                event.preventDefault();
                if (event.dataTransfer) event.dataTransfer.dropEffect = 'move';
                const rect = block.el.getBoundingClientRect();
                const after = event.clientY > rect.top + rect.height / 2;
                block.el.classList.toggle('is-drop-after', after);
                block.el.classList.toggle('is-drop-before', !after);
            });

            block.el.addEventListener('dragleave', event => {
                if (event.relatedTarget && block.el.contains(event.relatedTarget)) return;
                block.el.classList.remove('is-drop-before', 'is-drop-after');
            });

            block.el.addEventListener('drop', event => {
                if (!this.draggedBlock || this.draggedBlock === block) return;
                event.preventDefault();

                const dragged = this.draggedBlock;
                const from = this.blocks.indexOf(dragged);
                const rect = block.el.getBoundingClientRect();
                const after = event.clientY > rect.top + rect.height / 2;
                let to = this.blocks.indexOf(block) + (after ? 1 : 0);
                if (from < to) to -= 1;

                this.finishBlockDrag();
                if (from < 0 || to < 0 || from === to) return;

                this.checkpoint();
                this.blocks.splice(from, 1);
                this.blocks.splice(to, 0, dragged);
                this.renderCanvas();
                this.sync();
                this.selectBlock(dragged);
            });
        }

        finishBlockDrag() {
            this.draggedBlock = null;
            this.canvas?.querySelectorAll('.cbe-block').forEach(card => {
                card.classList.remove('is-dragging', 'is-drop-before', 'is-drop-after');
            });
        }

        typeDisplayLabel(type, data = {}) {
            if (type === 'heading') {
                return `Encabezado H${Number(data.level) === 3 ? 3 : 2}`;
            }
            return TYPE_LABEL[type] || 'Bloque';
        }

        typeIconMarkup(type, data = {}) {
            switch (type) {
                case 'heading':
                    return `<span class="cbe-type-glyph">H${Number(data.level) === 3 ? 3 : 2}</span>`;
                case 'bullet-list':
                    return '<svg viewBox="0 0 24 24" fill="none" stroke="currentColor" aria-hidden="true"><path stroke-linecap="round" stroke-linejoin="round" stroke-width="2" d="M8 6h12M8 12h12M8 18h12"/><circle cx="4" cy="6" r="1.2" fill="currentColor"/><circle cx="4" cy="12" r="1.2" fill="currentColor"/><circle cx="4" cy="18" r="1.2" fill="currentColor"/></svg>';
                case 'ordered-list':
                    return '<span class="cbe-type-glyph">1.</span>';
                case 'quote':
                    return '<span class="cbe-type-glyph">“</span>';
                case 'callout':
                    return '<span class="cbe-type-glyph">!</span>';
                case 'image':
                    return ICONS.image;
                case 'document':
                    return ICONS.document;
                case 'table':
                    return '<svg viewBox="0 0 24 24" fill="none" stroke="currentColor" aria-hidden="true"><rect x="3" y="4" width="18" height="16" rx="1"/><path stroke-linecap="round" d="M3 10h18M9 4v16M15 4v16"/></svg>';
                case 'code':
                    return '<span class="cbe-type-glyph">&lt;/&gt;</span>';
                case 'divider':
                    return '<span class="cbe-type-glyph">—</span>';
                default:
                    return '<svg viewBox="0 0 24 24" fill="none" stroke="currentColor" aria-hidden="true"><path stroke-linecap="round" stroke-linejoin="round" stroke-width="2" d="M4 6h16M4 12h16M4 18h10"/></svg>';
            }
        }

        buildBlockBody(block, type, data) {
            switch (type) {
                case 'heading':
                    return this.buildHeadingBody(block, data);
                case 'ordered-list':
                case 'bullet-list':
                    return this.buildListBody(block, type, data);
                case 'quote':
                    return this.buildQuoteBody(data);
                case 'callout':
                    return this.buildCalloutBody(data);
                case 'image':
                    return this.buildImageBody(data);
                case 'document':
                    return this.buildDocumentBody(data);
                case 'table':
                    return this.buildTableBody(data);
                case 'code':
                    return this.buildCodeBody(data);
                case 'divider':
                    return this.buildDividerBody();
                default:
                    return this.buildParagraphBody(data);
            }
        }

        buildParagraphBody(data) {
            const body = element('div', 'cbe-block-body');
            const rich = this.createRich(data.text, 'Escribe un párrafo o pulsa «/» para insertar un bloque...', () => {
                document.execCommand('insertLineBreak');
            });
            rich.addEventListener('keydown', event => {
                if (event.key !== '/' || event.ctrlKey || event.metaKey || event.altKey) return;
                if (plainTextFromHtml(rich.innerHTML)) return;
                const block = this.blocks.find(item => item.el.contains(rich));
                if (!block) return;
                event.preventDefault();
                this.openInserterMenu(rich, this.blocks.indexOf(block) + 1, { replaceBlock: block });
            });
            body.appendChild(rich);
            return body;
        }

        buildHeadingBody(block, data) {
            const body = element('div', 'cbe-block-body');
            const row = element('div', 'cbe-row cbe-row-heading');

            const level = element('input');
            level.type = 'hidden';
            level.dataset.field = 'level';
            level.value = String(Number(data.level) === 3 ? 3 : 2);

            const text = this.createHeadingControl(data.text);
            row.append(level, text);
            body.appendChild(row);
            return body;
        }

        /**
         * Campo de encabezado multilínea: mantiene el texto completo visible
         * (los H2/H3 largos no se recortan como en un input de una sola línea)
         * pero sin permitir saltos de línea internos.
         */
        createHeadingControl(value) {
            const field = document.createElement('textarea');
            field.className = 'cbe-input cbe-heading-input';
            field.rows = 1;
            field.value = value || '';
            field.placeholder = 'Escribe un encabezado...';
            field.dataset.field = 'text';
            field.autocomplete = 'off';
            field.spellcheck = true;
            field.setAttribute('aria-label', 'Texto del encabezado');

            const autosize = () => {
                if (!field.isConnected) return;
                field.style.height = 'auto';
                if (field.scrollHeight > 0) {
                    field.style.height = `${field.scrollHeight}px`;
                }
            };

            field.addEventListener('input', () => {
                autosize();
                this.sync();
            });
            field.addEventListener('keydown', event => {
                if (event.key !== 'Enter') return;
                event.preventDefault();
                field.blur();
            });

            requestAnimationFrame(autosize);
            return field;
        }

        buildListBody(block, type, data) {
            const body = element('div', 'cbe-block-body');
            const list = element(type === 'ordered-list' ? 'ol' : 'ul', 'cbe-list');
            list.dataset.field = 'items';

            const items = Array.isArray(data.items) && data.items.length > 0 ? data.items : [''];
            items.forEach(item => this.appendListItem(list, item, false));

            const controls = element('div', 'cbe-list-controls');
            const add = element('button', 'cbe-btn cbe-btn-small', `${ICONS.plus}<span>Añadir elemento</span>`);
            add.type = 'button';
            add.addEventListener('click', () => {
                const item = this.appendListItem(list, '', true);
                if (item) this.sync();
            });

            const remove = element('button', 'cbe-btn cbe-btn-small cbe-btn-muted', 'Quitar último');
            remove.type = 'button';
            remove.title = 'Quitar el último elemento de la lista';
            remove.addEventListener('click', () => {
                const last = list.lastElementChild;
                if (last) this.requestRemoveListItem(list, last);
            });

            controls.append(add, remove);
            body.append(list, controls);
            return body;
        }

        appendListItem(list, value, focus) {
            if (list.children.length >= this.maxListItems) {
                this.notify(`La lista no puede superar los ${this.maxListItems} elementos.`);
                return null;
            }

            const item = element('li', 'cbe-list-item');
            const rich = this.createRich(value, 'Elemento de la lista...', () => {
                const next = this.appendListItem(list, '', true);
                if (next) this.sync();
            });
            rich.dataset.field = 'item';
            decorateListLead(rich);
            rich.addEventListener('blur', () => decorateListLead(rich));

            const remove = this.iconButton('Eliminar elemento',
                ICONS.trash, () => this.requestRemoveListItem(list, item),
                'cbe-icon-btn-danger cbe-list-remove');
            remove.type = 'button';

            item.append(rich, remove);
            list.appendChild(item);
            if (focus) rich.focus();
            return item;
        }

        buildQuoteBody(data) {
            const body = element('div', 'cbe-block-body cbe-quote');
            const text = this.createRich(data.text, 'Escribe la cita...', () => {
                document.execCommand('insertLineBreak');
            });
            text.classList.add('cbe-quote-text');

            const attribution = this.createPlainInput(
                data.attribution || '', 'Autor o fuente de la cita', 'attribution');
            attribution.classList.add('cbe-quote-attribution');

            body.append(text, attribution);
            return body;
        }

        buildCalloutBody(data) {
            const body = element('div', 'cbe-block-body cbe-callout');
            body.dataset.variant = CALLOUT_VARIANTS.includes(data.variant) ? data.variant : 'info';

            const row = element('div', 'cbe-row');
            const variant = element('select', 'cbe-select');
            variant.dataset.field = 'variant';
            variant.setAttribute('aria-label', 'Variante del callout');
            [['info', 'Información'], ['tip', 'Consejo'], ['warning', 'Atención'], ['success', 'Confirmación']]
                .forEach(([value, label]) => {
                    const option = document.createElement('option');
                    option.value = value;
                    option.textContent = label;
                    option.selected = body.dataset.variant === value;
                    variant.appendChild(option);
                });
            variant.addEventListener('change', () => {
                body.dataset.variant = variant.value;
                this.sync();
            });

            const title = this.createPlainInput(data.title || '', 'Título opcional', 'title');
            row.append(this.fieldGroup('Variante', variant), this.fieldGroup('Título', title));

            const text = this.createRich(data.text, 'Mensaje o dato clave...', () => {
                document.execCommand('insertLineBreak');
            });

            body.append(row, this.fieldGroup('Contenido', text));
            return body;
        }

        buildImageBody(data) {
            const body = element('div', 'cbe-block-body cbe-image-body');

            const preview = element('div', 'cbe-image-preview');
            const image = document.createElement('img');
            image.alt = 'Vista previa de la imagen';
            image.loading = 'lazy';
            image.decoding = 'async';
            const empty = element('span', 'cbe-image-empty', 'Sin imagen seleccionada');
            preview.append(image, empty);

            const imageId = document.createElement('input');
            imageId.type = 'hidden';
            imageId.dataset.field = 'imageId';
            imageId.value = data.imageId || '';

            const width = document.createElement('input');
            width.type = 'hidden';
            width.dataset.field = 'width';
            width.value = data.width || '';

            const height = document.createElement('input');
            height.type = 'hidden';
            height.dataset.field = 'height';
            height.value = data.height || '';

            const url = this.createPlainInput(
                data.url || '', 'https://... o /uploads/...', 'url');
            url.classList.add('cbe-mono');

            const alt = this.createPlainInput(
                data.alt || '', 'Descripción para accesibilidad', 'alt');
            const caption = this.createPlainInput(
                data.caption || '', 'Pie de foto (opcional)', 'caption');
            const credit = this.createPlainInput(
                data.credit || '', 'Crédito o agencia (opcional)', 'credit');

            const actions = element('div', 'cbe-image-actions');
            const library = element('button', 'cbe-btn cbe-btn-small cbe-btn-primary',
                `${ICONS.image}<span>Biblioteca</span>`);
            library.type = 'button';
            library.dataset.imageLibrary = 'true';

            const upload = element('button', 'cbe-btn cbe-btn-small',
                `${ICONS.upload}<span>Subir</span>`);
            upload.type = 'button';
            upload.dataset.imageUpload = 'true';

            const clear = element('button', 'cbe-btn cbe-btn-small cbe-btn-muted', 'Limpiar');
            clear.type = 'button';
            clear.dataset.imageClear = 'true';

            const file = document.createElement('input');
            file.type = 'file';
            file.accept = 'image/*';
            file.hidden = true;
            file.dataset.field = 'file';

            const error = element('p', 'cbe-error');
            error.setAttribute('role', 'alert');

            actions.append(library, upload, clear, file);
            const row = element('div', 'cbe-row cbe-row-3');
            row.append(
                this.fieldGroup('Texto alternativo', alt),
                this.fieldGroup('Pie de foto', caption),
                this.fieldGroup('Crédito', credit));

            body.append(preview, this.fieldGroup('URL de la imagen', url), row, actions, error);
            body.append(imageId, width, height);

            this.bindImageEvents(body);
            this.updateImagePreview(body);
            this.validateImage(body);
            return body;
        }

        buildDocumentBody(data) {
            const body = element('div', 'cbe-block-body cbe-document-body');
            body.dataset.documentBody = 'true';

            const documentId = document.createElement('input');
            documentId.type = 'hidden';
            documentId.dataset.field = 'documentId';
            documentId.value = data.documentId || '';

            const card = element('div', 'cbe-document-card is-empty');
            card.innerHTML =
                '<div class="cbe-document-main">' +
                    '<span class="cbe-document-icon" data-document-icon>DOC</span>' +
                    '<span class="cbe-document-copy">' +
                        '<span class="cbe-document-name" data-document-name>Selecciona un documento</span>' +
                        '<span class="cbe-document-meta" data-document-meta>PDF, DOCX, XLSX...</span>' +
                    '</span>' +
                '</div>' +
                '<div class="cbe-document-actions">' +
                    '<button type="button" class="cbe-btn cbe-btn-small cbe-btn-primary" data-document-pick>' +
                        ICONS.document + '<span>Elegir documento</span></button>' +
                    '<button type="button" class="cbe-btn cbe-btn-small cbe-btn-muted" data-document-clear>Quitar</button>' +
                '</div>';

            const title = this.createPlainInput(
                data.title || '', 'Título opcional', 'title');
            const description = this.createPlainInput(
                data.description || '', 'Descripción opcional', 'description');

            const fields = element('div', 'cbe-row cbe-row-2');
            fields.append(
                this.fieldGroup('Título visible (opcional)', title),
                this.fieldGroup('Descripción (opcional)', description));

            body.append(card, fields, documentId);
            this.bindDocumentEvents(body);
            this.updateDocumentPreview(body);
            return body;
        }

        bindDocumentEvents(body) {
            const input = body.querySelector('[data-field="documentId"]');
            const pick = body.querySelector('[data-document-pick]');
            const clear = body.querySelector('[data-document-clear]');

            pick?.addEventListener('click', () => {
                this.openDocumentLibrary(selected => {
                    if (!selected?.id || !input) return;

                    input.value = selected.id;
                    this.documentsById.set(selected.id, selected);
                    this.updateDocumentPreview(body);
                    this.sync();
                });
            });

            clear?.addEventListener('click', () => {
                if (input) input.value = '';
                this.updateDocumentPreview(body);
                this.sync();
            });
        }

        updateDocumentPreview(body) {
            const input = body.querySelector('[data-field="documentId"]');
            const card = body.querySelector('.cbe-document-card');
            const icon = body.querySelector('[data-document-icon]');
            const name = body.querySelector('[data-document-name]');
            const meta = body.querySelector('[data-document-meta]');
            const clear = body.querySelector('[data-document-clear]');
            const pick = body.querySelector('[data-document-pick]');
            const id = String(input?.value || '').trim();
            const doc = id ? this.documentsById.get(id) : null;

            let label = 'DOC';
            let title = 'Selecciona un documento';
            let detail = 'PDF, DOCX, XLSX...';

            if (id && doc) {
                label = String(doc.extension || '').replace('.', '').toUpperCase() || 'DOC';
                title = doc.displayName || doc.originalFileName || 'Documento';
                detail = `${label}${doc.sizeLabel ? ' · ' + doc.sizeLabel : ''}`;
            } else if (id) {
                title = 'Documento no disponible';
                detail = 'Eliminado o sin acceso';
            }

            if (icon) icon.textContent = label;
            if (name) name.textContent = title;
            if (meta) meta.textContent = detail;
            card?.classList.toggle('is-empty', !id || !doc);
            if (clear) clear.disabled = !id;
            if (pick) {
                pick.innerHTML = ICONS.document + '<span>' + (id ? 'Cambiar' : 'Elegir documento') + '</span>';
            }
        }

        openDocumentLibrary(callback) {
            if (typeof window.openDocumentPicker === 'function') {
                window.openDocumentPicker(callback);
                return;
            }

            this.notify('El selector de documentos no está disponible.');
        }

        async loadDocumentCatalog() {
            if (!this.enableDocumentBlock) return;

            try {
                const response = await fetch(
                    `/admin/documentos/listado?currentArticleId=${encodeURIComponent(this.articleId)}`,
                    { headers: { Accept: 'application/json' } });

                if (!response.ok) return;

                const data = await response.json();
                const documents = Array.isArray(data) ? data : [];
                this.documentsById = new Map(documents.map(doc => [doc.id, doc]));
                this.canvas?.querySelectorAll('[data-document-body]')
                    .forEach(body => this.updateDocumentPreview(body));
            } catch (error) {
                console.warn('No se pudo cargar la biblioteca de documentos', error);
            }
        }

        bindImageEvents(body) {
            const url = body.querySelector('[data-field="url"]');
            const imageId = body.querySelector('[data-field="imageId"]');
            const alt = body.querySelector('[data-field="alt"]');
            const caption = body.querySelector('[data-field="caption"]');
            const credit = body.querySelector('[data-field="credit"]');
            const file = body.querySelector('[data-field="file"]');
            const upload = body.querySelector('[data-image-upload]');
            const library = body.querySelector('[data-image-library]');
            const clear = body.querySelector('[data-image-clear]');

            url?.addEventListener('input', () => {
                if (imageId) imageId.value = '';
                delete body.dataset.preview;
                this.updateImagePreview(body);
                this.validateImage(body);
                this.sync();
            });

            alt?.addEventListener('input', () => {
                this.validateImage(body);
                this.sync();
            });
            caption?.addEventListener('input', () => this.sync());
            credit?.addEventListener('input', () => this.sync());

            library?.addEventListener('click', () => {
                this.openMediaLibrary(selected => this.applyLibraryImage(body, selected));
            });

            upload?.addEventListener('click', () => file?.click());

            file?.addEventListener('change', async () => {
                if (!file.files || file.files.length === 0) return;
                const selected = file.files[0];
                file.value = '';
                await this.uploadImage(body, selected);
            });

            clear?.addEventListener('click', () => {
                if (url) url.value = '';
                if (imageId) imageId.value = '';
                const width = body.querySelector('[data-field="width"]');
                const height = body.querySelector('[data-field="height"]');
                if (width) width.value = '';
                if (height) height.value = '';
                delete body.dataset.preview;
                this.updateImagePreview(body);
                this.validateImage(body);
                this.sync();
            });
        }

        updateImagePreview(body) {
            const urlInput = body.querySelector('[data-field="url"]');
            const preview = body.querySelector('.cbe-image-preview');
            const image = preview?.querySelector('img');
            if (!preview || !image) return;

            const url = (urlInput?.value || '').trim() || body.dataset.preview || '';
            const canPreview = this.isPreviewUrl(url);

            if (canPreview) {
                image.src = url;
                preview.classList.add('has-image');
            } else {
                image.removeAttribute('src');
                preview.classList.remove('has-image');
            }
        }

        validateImage(body) {
            const urlInput = body.querySelector('[data-field="url"]');
            const imageId = body.querySelector('[data-field="imageId"]')?.value || '';
            const alt = body.querySelector('[data-field="alt"]');
            const error = body.querySelector('.cbe-error');
            const url = (urlInput?.value || '').trim();
            const messages = [];

            if (!imageId && !url) {
                messages.push('Selecciona una imagen de la biblioteca o indica una URL.');
            } else if (url && !this.isAllowedImageUrl(url)) {
                messages.push('La URL debe ser relativa o usar HTTPS y un host permitido.');
            }

            if (!alt?.value.trim()) {
                messages.push('El texto alternativo es obligatorio.');
            }

            if (urlInput) urlInput.classList.toggle('cbe-invalid', !!url && !this.isAllowedImageUrl(url));
            alt?.classList.toggle('cbe-invalid', !alt?.value.trim());

            if (error) {
                error.textContent = messages.join(' ');
                error.classList.toggle('is-visible', messages.length > 0);
            }
        }

        applyLibraryImage(body, selected) {
            if (!selected) return;

            const urlInput = body.querySelector('[data-field="url"]');
            const imageId = body.querySelector('[data-field="imageId"]');
            const alt = body.querySelector('[data-field="alt"]');
            const width = body.querySelector('[data-field="width"]');
            const height = body.querySelector('[data-field="height"]');
            const candidate = String(selected.url || '').trim();

            if (imageId) imageId.value = selected.id || '';
            if (urlInput) {
                urlInput.value = candidate && this.isAllowedImageUrl(candidate) ? candidate : '';
            }

            if (alt && !alt.value.trim()) {
                alt.value = selected.alt || selected.fileName || '';
            }
            if (width) width.value = selected.width || '';
            if (height) height.value = selected.height || '';

            const previewUrl = selected.thumbnailUrl || selected.url || '';
            if (previewUrl) body.dataset.preview = previewUrl;
            else delete body.dataset.preview;

            this.updateImagePreview(body);
            this.validateImage(body);
            this.sync();
        }

        async uploadImage(body, file) {
            const formData = new FormData();
            formData.append('file', file);
            if (this.articleId) formData.append('articleId', this.articleId);

            const token = document.querySelector('input[name="__RequestVerificationToken"]')?.value;
            const button = body.querySelector('[data-image-upload]');
            const original = button?.innerHTML;
            if (button) {
                button.disabled = true;
                button.textContent = 'Subiendo...';
            }

            try {
                const response = await fetch(this.uploadUrl, {
                    method: 'POST',
                    headers: token ? { RequestVerificationToken: token } : {},
                    body: formData
                });

                const data = await response.json().catch(() => null);
                if (!response.ok) {
                    this.notify(data?.error || 'No se pudo subir la imagen.');
                    return;
                }

                if (data?.id) {
                    this.applyLibraryImage(body, {
                        id: data.id,
                        url: data.url,
                        alt: data.alt,
                        fileName: file.name,
                        width: data.width,
                        height: data.height
                    });
                } else if (data?.error) {
                    this.notify(data.error);
                }
            } catch (error) {
                console.error('Error subiendo imagen del bloque', error);
                this.notify('No se pudo subir la imagen del bloque.');
            } finally {
                if (button) {
                    button.disabled = false;
                    button.innerHTML = original;
                }
            }
        }

        buildTableBody(data) {
            const body = element('div', 'cbe-block-body cbe-table-body');
            const controls = element('div', 'cbe-table-controls');
            const addRow = element('button', 'cbe-btn cbe-btn-small', '+ Fila');
            const removeRow = element('button', 'cbe-btn cbe-btn-small cbe-btn-muted', '− Fila');
            const addColumn = element('button', 'cbe-btn cbe-btn-small', '+ Columna');
            const removeColumn = element('button', 'cbe-btn cbe-btn-small cbe-btn-muted', '− Columna');
            [addRow, removeRow, addColumn, removeColumn].forEach(button => button.type = 'button');
            controls.append(addRow, removeRow, addColumn, removeColumn);

            const wrapper = element('div', 'cbe-table-wrap');
            const table = element('table', 'cbe-table');
            const thead = document.createElement('thead');
            const headerRow = document.createElement('tr');
            const tbody = document.createElement('tbody');

            const headers = Array.isArray(data.headers) && data.headers.length > 0
                ? data.headers : ['Columna 1'];
            headers.forEach(header => headerRow.appendChild(this.createTableCell(header, true)));
            thead.appendChild(headerRow);

            const rows = Array.isArray(data.rows) ? data.rows : [];
            rows.forEach(row => {
                const tr = document.createElement('tr');
                for (let index = 0; index < headers.length; index += 1) {
                    tr.appendChild(this.createTableCell(row?.[index] || '', false));
                }
                tbody.appendChild(tr);
            });

            table.append(thead, tbody);
            wrapper.appendChild(table);

            const caption = this.createPlainInput(
                data.caption || '', 'Título o pie de la tabla (opcional)', 'caption');

            addRow.addEventListener('click', () => {
                if (tbody.rows.length >= this.maxTableRows - 1) {
                    this.notify(`La tabla no puede superar las ${this.maxTableRows} filas incluida la cabecera.`);
                    return;
                }
                const count = headerRow.children.length;
                const tr = document.createElement('tr');
                for (let index = 0; index < count; index += 1) {
                    tr.appendChild(this.createTableCell('', false));
                }
                tbody.appendChild(tr);
                this.sync();
                tr.querySelector('input')?.focus();
            });

            removeRow.title = 'Quitar la última fila';
            removeColumn.title = 'Quitar la última columna';

            const cellsHaveText = cells => cells.some(cell =>
                (cell.querySelector('input')?.value || '').trim().length > 0);

            removeRow.addEventListener('click', async () => {
                const row = tbody.rows[tbody.rows.length - 1];
                if (!row) return;
                if (cellsHaveText(Array.from(row.cells))) {
                    const ok = await this.confirmAction(
                        'La última fila contiene datos. ¿Quieres quitarla?',
                        { title: 'Quitar fila', acceptLabel: 'Quitar fila' });
                    if (!ok || !row.isConnected) return;
                }
                this.checkpoint();
                row.remove();
                this.sync();
                this.offerUndo('Fila eliminada.');
            });

            addColumn.addEventListener('click', () => {
                if (headerRow.children.length >= this.maxTableColumns) {
                    this.notify(`La tabla no puede superar las ${this.maxTableColumns} columnas.`);
                    return;
                }
                headerRow.appendChild(this.createTableCell('', true));
                Array.from(tbody.rows).forEach(row => {
                    row.appendChild(this.createTableCell('', false));
                });
                this.sync();
            });

            removeColumn.addEventListener('click', async () => {
                if (headerRow.children.length <= 1) {
                    this.notify('La tabla necesita al menos una columna.');
                    return;
                }
                const lastCells = Array.from(tbody.rows)
                    .map(row => row.lastElementChild).filter(Boolean);
                if (cellsHaveText(lastCells)) {
                    const header = headerRow.lastElementChild?.querySelector('input')?.value.trim();
                    const ok = await this.confirmAction(
                        `La columna ${header ? `«${header}»` : 'final'} contiene datos. ¿Quieres quitarla?`,
                        { title: 'Quitar columna', acceptLabel: 'Quitar columna' });
                    if (!ok || headerRow.children.length <= 1) return;
                }
                this.checkpoint();
                headerRow.lastElementChild?.remove();
                Array.from(tbody.rows).forEach(row => row.lastElementChild?.remove());
                this.sync();
                this.offerUndo('Columna eliminada.');
            });

            body.append(controls, wrapper, this.fieldGroup('Pie de tabla', caption));
            return body;
        }

        createTableCell(value, isHeader) {
            const cell = document.createElement(isHeader ? 'th' : 'td');
            const input = document.createElement('input');
            input.type = 'text';
            input.className = 'cbe-table-input';
            input.dataset.field = isHeader ? 'header' : 'cell';
            input.value = value || '';
            input.placeholder = isHeader ? 'Columna' : 'Dato';
            input.addEventListener('input', () => this.sync());
            cell.appendChild(input);
            return cell;
        }

        buildCodeBody(data) {
            const body = element('div', 'cbe-block-body cbe-code-body');
            const code = document.createElement('textarea');
            code.className = 'cbe-code';
            code.rows = 7;
            code.spellcheck = false;
            code.dataset.field = 'code';
            code.value = data.code || '';
            code.placeholder = 'Pega o escribe el código...';
            code.addEventListener('input', () => this.sync());

            const language = this.createPlainInput(
                data.language || '', 'csharp, javascript, json...', 'language');

            body.append(
                this.fieldGroup('Código', code),
                this.fieldGroup('Lenguaje (opcional)', language));
            return body;
        }

        buildDividerBody() {
            const body = element('div', 'cbe-block-body cbe-divider-body');
            body.innerHTML = '<span class="cbe-divider-line"></span><span>Separador visual</span><span class="cbe-divider-line"></span>';
            return body;
        }

        createRich(value, placeholder, onEnter) {
            const rich = element('div', 'cbe-rich');
            rich.contentEditable = 'true';
            rich.dataset.field = 'text';
            rich.dataset.placeholder = placeholder;
            rich.setAttribute('role', 'textbox');
            rich.setAttribute('aria-multiline', 'true');
            rich.innerHTML = sanitizeInline(value);

            rich.addEventListener('input', () => this.sync());
            rich.addEventListener('focus', () => {
                this.activeEditable = rich;
            });
            rich.addEventListener('blur', () => this.scheduleHideInlineToolbar());
            rich.addEventListener('keydown', event => {
                const modifier = event.ctrlKey || event.metaKey;
                if (!modifier || event.altKey) return;
                const key = event.key.toLowerCase();
                if (event.shiftKey && key === 'h') {
                    event.preventDefault();
                    this.applyInlineCommand('mark', rich, true);
                } else if (!event.shiftKey && key === 'k') {
                    event.preventDefault();
                    this.applyInlineCommand('createLink', rich, true);
                }
            });
            rich.addEventListener('paste', event => {
                const html = event.clipboardData?.getData('text/html');
                const text = event.clipboardData?.getData('text/plain');
                if (html) {
                    event.preventDefault();
                    document.execCommand('insertHTML', false, sanitizeInline(html));
                } else if (text) {
                    event.preventDefault();
                    document.execCommand('insertText', false, text);
                }
                this.sync();
            });

            if (onEnter) {
                rich.addEventListener('keydown', event => {
                    if (event.key === 'Enter' && !event.shiftKey) {
                        event.preventDefault();
                        onEnter();
                        this.sync();
                    }
                });
            }

            return rich;
        }

        createPlainInput(value, placeholder, field) {
            const input = element('input', 'cbe-input');
            input.type = 'text';
            input.value = value || '';
            input.placeholder = placeholder || '';
            input.dataset.field = field;
            input.autocomplete = 'off';
            input.addEventListener('input', () => this.sync());
            return input;
        }

        fieldGroup(label, control) {
            const wrapper = element('div', 'cbe-field');
            const text = element('span', 'cbe-label', escapeHtml(label));
            control.setAttribute('aria-label', label);
            wrapper.append(text, control);
            return wrapper;
        }

        iconButton(label, icon, handler, extraClass = '') {
            const button = element('button', `cbe-icon-btn ${extraClass}`.trim(), icon);
            button.type = 'button';
            button.title = label;
            button.setAttribute('aria-label', label);
            button.addEventListener('click', event => {
                event.preventDefault();
                event.stopPropagation();
                handler();
            });
            return button;
        }

        handleSelectionChange() {
            clearTimeout(this.selectionTimer);
            this.selectionTimer = setTimeout(() => {
                if (Date.now() < this.ignoreSelectionUntil) return;

                const selection = document.getSelection();
                if (!selection || selection.rangeCount === 0) {
                    this.updateFormatState(null);
                    this.scheduleHideInlineToolbar();
                    return;
                }

                const container = selection.getRangeAt(0).commonAncestorContainer;
                const element = container.nodeType === Node.ELEMENT_NODE
                    ? container
                    : container.parentElement;
                const field = element?.closest('.cbe-rich');
                if (!field || !this.root.contains(field)) {
                    this.updateFormatState(null);
                    this.scheduleHideInlineToolbar();
                    return;
                }

                // Con el cursor dentro de un enlace se mantiene visible la burbuja
                // para que el usuario pueda abrir el diálogo y cambiar la URL, sin
                // necesidad de seleccionar todo el texto enlazado.
                const anchor = element?.closest('a');
                const inLink = !!anchor && field.contains(anchor);
                if (selection.isCollapsed && !inLink) {
                    this.updateFormatState(null);
                    this.scheduleHideInlineToolbar();
                    return;
                }

                this.showInlineToolbar(field);
                this.updateFormatState(field);
            }, 10);
        }

        showInlineToolbar(field) {
            this.activeEditable = field;
            if (!this.inlineToolbar) return;

            clearTimeout(this.hideTimer);
            const selection = document.getSelection();            let rect = null;
            if (selection && !selection.isCollapsed && selection.rangeCount > 0) {
                const rangeRect = selection.getRangeAt(0).getBoundingClientRect();
                if (rangeRect && (rangeRect.width || rangeRect.height)) rect = rangeRect;
            }
            if (!rect) rect = field.getBoundingClientRect();

            this.inlineToolbar.hidden = false;
            const barRect = this.inlineToolbar.getBoundingClientRect();
            const gap = 10;
            const viewportW = window.innerWidth;
            const viewportH = window.innerHeight;

            // Evita que la burbuja se coloque fuera del bloque actual y tape
            // el bloque anterior (por ejemplo, el encabezado que hay encima).
            const blockRect = field.closest('.cbe-block')?.getBoundingClientRect();
            let top = rect.top - barRect.height - gap;
            const fitsInsideBlock = !blockRect || top >= blockRect.top;
            if (!fitsInsideBlock || top < 8) {
                const below = rect.bottom + gap;
                if (below + barRect.height <= viewportH - 8) top = below;
            }
            top = Math.max(8, Math.min(top, viewportH - barRect.height - 8));

            let left = rect.left + (rect.width / 2) - (barRect.width / 2);
            left = Math.max(8, Math.min(left, viewportW - barRect.width - 8));

            this.inlineToolbar.style.top = `${Math.round(top)}px`;
            this.inlineToolbar.style.left = `${Math.round(left)}px`;
        }

        updateFormatState(field = null) {
            const activeField = field && this.root.contains(field) ? field : null;
            const activeBlock = activeField?.closest('.cbe-block') || null;
            const selection = document.getSelection();
            const anchorNode = selection?.anchorNode || null;
            const inField = !!activeField && !!anchorNode && activeField.contains(anchorNode);
            const states = {
                bold: false, italic: false, underline: false,
                strikeThrough: false, mark: false, createLink: false
            };

            if (inField) {
                try {
                    states.bold = document.queryCommandState('bold');
                    states.italic = document.queryCommandState('italic');
                    states.underline = document.queryCommandState('underline');
                } catch (error) {
                    states.bold = false;
                    states.italic = false;
                    states.underline = false;
                }

                const elementNode = anchorNode.nodeType === Node.ELEMENT_NODE
                    ? anchorNode
                    : anchorNode.parentElement;
                states.strikeThrough = !!elementNode?.closest('s, strike');
                states.mark = !!elementNode?.closest('mark');
                states.createLink = !!elementNode?.closest('a');
            }

            this.root.querySelectorAll('.cbe-format-btn[data-cmd]').forEach(button => {
                const buttonBlock = button.closest('.cbe-block');
                const applies = !buttonBlock || (activeBlock && buttonBlock === activeBlock);
                const active = !!applies && !!states[button.dataset.cmd];
                button.classList.toggle('is-active', active);
                button.setAttribute('aria-pressed', active ? 'true' : 'false');
            });
        }

        hideInlineToolbarNow() {
            clearTimeout(this.hideTimer);
            if (!this.inlineToolbar) return;
            this.inlineToolbar.hidden = true;
            this.activeEditable = null;
            this.updateFormatState(null);
        }

        scheduleHideInlineToolbar() {
            clearTimeout(this.hideTimer);
            this.hideTimer = setTimeout(() => {
                if (!this.inlineToolbar) return;
                if (this.inlineToolbar.contains(document.activeElement)) return;
                this.hideInlineToolbarNow();
            }, 180);
        }

        closestInlineElement(node, field, selector) {
            let current = node;
            if (!current) return null;
            if (current.nodeType !== Node.ELEMENT_NODE) current = current.parentElement;
            const match = current?.closest?.(selector) || null;
            return match && field.contains(match) ? match : null;
        }

        selectContents(node) {
            if (!node) return;
            const range = document.createRange();
            range.selectNodeContents(node);
            const selection = document.getSelection();
            if (!selection) return;
            selection.removeAllRanges();
            selection.addRange(range);
        }

        unwrapInlineElement(node) {
            const parent = node?.parentNode;
            if (!parent) return;

            const first = node.firstChild;
            const last = node.lastChild;
            while (node.firstChild) parent.insertBefore(node.firstChild, node);
            node.remove();

            if (!first || !last) return;
            const range = document.createRange();
            range.setStartBefore(first);
            range.setEndAfter(last);
            const selection = document.getSelection();
            if (!selection) return;
            selection.removeAllRanges();
            selection.addRange(range);
        }

        /**
         * Alterna un contenedor inline (p. ej. <mark> o <s>) sobre la selección.
         * Se usa un wrapper semántico en lugar de estilos en línea para que el
         * servidor y la vista pública los conserven.
         */
        toggleInlineWrapper(field, tagName) {
            const selection = document.getSelection();
            if (!selection || selection.rangeCount === 0) return false;

            const range = selection.getRangeAt(0);
            if (!field.contains(range.commonAncestorContainer)) return false;
            if (range.collapsed) {
                this.notify('Selecciona primero el texto al que quieres aplicar el formato.');
                return false;
            }

            const existing = this.closestInlineElement(range.commonAncestorContainer, field, tagName);
            if (existing) {
                this.unwrapInlineElement(existing);
                return true;
            }

            const wrapper = document.createElement(tagName);
            wrapper.appendChild(range.extractContents());
            range.insertNode(wrapper);
            this.selectContents(wrapper);
            return true;
        }

        applyInlineCommand(command, field = this.activeEditable, showBubble = true) {
            if (!field) return;
            this.ignoreSelectionUntil = Date.now() + 350;

            if (command === 'createLink') {
                const selection = document.getSelection();
                const range = selection && selection.rangeCount > 0
                    ? selection.getRangeAt(0)
                    : null;
                const inField = !!range && field.contains(range.commonAncestorContainer);

                if (!inField) {
                    this.notify('Coloca el cursor o selecciona el texto que quieres enlazar.');
                    return;
                }

                // Si el cursor está dentro de un enlace, el diálogo debe mostrar su
                // URL actual para que el usuario pueda cambiarla. Antes se abría
                // siempre vacío, así que no había forma de editar el enlace existente.
                const existingAnchor = this.closestInlineElement(
                    range.commonAncestorContainer, field, 'a');
                if (!existingAnchor && range.collapsed) {
                    this.notify('Selecciona el texto al que quieres agregar el enlace.');
                    return;
                }

                const savedRange = range.cloneRange();
                const currentHref = existingAnchor?.getAttribute('href') || '';

                const applyLink = (url) => {
                    if (url === null || url === undefined) return;
                    const value = String(url).trim();

                    if (!value && !existingAnchor) {
                        this.notify('Escribe la URL del enlace.');
                        return;
                    }

                    if (value && !isSafeHref(value)) {
                        this.notify('El enlace debe usar http, https, mailto o una ruta interna.');
                        return;
                    }

                    field.focus();

                    if (existingAnchor && existingAnchor.isConnected) {
                        if (!value) {
                            // Dejar el campo vacío quita el enlace conservando el texto.
                            this.unwrapInlineElement(existingAnchor);
                        } else {
                            existingAnchor.setAttribute('href', value);
                            if (/^https?:/i.test(value)) {
                                existingAnchor.setAttribute('target', '_blank');
                                existingAnchor.setAttribute('rel', 'noopener noreferrer');
                            } else {
                                existingAnchor.removeAttribute('target');
                                existingAnchor.removeAttribute('rel');
                            }
                        }
                    } else {
                        const activeSelection = document.getSelection();
                        activeSelection.removeAllRanges();
                        activeSelection.addRange(savedRange);
                        document.execCommand('createLink', false, value);
                    }

                    this.updateFormatState(field);
                    this.sync();
                    if (showBubble) this.showInlineToolbar(field);
                };

                const message = existingAnchor
                    ? 'URL del enlace (déjala vacía para quitar el enlace):'
                    : 'URL del enlace (https://, mailto: o ruta interna):';
                window.appPrompt(message, currentHref || 'https://', {
                    title: existingAnchor ? 'Editar enlace' : 'Insertar enlace',
                    acceptLabel: existingAnchor ? 'Actualizar enlace' : 'Insertar enlace',
                    requireValue: false
                }).then(applyLink);
                return;
            }

            field.focus();

            if (command === 'mark') {
                this.toggleInlineWrapper(field, 'mark');
            } else if (command === 'strikeThrough') {
                this.toggleInlineWrapper(field, 's');
            } else {
                document.execCommand(command, false, null);
            }

            this.updateFormatState(field);
            this.sync();
            if (showBubble) this.showInlineToolbar(field);
        }

        moveBlock(block, delta, { keepFocus = false } = {}) {
            const from = this.blocks.indexOf(block);
            const to = from + delta;
            if (from < 0 || to < 0 || to >= this.blocks.length) return;

            // Al reordenar, el nodo se reinserta y pierde el foco y el cursor:
            // se guardan para que mover con el teclado no interrumpa la escritura.
            const active = document.activeElement;
            const restoreCaret = keepFocus && block.el.contains(active)
                ? this.captureCaret(active) : null;

            this.checkpoint();
            this.blocks.splice(from, 1);
            this.blocks.splice(to, 0, block);
            this.renderCanvas();
            this.sync();
            this.selectBlock(block);
            restoreCaret?.();
            block.el.scrollIntoView({ block: 'nearest', behavior: 'smooth' });
        }

        captureCaret(active) {
            if (active.tagName === 'TEXTAREA' || active.tagName === 'INPUT') {
                const { selectionStart, selectionEnd } = active;
                return () => {
                    active.focus({ preventScroll: true });
                    try { active.setSelectionRange(selectionStart, selectionEnd); } catch { /* tipos sin selección */ }
                };
            }

            const selection = document.getSelection();
            const range = selection && selection.rangeCount > 0 && active.contains(selection.anchorNode)
                ? selection.getRangeAt(0) : null;
            const saved = range ? {
                startContainer: range.startContainer,
                startOffset: range.startOffset,
                endContainer: range.endContainer,
                endOffset: range.endOffset
            } : null;

            return () => {
                active.focus({ preventScroll: true });
                if (!saved) return;
                try {
                    const restored = document.createRange();
                    restored.setStart(saved.startContainer, saved.startOffset);
                    restored.setEnd(saved.endContainer, saved.endOffset);
                    selection.removeAllRanges();
                    selection.addRange(restored);
                } catch { /* el cursor queda al inicio del campo */ }
            };
        }

        removeBlock(block) {
            const index = this.blocks.indexOf(block);
            if (index < 0) return;

            this.checkpoint();
            if (this.selectedBlock === block) this.clearSelectedBlock();
            this.blocks.splice(index, 1);
            if (this.blocks.length === 0) {
                this.addBlock('paragraph', defaultsFor('paragraph'), false, false);
            } else {
                this.renderCanvas();
            }
            this.sync();

            // Se selecciona el bloque vecino y el foco pasa al lienzo para que los
            // atajos (deshacer, eliminar otro bloque) sigan disponibles.
            const neighbour = this.blocks[Math.min(index, this.blocks.length - 1)];
            if (neighbour) this.selectBlock(neighbour);
            this.canvas.focus({ preventScroll: true });
        }

        /**
         * Elimina un bloque pidiendo confirmación cuando tiene contenido. Los
         * bloques vacíos se quitan directamente. En ambos casos se ofrece deshacer.
         */
        async requestRemoveBlock(block) {
            if (!this.blocks.includes(block)) return;

            const data = this.readBlock(block);
            const label = this.typeDisplayLabel(block.type, data);
            if (this.blockHasContent(data)) {
                const snippet = this.blockSnippet(data);
                const ok = await this.confirmAction(
                    `Se eliminará el bloque «${label}»${snippet ? `: “${snippet}”` : ''}. `
                    + 'Podrás deshacerlo justo después.',
                    { title: 'Eliminar bloque', acceptLabel: 'Eliminar bloque' });
                if (!ok || !this.blocks.includes(block)) return;
            }

            this.removeBlock(block);
            this.offerUndo(`Bloque «${label}» eliminado.`);
        }

        async requestRemoveListItem(list, item) {
            const rich = item.querySelector('.cbe-rich');
            const text = plainTextFromHtml(rich?.innerHTML || '');
            if (text) {
                const ok = await this.confirmAction(
                    `Se quitará el elemento “${this.truncate(text, 80)}” de la lista.`,
                    { title: 'Quitar elemento', acceptLabel: 'Quitar elemento' });
                if (!ok || !item.isConnected) return;
            }

            this.checkpoint();
            if (list.children.length > 1) {
                item.remove();
            } else if (rich) {
                rich.innerHTML = '';
            }
            this.sync();
            if (text) this.offerUndo('Elemento de la lista quitado.');
        }

        duplicateBlock(block) {
            const index = this.blocks.indexOf(block);
            if (index < 0) return;

            const copy = this.insertBlockAt(index + 1, block.type, this.readBlock(block));
            if (!copy) return;
            copy.el.scrollIntoView({ block: 'nearest', behavior: 'smooth' });
            this.offerUndo('Bloque duplicado.');
        }

        /**
         * Cambia el tipo de un bloque avisando antes cuando la conversión
         * descarta contenido (tablas, imágenes, documentos o paso a separador).
         */
        async requestChangeType(block, newType, overrides = {}) {
            if (!this.blocks.includes(block)) return;

            const data = this.readBlock(block);
            const lossy = this.blockHasContent(data)
                && newType !== block.type
                && (LOSSY_SOURCE_TYPES.has(block.type) || newType === 'divider');
            const from = this.typeDisplayLabel(block.type, data);
            const to = this.typeDisplayLabel(newType, { level: overrides.level });

            if (lossy) {
                const lost = newType === 'divider'
                    ? 'se perderá todo su contenido'
                    : {
                        table: 'se perderán sus filas y columnas',
                        image: 'se perderán la imagen y sus datos',
                        document: 'se perderá el documento adjunto'
                    }[block.type] || 'se perderá parte de su contenido';
                const ok = await this.confirmAction(
                    `Al convertir «${from}» en «${to}» ${lost}. Podrás deshacerlo justo después.`,
                    { title: 'Convertir bloque', acceptLabel: 'Convertir', type: 'warning' });
                if (!ok || !this.blocks.includes(block)) return;
            }

            this.changeType(block, newType, overrides);
            if (lossy) this.offerUndo(`Bloque convertido en «${to}».`);
        }

        blockHasContent(data) {
            switch (data.type) {
                case 'heading':
                    return !!String(data.text || '').trim();
                case 'ordered-list':
                case 'bullet-list':
                    return Array.isArray(data.items) && data.items.length > 0;
                case 'quote':
                    return !!plainTextFromHtml(data.text) || !!data.attribution;
                case 'callout':
                    return !!plainTextFromHtml(data.text) || !!data.title;
                case 'image':
                    return !!(data.url || data.imageId);
                case 'document':
                    return !!data.documentId;
                case 'table':
                    return !!data.caption
                        || (data.rows || []).some(row => row.some(cell => cell))
                        || (data.headers || []).some(header => header && !/^Columna \d+$/i.test(header));
                case 'code':
                    return !!String(data.code || '').trim();
                case 'divider':
                    return false;
                default:
                    return !!plainTextFromHtml(data.text);
            }
        }

        blockSnippet(data) {
            let text = '';
            switch (data.type) {
                case 'ordered-list':
                case 'bullet-list':
                    text = plainTextFromHtml((data.items || []).join(' · '));
                    break;
                case 'image':
                    text = data.alt || data.caption || '';
                    break;
                case 'document':
                    text = this.documentsById.get(String(data.documentId))?.title || data.title || '';
                    break;
                case 'table':
                    text = data.caption || (data.headers || []).filter(Boolean).join(' · ');
                    break;
                case 'code':
                    text = data.code || '';
                    break;
                case 'heading':
                    text = data.text || '';
                    break;
                default:
                    text = plainTextFromHtml(data.text) || data.title || '';
            }
            return this.truncate(text.replace(/\s+/g, ' ').trim(), 90);
        }

        truncate(text, max) {
            const value = String(text || '');
            return value.length > max ? `${value.slice(0, max - 1).trimEnd()}…` : value;
        }

        async confirmAction(message, options = {}) {
            if (this.confirmOpen) return false;
            this.confirmOpen = true;
            try {
                if (typeof window.appConfirm === 'function') {
                    return !!(await window.appConfirm(message, {
                        type: options.type || 'danger',
                        title: options.title || 'Confirmar',
                        acceptLabel: options.acceptLabel || 'Aceptar',
                        cancelLabel: 'Cancelar'
                    }));
                }
                return window.confirm(message);
            } finally {
                this.confirmOpen = false;
            }
        }

        /* ── Historial (deshacer / rehacer) ────────────────────────────────
           Se guarda una instantánea del JSON del cuerpo antes de cada cambio
           estructural (insertar, borrar, mover, convertir, duplicar, IA).
           La edición de texto dentro de un campo usa el deshacer nativo. */

        checkpoint() {
            if (!this.initialized || !this.input) return;
            this.sync();
            const state = this.input.value;
            if (this.undoStack[this.undoStack.length - 1] !== state) {
                this.undoStack.push(state);
                if (this.undoStack.length > HISTORY_LIMIT) this.undoStack.shift();
            }
            this.redoStack = [];
            this.updateToolbarState();
        }

        undo() {
            if (this.undoStack.length === 0) return false;
            this.sync();
            this.redoStack.push(this.input.value);
            this.restoreState(this.undoStack.pop());
            this.showSnackbar('Cambio deshecho.', { actionLabel: 'Rehacer', action: () => this.redo() });
            return true;
        }

        redo() {
            if (this.redoStack.length === 0) return false;
            this.sync();
            this.undoStack.push(this.input.value);
            this.restoreState(this.redoStack.pop());
            this.showSnackbar('Cambio rehecho.', { actionLabel: 'Deshacer', action: () => this.undo() });
            return true;
        }

        restoreState(json) {
            let items;
            try {
                items = JSON.parse(json);
            } catch {
                return;
            }
            if (!Array.isArray(items)) return;

            const selectedIndex = this.selectedBlock ? this.blocks.indexOf(this.selectedBlock) : -1;
            this.closeInserterMenu();
            this.hideInlineToolbarNow();
            this.selectedBlock = null;

            this.blocks = items
                .filter(item => item && typeof item === 'object' && TYPE_LABEL[item.type])
                .slice(0, this.maxBlocks)
                .map(item => this.createBlock(item.type, item));
            if (this.blocks.length === 0) {
                this.blocks.push(this.createBlock('paragraph', defaultsFor('paragraph')));
            }

            this.renderCanvas();
            this.sync();
            this.dirty = true;

            if (selectedIndex >= 0) {
                this.selectBlock(this.blocks[Math.min(selectedIndex, this.blocks.length - 1)]);
            }
            this.canvas.focus({ preventScroll: true });
            this.updateToolbarState();
        }

        offerUndo(message) {
            this.showSnackbar(message, { actionLabel: 'Deshacer', action: () => this.undo() });
        }

        /** Aviso flotante y temporal con una acción opcional (p. ej. «Deshacer»). */
        showSnackbar(message, { actionLabel = '', action = null, duration = 6500 } = {}) {
            if (!this.snackbar) {
                this.snackbar = element('div', 'cbe-snackbar');
                this.snackbar.setAttribute('role', 'status');
                this.snackbar.setAttribute('aria-live', 'polite');
                this.snackbar.hidden = true;
                this.snackbarText = element('span', 'cbe-snackbar-text');
                this.snackbarAction = element('button', 'cbe-snackbar-action');
                this.snackbarAction.type = 'button';
                const close = element('button', 'cbe-snackbar-close', '×');
                close.type = 'button';
                close.setAttribute('aria-label', 'Cerrar aviso');
                close.addEventListener('click', () => this.hideSnackbar());
                this.snackbar.append(this.snackbarText, this.snackbarAction, close);
                this.snackbar.addEventListener('pointerenter', () => clearTimeout(this.snackbarTimer));
                this.snackbar.addEventListener('pointerleave', () => this.scheduleSnackbarHide(3000));
                document.body.appendChild(this.snackbar);
            }

            this.snackbarText.textContent = message;
            this.snackbarAction.hidden = !action;
            this.snackbarAction.textContent = actionLabel;
            this.snackbarAction.onclick = action
                ? () => {
                    this.hideSnackbar();
                    action();
                }
                : null;
            this.snackbar.hidden = false;
            this.scheduleSnackbarHide(duration);
        }

        scheduleSnackbarHide(delay) {
            clearTimeout(this.snackbarTimer);
            this.snackbarTimer = setTimeout(() => this.hideSnackbar(), delay);
        }

        hideSnackbar() {
            clearTimeout(this.snackbarTimer);
            if (this.snackbar) this.snackbar.hidden = true;
        }

        /** Atajos globales del editor (bloques e historial). */
        handleShortcut(event) {
            if (this.confirmOpen || event.defaultPrevented || event.isComposing) return;
            const dialog = document.getElementById('appDialog');
            if (dialog && !dialog.classList.contains('hidden')) return;
            if (document.body.classList.contains('cbe-modal-open')) return;

            const target = event.target;
            const onPage = target === document.body || target === document.documentElement;
            const inEditor = this.root.contains(target);
            if (!inEditor && !onPage) return;

            const mod = event.ctrlKey || event.metaKey;
            const key = (event.key || '').toLowerCase();

            if (mod && !event.altKey && (key === 'z' || key === 'y')) {
                // Dentro de un campo de texto manda el deshacer nativo del navegador.
                if (isTextField(target)) return;
                const wantsRedo = key === 'y' || event.shiftKey;
                const available = wantsRedo ? this.redoStack.length : this.undoStack.length;
                if (!available) return;
                event.preventDefault();
                if (wantsRedo) this.redo();
                else this.undo();
                return;
            }

            if (!event.altKey || !event.shiftKey || mod) return;
            const block = this.selectedBlock;
            if (!block || !this.blocks.includes(block)) return;

            if (event.key === 'ArrowUp' || event.key === 'ArrowDown') {
                event.preventDefault();
                this.moveBlock(block, event.key === 'ArrowUp' ? -1 : 1, { keepFocus: true });
            } else if (event.code === 'KeyD') {
                event.preventDefault();
                this.duplicateBlock(block);
            } else if (event.key === 'Delete' || event.key === 'Backspace') {
                event.preventDefault();
                this.requestRemoveBlock(block);
            }
        }

        changeType(block, newType, overrides = {}) {
            if (!TYPE_LABEL[newType]) return;
            if (block.type === newType && !overrides.level) return;

            this.checkpoint();
            const wasSelected = this.selectedBlock === block;
            const oldData = this.readBlock(block);
            const newData = this.convertData(oldData, newType);
            if (overrides.level) newData.level = Number(overrides.level) === 3 ? 3 : 2;
            const index = this.blocks.indexOf(block);
            const newBlock = this.createBlock(newType, newData);

            block.el.replaceWith(newBlock.el);
            if (index >= 0) this.blocks[index] = newBlock;
            if (wasSelected) {
                this.selectedBlock = newBlock;
                newBlock.el.classList.add('is-selected');
            }
            this.refreshIndices();
            this.sync();
        }

        convertData(oldData, newType) {
            const richText = oldData.text
                || (Array.isArray(oldData.items) ? oldData.items.join('<br>') : '')
                || oldData.code
                || '';
            const plain = plainTextFromHtml(richText) || oldData.alt || '';

            switch (newType) {
                case 'paragraph':
                    return { type: newType, text: richText };
                case 'heading':
                    return {
                        type: newType,
                        level: oldData.level === 3 ? 3 : 2,
                        text: plainTextFromHtml(richText)
                    };
                case 'ordered-list':
                case 'bullet-list':
                    return {
                        type: newType,
                        items: Array.isArray(oldData.items) && oldData.items.length
                            ? oldData.items
                            : [richText || '']
                    };
                case 'quote':
                    return {
                        type: newType,
                        text: richText,
                        attribution: oldData.attribution || null
                    };
                case 'callout':
                    return {
                        type: newType,
                        variant: CALLOUT_VARIANTS.includes(oldData.variant) ? oldData.variant : 'info',
                        title: oldData.title || null,
                        text: richText
                    };
                case 'image':
                    return {
                        type: newType,
                        imageId: oldData.imageId || null,
                        url: oldData.url || null,
                        alt: oldData.alt || plain,
                        caption: oldData.caption || null,
                        credit: oldData.credit || null,
                        width: oldData.width || null,
                        height: oldData.height || null
                    };
                case 'document':
                    return {
                        type: newType,
                        documentId: oldData.documentId || null,
                        title: oldData.title || null,
                        description: oldData.description || null
                    };
                case 'table':
                    return Array.isArray(oldData.headers) && oldData.headers.length
                        ? {
                            type: newType,
                            headers: oldData.headers,
                            rows: oldData.rows || [],
                            caption: oldData.caption || null
                        }
                        : {
                            type: newType,
                            headers: ['Columna 1', 'Columna 2', 'Columna 3'],
                            rows: [['', '', '']],
                            caption: null
                        };
                case 'code':
                    return {
                        type: newType,
                        code: oldData.code || plain,
                        language: oldData.language || null
                    };
                case 'divider':
                    return { type: newType };
                default:
                    return defaultsFor(newType);
            }
        }

        readBlock(block) {
            const card = block.el;
            const type = block.type;
            const richText = selector =>
                sanitizeInline(card.querySelector(selector)?.innerHTML || '');
            const inputValue = selector =>
                (card.querySelector(selector)?.value || '').trim();

            switch (type) {
                case 'heading':
                    return {
                        type,
                        level: Number(inputValue('[data-field="level"]')) === 3 ? 3 : 2,
                        text: inputValue('[data-field="text"]')
                    };
                case 'ordered-list':
                case 'bullet-list':
                    return {
                        type,
                        items: Array.from(card.querySelectorAll('[data-field="items"] > li .cbe-rich'))
                            .map(item => sanitizeInline(item.innerHTML))
                            .filter(item => plainTextFromHtml(item).length > 0)
                    };
                case 'quote':
                    return {
                        type,
                        text: richText('[data-field="text"]'),
                        attribution: inputValue('[data-field="attribution"]') || null
                    };
                case 'callout':
                    return {
                        type,
                        variant: inputValue('[data-field="variant"]') || 'info',
                        title: inputValue('[data-field="title"]') || null,
                        text: richText('[data-field="text"]')
                    };
                case 'image':
                    return {
                        type,
                        imageId: inputValue('[data-field="imageId"]') || null,
                        url: inputValue('[data-field="url"]') || null,
                        alt: inputValue('[data-field="alt"]'),
                        caption: inputValue('[data-field="caption"]') || null,
                        credit: inputValue('[data-field="credit"]') || null,
                        width: this.optionalNumber(inputValue('[data-field="width"]')),
                        height: this.optionalNumber(inputValue('[data-field="height"]'))
                    };
                case 'document':
                    return {
                        type,
                        documentId: inputValue('[data-field="documentId"]') || null,
                        title: inputValue('[data-field="title"]') || null,
                        description: inputValue('[data-field="description"]') || null
                    };
                case 'table': {
                    const headers = Array.from(card.querySelectorAll('thead input'))
                        .map(input => input.value.trim());
                    const rows = Array.from(card.querySelectorAll('tbody tr')).map(row => {
                        const cells = Array.from(row.querySelectorAll('input'))
                            .map(input => input.value.trim());
                        while (cells.length < headers.length) cells.push('');
                        return cells.slice(0, headers.length);
                    });
                    return {
                        type,
                        headers,
                        rows,
                        caption: inputValue('[data-field="caption"]') || null
                    };
                }
                case 'code':
                    return {
                        type,
                        code: inputValue('[data-field="code"]'),
                        language: inputValue('[data-field="language"]') || null
                    };
                case 'divider':
                    return { type };
                default:
                    return { type: 'paragraph', text: richText('[data-field="text"]') };
            }
        }

        optionalNumber(value) {
            if (!value) return null;
            const parsed = Number.parseInt(value, 10);
            return Number.isFinite(parsed) && parsed > 0 ? parsed : null;
        }

        normaliseData(type, data) {
            const base = defaultsFor(type);
            const merged = Object.assign(base, data || {});

            if (type === 'heading') {
                merged.level = Number(merged.level) === 3 ? 3 : 2;
                merged.text = String(merged.text || '');
            } else if (type === 'ordered-list' || type === 'bullet-list') {
                merged.items = Array.isArray(merged.items) && merged.items.length
                    ? merged.items.slice(0, this.maxListItems).map(item => String(item ?? ''))
                    : [''];
            } else if (type === 'callout') {
                merged.variant = CALLOUT_VARIANTS.includes(merged.variant) ? merged.variant : 'info';
                merged.title = merged.title || null;
                merged.text = String(merged.text || '');
            } else if (type === 'image') {
                merged.imageId = merged.imageId || null;
                merged.url = merged.url || null;
                merged.alt = String(merged.alt || '');
                merged.caption = merged.caption || null;
                merged.credit = merged.credit || null;
                merged.width = Number.isFinite(Number(merged.width)) ? Number(merged.width) : null;
                merged.height = Number.isFinite(Number(merged.height)) ? Number(merged.height) : null;
            } else if (type === 'document') {
                merged.documentId = merged.documentId || null;
                merged.title = merged.title || null;
                merged.description = merged.description || null;
            } else if (type === 'table') {
                merged.headers = Array.isArray(merged.headers) && merged.headers.length
                    ? merged.headers.slice(0, this.maxTableColumns).map(value => String(value ?? ''))
                    : ['Columna 1'];
                merged.rows = Array.isArray(merged.rows)
                    ? merged.rows.slice(0, Math.max(0, this.maxTableRows - 1)).map(row => {
                        const cells = Array.isArray(row) ? row.map(value => String(value ?? '')) : [];
                        while (cells.length < merged.headers.length) cells.push('');
                        return cells.slice(0, merged.headers.length);
                    })
                    : [];
                if (merged.rows.length === 0 && merged.headers.length > 0) {
                    merged.rows = [merged.headers.map(() => '')];
                }
                merged.caption = merged.caption || null;
            } else if (type === 'code') {
                merged.code = String(merged.code || '');
                merged.language = merged.language || null;
            } else if (type === 'paragraph') {
                merged.text = String(merged.text || '');
            } else if (type === 'quote') {
                merged.text = String(merged.text || '');
                merged.attribution = merged.attribution || null;
            }

            return merged;
        }

        refreshIndices() {
            this.blocks.forEach((block, index) => {
                block.el.dataset.index = String(index);
            });
        }

        focusFirstField(card) {
            const field = card.querySelector(
                'input:not([type="hidden"]):not([type="file"]), textarea, [contenteditable="true"]');
            field?.focus();
        }

        sync() {
            if (!this.input) return;
            this.input.value = JSON.stringify(this.blocks.map(block => this.readBlock(block)));
            if (this.initialized) this.dirty = true;
        }

        isPreviewUrl(value) {
            return this.isAllowedImageUrl(value);
        }

        isAllowedImageUrl(value) {
            const url = String(value || '').trim();
            if (!url || url.length > this.maxUrlLength) return false;
            if (url.startsWith('//') || url.includes('\\')) return false;
            if (url.startsWith('/')) return true;

            try {
                const parsed = new URL(url);
                if (parsed.protocol !== 'https:') return false;
                if (parsed.username || parsed.password) return false;
                return this.allowedImageHosts.includes(parsed.hostname.toLowerCase());
            } catch {
                return false;
            }
        }

        notify(message) {
            if (!this.status) return;
            this.status.textContent = message;
            clearTimeout(this.noticeTimer);
            this.noticeTimer = setTimeout(() => {
                this.status.textContent = '';
            }, 4500);
        }

        openMediaLibrary(callback) {
            if (typeof window.openMediaLibraryModalForInline === 'function') {
                window.openMediaLibraryModalForInline(callback);
                return;
            }

            this.showFallbackMediaLibrary(callback);
        }

        async showFallbackMediaLibrary(callback) {
            const previousFocus = document.activeElement;
            const overlay = element('div', 'cbe-media-overlay');
            overlay.innerHTML = `
                <div class="cbe-media-dialog" role="dialog" aria-modal="true" aria-labelledby="cbeMediaTitle">
                    <div class="cbe-media-header">
                        <h3 id="cbeMediaTitle">Biblioteca de imágenes</h3>
                        <button type="button" class="cbe-icon-btn" data-media-close aria-label="Cerrar">×</button>
                    </div>
                    <div class="cbe-media-search">
                        <input type="search" class="cbe-input" data-media-search placeholder="Buscar por nombre..." />
                    </div>
                    <div class="cbe-media-grid" data-media-grid></div>
                    <div class="cbe-media-footer">
                        <span class="cbe-media-status" data-media-status>Selecciona una imagen.</span>
                        <button type="button" class="cbe-btn cbe-btn-muted" data-media-cancel>Cancelar</button>
                        <button type="button" class="cbe-btn cbe-btn-primary" data-media-confirm disabled>Insertar</button>
                    </div>
                </div>
            `;
            document.body.appendChild(overlay);
            document.body.classList.add('cbe-modal-open');

            const grid = overlay.querySelector('[data-media-grid]');
            const search = overlay.querySelector('[data-media-search]');
            const confirm = overlay.querySelector('[data-media-confirm]');
            const status = overlay.querySelector('[data-media-status]');
            let images = [];
            let selected = null;

            const close = () => {
                overlay.remove();
                document.body.classList.remove('cbe-modal-open');
                previousFocus?.focus?.();
            };

            const render = () => {
                const term = (search.value || '').trim().toLowerCase();
                const filtered = images.filter(image => {
                    if (!term) return true;
                    return (image.fileName || '').toLowerCase().includes(term)
                        || (image.alt || '').toLowerCase().includes(term);
                });

                grid.innerHTML = '';
                if (filtered.length === 0) {
                    grid.innerHTML = '<p class="cbe-media-empty">No hay imágenes disponibles.</p>';
                    return;
                }

                filtered.forEach(image => {
                    const card = element('button', 'cbe-media-card');
                    card.type = 'button';
                    card.setAttribute('aria-pressed', 'false');
                    card.innerHTML = `
                        <span class="cbe-media-thumb"><img src="${escapeHtml(image.thumbnailUrl || image.url || '')}" alt="${escapeHtml(image.alt || image.fileName || '')}" loading="lazy" decoding="async" /></span>
                        <span class="cbe-media-name">${escapeHtml(image.fileName || 'Imagen')}</span>
                    `;
                    card.addEventListener('click', () => {
                        selected = image;
                        confirm.disabled = false;
                        status.textContent = image.fileName || 'Imagen seleccionada';
                        grid.querySelectorAll('[aria-pressed="true"]').forEach(item => {
                            item.setAttribute('aria-pressed', 'false');
                            item.classList.remove('is-selected');
                        });
                        card.setAttribute('aria-pressed', 'true');
                        card.classList.add('is-selected');
                    });
                    grid.appendChild(card);
                });
            };

            overlay.querySelectorAll('[data-media-close], [data-media-cancel]')
                .forEach(button => button.addEventListener('click', close));
            overlay.addEventListener('click', event => {
                if (event.target === overlay) close();
            });
            overlay.addEventListener('keydown', event => {
                if (event.key === 'Escape') close();
            });
            search.addEventListener('input', render);
            search.focus();
            confirm.addEventListener('click', () => {
                if (!selected) return;
                callback(selected);
                close();
            });

            try {
                const response = await fetch(
                    `/admin/articulos/imagenes-disponibles?currentArticleId=${encodeURIComponent(this.articleId)}`);
                const data = await response.json();
                images = Array.isArray(data) ? data : [];
            } catch (error) {
                console.warn('No se pudo cargar la biblioteca de imágenes', error);
                status.textContent = 'No se pudo cargar la biblioteca.';
            }

            render();
        }
    }

    document.addEventListener('DOMContentLoaded', () => {
        document.querySelectorAll('[data-content-blocks-editor]').forEach(root => {
            const inputId = root.dataset.inputId || 'BlocksJsonInput';
            const input = document.getElementById(inputId);
            if (!input) return;

            const editor = new ContentBlocksEditor(root, input);
            editor.init();
            window.contentBlocksEditor = editor;
        });
    });
})();
