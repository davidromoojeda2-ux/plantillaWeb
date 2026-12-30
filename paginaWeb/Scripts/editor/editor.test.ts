import { afterEach, beforeEach, describe, expect, test, vi } from 'vitest';
import {
  EVERY_TYPE, SAMPLE, answer, blockAction, button, field, menu, open, press, settle, snackbar, status, write
} from './testing.ts';

const ALT_SHIFT = { altKey: true, shiftKey: true };
const paragraph = (text: string) => ({ type: 'paragraph', text });

beforeEach(() => {
  document.execCommand = vi.fn(() => true);
  Element.prototype.scrollIntoView = vi.fn();
  vi.stubGlobal('fetch', vi.fn(async () => new Response('[]')));
});

afterEach(() => {
  delete window.appConfirm;
  delete window.openMediaLibraryModalForInline;
  delete window.openDocumentPicker;
  vi.unstubAllGlobals();
  vi.restoreAllMocks();
});

describe('contrato con el servidor', () => {
  test('abrir todos los tipos de bloque y guardar no cambia nada', () => {
    const screen = open(EVERY_TYPE, { articleBlocks: 'true' });
    expect(screen.saved()).toEqual(EVERY_TYPE);
    expect(screen.saved().map((block) => Object.keys(block)[0])).toEqual(EVERY_TYPE.map(() => 'type'));
  });

  test('un cuerpo vacío empieza con un párrafo', () => {
    expect(open('').saved()).toEqual([paragraph('')]);
  });

  test('un JSON roto avisa y empieza con un párrafo', () => {
    vi.spyOn(console, 'warn').mockImplementation(() => {});
    const screen = open('{roto');
    expect(screen.saved()).toEqual([paragraph('')]);
    expect(status(screen)).toContain('no es un JSON válido');
  });

  test('un JSON que no es una lista avisa', () => {
    expect(status(open('{}'))).toContain('no es una lista de bloques');
  });

  test('escribir se guarda al momento', () => {
    const screen = open([paragraph('a'), { type: 'heading', level: 2, text: 'b' }]);
    write(field(screen.card(0), 'text'), 'hola');
    write(field(screen.card(1), 'text'), 'Título');
    expect(screen.saved()).toEqual([paragraph('hola'), { type: 'heading', level: 2, text: 'Título' }]);
  });
});

describe('texto seguro', () => {
  test.each([
    ['a<script>alert(1)</script>b', 'ab'],
    ['<p onclick="x()">hola</p>', 'hola'],
    ['<strong style="color:red" onclick="x()">n</strong>', '<strong>n</strong>'],
    ['<a href="javascript:x()">n</a>', '<a>n</a>'],
    ['<a href="//otro.com">n</a>', '<a>n</a>'],
    ['<a href="/guia" onclick="x()">n</a>', '<a href="/guia">n</a>'],
    ['<a href="https://idae.es">n</a>', '<a href="https://idae.es" target="_blank" rel="noopener noreferrer">n</a>'],
    ['<!-- nota -->x<br>y', 'x<br>y']
  ])('%s', (html, expected) => {
    const screen = open([paragraph(html)]);
    expect(screen.saved()).toEqual([paragraph(expected)]);
    expect(field(screen.card(0), 'text').innerHTML).toBe(expected);
  });

  test('pegar HTML limpia el formato', () => {
    const screen = open([paragraph('')]);
    const event = Object.assign(new Event('paste', { bubbles: true, cancelable: true }), {
      clipboardData: { getData: (type: string) => (type === 'text/html' ? '<h1>T</h1><style>p{}</style>' : 'T') }
    });
    field(screen.card(0), 'text').dispatchEvent(event);
    expect(document.execCommand).toHaveBeenCalledWith('insertHTML', false, 'T');
    expect(event.defaultPrevented).toBe(true);
  });
});

describe('insertar', () => {
  test('desde la barra, tras el bloque seleccionado', () => {
    const screen = open([paragraph('a'), paragraph('b')]);
    screen.card(0).dispatchEvent(new Event('pointerdown', { bubbles: true }));
    button(screen.root, 'Añadir bloque').click();
    button(menu(), 'Encabezado H3').click();
    expect(screen.saved()).toEqual([paragraph('a'), { type: 'heading', level: 3, text: '' }, paragraph('b')]);
    expect(menu()).toBeNull();
    expect(screen.card(1).classList.contains('is-selected')).toBe(true);
  });

  test('Documento y Anuncio solo se ofrecen en los artículos', () => {
    const labels = () => [...menu().querySelectorAll('.cbe-inserter-label')].map((item) => item.textContent);
    button(open([]).root, 'Añadir bloque').click();
    expect(labels()).not.toContain('Documento');
    expect(labels()).not.toContain('Anuncio');
    expect(labels()).toHaveLength(14);
    button(open([], { articleBlocks: 'true' }).root, 'Añadir bloque').click();
    expect(labels()).toContain('Documento');
    expect(labels()).toContain('Anuncio');
  });

  test('un bloque nuevo llega vacío', () => {
    const screen = open([paragraph('a')], { articleBlocks: 'true' });
    button(screen.root, 'Añadir bloque').click();
    button(menu(), 'Documento').click();
    expect(screen.saved()[1]).toEqual({ type: 'document', documentId: null, title: null, description: null });
    button(screen.root, 'Añadir bloque').click();
    button(menu(), 'Tabla').click();
    expect(screen.saved()[2]).toEqual({
      type: 'table', headers: ['Columna 1', 'Columna 2', 'Columna 3'], rows: [['', '', '']], caption: null
    });
  });

  test('el buscador ignora las tildes', () => {
    button(open([]).root, 'Añadir bloque').click();
    const search = menu().querySelector('input')!;
    write(search, 'parrafo');
    const visible = [...menu().querySelectorAll<HTMLElement>('.cbe-inserter-option')].filter((item) => !item.hidden);
    expect(visible.map((item) => item.querySelector('.cbe-inserter-label')!.textContent)).toContain('Párrafo');
    expect(visible).toHaveLength(1);
    write(search, 'zzz');
    expect(menu().querySelector<HTMLElement>('.cbe-inserter-empty')!.hidden).toBe(false);
  });

  test('«/» en un párrafo vacío lo sustituye', () => {
    const screen = open([paragraph('a'), paragraph('')]);
    press(field(screen.card(1), 'text'), '/');
    const search = menu().querySelector('input')!;
    write(search, 'separador');
    press(search, 'Enter');
    expect(screen.saved()).toEqual([paragraph('a'), { type: 'divider' }]);
  });

  test('«/» en un párrafo con texto se escribe', () => {
    const screen = open([paragraph('a')]);
    expect(press(field(screen.card(0), 'text'), '/').defaultPrevented).toBe(false);
    expect(menu()).toBeNull();
  });

  test('Escape cierra el menú', () => {
    button(open([]).root, 'Añadir bloque').click();
    press(document.body, 'Escape');
    expect(menu()).toBeNull();
  });

  test('no pasa del máximo de bloques', () => {
    const screen = open([paragraph('a'), paragraph('b')], { maxBlocks: '2' });
    expect(button(screen.root, 'Añadir bloque').disabled).toBe(true);
    expect(screen.root.querySelector('.cbe-toolbar-counter')!.textContent).toBe('2 / 2 bloques');
    button(screen.card(0), 'Insertar bloque después').click();
    button(menu(), 'Cita').click();
    expect(screen.saved()).toHaveLength(2);
    expect(status(screen)).toContain('no puede superar los 2 bloques');
  });
});

describe('hueco de experiencia', () => {
  const GAP = /^\[EXPERIENCIA PENDIENTE: [^\]]+\]$/;

  test('se añade tras el bloque seleccionado y se puede deshacer', () => {
    const screen = open([paragraph('a'), paragraph('b')], { articleBlocks: 'true' });
    screen.card(0).dispatchEvent(new Event('pointerdown', { bubbles: true }));
    button(screen.root, 'Añadir hueco de experiencia').click();
    const saved = screen.saved();
    expect(saved).toHaveLength(3);
    expect(saved[1]!.type).toBe('paragraph');
    expect(saved[1]!.text).toMatch(GAP);
    button(screen.root, 'Deshacer').click();
    expect(screen.saved()).toEqual([paragraph('a'), paragraph('b')]);
  });

  test('sin bloque seleccionado va al final', () => {
    const screen = open([paragraph('a')], { articleBlocks: 'true' });
    button(screen.root, 'Añadir hueco de experiencia').click();
    expect(screen.saved()[1]!.text).toMatch(GAP);
  });

  test('no se ofrece en las páginas informativas', () => {
    expect(() => button(open([paragraph('a')]).root, 'Añadir hueco de experiencia')).toThrow();
  });

  test('con el máximo de bloques no se puede', () => {
    const screen = open([paragraph('a')], { articleBlocks: 'true', maxBlocks: '1' });
    expect(button(screen.root, 'Añadir hueco de experiencia').disabled).toBe(true);
  });
});

describe('quitar, mover y duplicar', () => {
  test('quitar un bloque con contenido pregunta, y se puede deshacer y rehacer', async () => {
    const dialog = answer(true);
    const screen = open([paragraph('Hola <strong>tú</strong>'), paragraph('b')]);
    await blockAction(screen.card(0), 'Eliminar bloque');
    expect(dialog.mock.calls[0]![0]).toContain('«Párrafo»: “Hola tú”');
    expect(screen.saved()).toEqual([paragraph('b')]);
    button(snackbar(), 'Deshacer').click();
    expect(screen.saved()).toEqual([paragraph('Hola <strong>tú</strong>'), paragraph('b')]);
    button(snackbar(), 'Rehacer').click();
    expect(screen.saved()).toEqual([paragraph('b')]);
  });

  test('si no se confirma, no se quita', async () => {
    answer(false);
    const screen = open([paragraph('a')]);
    await blockAction(screen.card(0), 'Eliminar bloque');
    expect(screen.saved()).toEqual([paragraph('a')]);
  });

  test('un bloque vacío se quita sin preguntar y siempre queda un párrafo', async () => {
    const dialog = answer(true);
    const screen = open([SAMPLE.divider]);
    await blockAction(screen.card(0), 'Eliminar bloque');
    expect(dialog).not.toHaveBeenCalled();
    expect(screen.saved()).toEqual([paragraph('')]);
  });

  test('mover con el teclado se detiene en los extremos', () => {
    const screen = open([paragraph('a'), paragraph('b')]);
    const text = field(screen.card(1), 'text');
    text.dispatchEvent(new FocusEvent('focusin', { bubbles: true }));
    press(text, 'ArrowUp', ALT_SHIFT);
    expect(screen.saved()).toEqual([paragraph('b'), paragraph('a')]);
    press(text, 'ArrowUp', ALT_SHIFT);
    expect(screen.saved()).toEqual([paragraph('b'), paragraph('a')]);
    expect(screen.cards().map((card) => card.dataset.index)).toEqual(['0', '1']);
  });

  test('duplicar', async () => {
    const screen = open([SAMPLE.table, paragraph('b')]);
    await blockAction(screen.card(0), 'Duplicar bloque');
    expect(screen.saved()).toEqual([SAMPLE.table, SAMPLE.table, paragraph('b')]);
  });

  test('arrastrar un bloque tras otro', () => {
    const screen = open([paragraph('a'), paragraph('b'), paragraph('c')]);
    screen.card(0).querySelector('.cbe-drag-handle')!.dispatchEvent(new Event('dragstart', { bubbles: true }));
    screen.card(2).dispatchEvent(
      Object.assign(new Event('drop', { bubbles: true, cancelable: true }), { clientY: 10 }));
    expect(screen.saved()).toEqual([paragraph('b'), paragraph('c'), paragraph('a')]);
  });

  test('Ctrl+Z deshace fuera de un campo; dentro manda el navegador', async () => {
    const screen = open([paragraph(''), paragraph('b')]);
    await blockAction(screen.card(0), 'Eliminar bloque');
    const text = field(screen.card(0), 'text');
    expect(press(text, 'z', { ctrlKey: true }).defaultPrevented).toBe(false);
    const canvas = screen.root.querySelector<HTMLElement>('[data-cbe-canvas]')!;
    press(canvas, 'z', { ctrlKey: true });
    expect(screen.saved()).toEqual([paragraph(''), paragraph('b')]);
    press(canvas, 'y', { ctrlKey: true });
    expect(screen.saved()).toEqual([paragraph('b')]);
  });

  test('escribir tras deshacer descarta lo que se podía rehacer', async () => {
    const screen = open([paragraph(''), paragraph('b')]);
    await blockAction(screen.card(0), 'Eliminar bloque');
    button(screen.root, 'Deshacer').click();
    expect(button(screen.root, 'Rehacer').disabled).toBe(false);
    write(field(screen.card(0), 'text'), 'x');
    expect(button(screen.root, 'Rehacer').disabled).toBe(true);
  });
});

describe('convertir', () => {
  test.each([
    ['párrafo a encabezado', paragraph('a<br>b <em>c</em>'), 'Encabezado H3', { type: 'heading', level: 3, text: 'a b c' }],
    ['párrafo a lista', paragraph('a'), 'Lista con viñetas', { type: 'bullet-list', items: ['a'] }],
    ['lista a párrafo', { type: 'bullet-list', items: ['a', 'b'] }, 'Párrafo', paragraph('a<br>b')],
    ['lista a numerada', { type: 'bullet-list', items: ['a', 'b'] }, 'Lista numerada', { type: 'ordered-list', items: ['a', 'b'] }],
    ['callout a cita', { type: 'callout', variant: 'tip', title: 'T', text: 'x' }, 'Cita', { type: 'quote', text: 'x', attribution: null, sourceUrl: null }],
    ['código a párrafo', { type: 'code', code: 'x', language: null }, 'Párrafo', paragraph('x')],
    ['párrafo a código', paragraph('<em>x</em>'), 'Código', { type: 'code', code: 'x', language: null }],
    ['nivel del encabezado', { type: 'heading', level: 2, text: 'x' }, 'Encabezado H3', { type: 'heading', level: 3, text: 'x' }]
  ])('%s, sin preguntar', async (_name, from, option, expected) => {
    const dialog = answer(true);
    const screen = open([from]);
    await blockAction(screen.card(0), option);
    expect(screen.saved()).toEqual([expected]);
    expect(dialog).not.toHaveBeenCalled();
  });

  test.each([
    [SAMPLE.table, 'Párrafo', 'sus filas y columnas'],
    [SAMPLE.image, 'Cita', 'la imagen y sus datos'],
    [SAMPLE.document, 'Párrafo', 'el documento adjunto'],
    [SAMPLE.paragraph, 'Separador', 'todo su contenido'],
    [SAMPLE.paragraph, 'Vídeo de YouTube', 'todo su contenido'],
    [SAMPLE.faq, 'Párrafo', 'las preguntas y sus respuestas'],
    [SAMPLE.cta, 'Párrafo', 'el botón y su enlace']
  ])('avisa de lo que se pierde (%#)', async (from, option, lost) => {
    const dialog = answer(false);
    const screen = open([from]);
    await blockAction(screen.card(0), option);
    expect(dialog.mock.calls[0]![0]).toContain(lost);
    expect(screen.saved()).toEqual([from]);
  });
});

describe('listas', () => {
  test('añadir, vaciar y respetar el máximo', async () => {
    const screen = open([{ type: 'bullet-list', items: ['a'] }], { maxListItems: '2' });
    button(screen.card(0), 'Añadir elemento').click();
    write([...screen.card(0).querySelectorAll<HTMLElement>('.cbe-rich')][1]!, 'b');
    expect(screen.saved()).toEqual([{ type: 'bullet-list', items: ['a', 'b'] }]);
    button(screen.card(0), 'Añadir elemento').click();
    expect(status(screen)).toContain('no puede superar los 2 elementos');

    answer(true);
    button(screen.card(0), 'Quitar último').click();
    await settle();
    button(screen.card(0), 'Quitar último').click();
    await settle();
    expect(screen.saved()).toEqual([{ type: 'bullet-list', items: [] }]);
    expect(screen.card(0).querySelectorAll('li')).toHaveLength(1);
  });

  test('la etiqueta inicial se destaca solo al editar', () => {
    const screen = open([{ type: 'bullet-list', items: ['Coste: 100 €'] }]);
    expect(screen.card(0).querySelector('.cbe-list-lead')!.textContent).toBe('Coste:');
    expect(screen.saved()).toEqual([{ type: 'bullet-list', items: ['Coste: 100 €'] }]);
  });
});

describe('preguntas frecuentes', () => {
  const question = (name: string) => ({ question: name, answer: `Respuesta ${name}` });

  test('añadir, escribir y quitar preguntas', async () => {
    const screen = open([{ type: 'faq', questions: [question('a')] }]);
    button(screen.card(0), 'Añadir pregunta').click();
    expect(screen.saved()).toEqual([{ type: 'faq', questions: [question('a')] }]);

    const items = screen.card(0).querySelectorAll<HTMLElement>('.cbe-faq-item');
    write(field(items[1]!, 'question'), 'b');
    write(field(items[1]!, 'answer'), 'Respuesta b');
    expect(screen.saved()).toEqual([{ type: 'faq', questions: [question('a'), question('b')] }]);

    const dialog = answer(true);
    button(items[0]!, 'Eliminar pregunta').click();
    await settle();
    expect(dialog).toHaveBeenCalledOnce();
    expect(screen.saved()).toEqual([{ type: 'faq', questions: [question('b')] }]);
    button(snackbar(), 'Deshacer').click();
    expect(screen.saved()).toEqual([{ type: 'faq', questions: [question('a'), question('b')] }]);
  });

  test('respeta el máximo', () => {
    const screen = open([{ type: 'faq', questions: [question('a'), question('b')] }], { maxListItems: '2' });
    button(screen.card(0), 'Añadir pregunta').click();
    expect(screen.card(0).querySelectorAll('.cbe-faq-item')).toHaveLength(2);
    expect(status(screen)).toContain('2 preguntas');
  });

  test('un párrafo pasa a ser la respuesta', async () => {
    const screen = open([paragraph('Unos <strong>25 años</strong>')]);
    await blockAction(screen.card(0), 'Preguntas frecuentes');
    expect(screen.saved()).toEqual([{ type: 'faq', questions: [{ question: '', answer: 'Unos <strong>25 años</strong>' }] }]);
  });
});

describe('tablas', () => {
  const table = { type: 'table', headers: ['A'], rows: [['1']], caption: null };

  test('añadir y quitar filas y columnas', async () => {
    const dialog = answer(true);
    const screen = open([table]);
    const click = async (text: string) => {
      button(screen.card(0), text).click();
      await settle();
    };
    await click('+ Fila');
    await click('+ Columna');
    expect(screen.saved()).toEqual([{ ...table, headers: ['A', ''], rows: [['1', ''], ['', '']] }]);
    await click('− Fila');
    await click('− Columna');
    expect(dialog).not.toHaveBeenCalled();
    expect(screen.saved()).toEqual([table]);
    await click('− Fila');
    expect(dialog).toHaveBeenCalledOnce();
    await click('− Columna');
    expect(status(screen)).toContain('al menos una columna');
  });

  test('respeta los máximos', () => {
    const screen = open([table], { maxTableRows: '2', maxTableColumns: '1' });
    button(screen.card(0), '+ Fila').click();
    expect(status(screen)).toContain('2 filas incluida la cabecera');
    button(screen.card(0), '+ Columna').click();
    expect(status(screen)).toContain('1 columnas');
    expect(screen.saved()).toEqual([table]);
  });

  test('completa las filas cortas', () => {
    expect(open([{ type: 'table', headers: ['A', 'B'], rows: [['1']] }]).saved()).toEqual([
      { type: 'table', headers: ['A', 'B'], rows: [['1', '']], caption: null }
    ]);
  });
});

describe('imágenes', () => {
  const empty = { type: 'image', imageId: null, url: null, alt: '', caption: null, credit: null, width: null, height: null };
  const error = (card: HTMLElement) => card.querySelector('.cbe-error')!.textContent ?? '';
  const pickFile = async (card: HTMLElement) => {
    const file = field(card, 'file');
    Object.defineProperty(file, 'files', { value: [new File(['x'], 'n.webp')] });
    file.dispatchEvent(new Event('change'));
    await settle();
  };

  test.each([
    ['/uploads/a.webp', true],
    ['https://img.unautonomo.com/a.webp', true],
    ['https://otra.com/a.webp', false],
    ['http://img.unautonomo.com/a.webp', false],
    ['//img.unautonomo.com/a.webp', false]
  ])('%s: permitida %s', (url, allowed) => {
    const screen = open([empty]);
    write(field(screen.card(0), 'url'), url);
    expect(error(screen.card(0)).includes('host permitido')).toBe(!allowed);
    expect(screen.card(0).querySelector('.cbe-image-preview')!.classList.contains('has-image')).toBe(allowed);
  });

  test('elegir de la biblioteca rellena los datos y respeta el texto alternativo escrito', () => {
    window.openMediaLibraryModalForInline = (callback) =>
      callback({ id: 'i9', url: '/uploads/b.webp', alt: 'De la biblioteca', width: 10, height: 20 });
    const screen = open([empty]);
    write(field(screen.card(0), 'alt'), 'Mío');
    button(screen.card(0), 'Biblioteca').click();
    expect(screen.saved()).toEqual([{ ...empty, imageId: 'i9', url: '/uploads/b.webp', alt: 'Mío', width: 10, height: 20 }]);
    expect(error(screen.card(0))).toBe('');
    write(field(screen.card(0), 'url'), '/uploads/c.webp');
    expect(screen.saved()[0]).toMatchObject({ imageId: null, url: '/uploads/c.webp' });
    button(screen.card(0), 'Limpiar').click();
    expect(screen.saved()).toEqual([{ ...empty, alt: 'Mío' }]);
  });

  test('cambiar la imagen por otra no arrastra el texto alternativo de la anterior', () => {
    const picks = [{ id: 'i9', url: '/uploads/b.webp', alt: 'Placas' }, { id: 'i10', url: '/uploads/c.webp', alt: null }];
    window.openMediaLibraryModalForInline = (callback) => callback(picks.shift() as never);
    const screen = open([empty]);
    button(screen.card(0), 'Biblioteca').click();
    expect(screen.saved()[0]).toMatchObject({ imageId: 'i9', alt: 'Placas' });
    button(screen.card(0), 'Biblioteca').click();
    expect(screen.saved()[0]).toMatchObject({ imageId: 'i10', alt: '' });
  });

  test('volver a elegir la misma imagen respeta el texto alternativo escrito', () => {
    window.openMediaLibraryModalForInline = (callback) => callback({ id: 'i9', url: '/uploads/b.webp', alt: 'De la biblioteca' } as never);
    const screen = open([{ ...empty, imageId: 'i9', url: '/uploads/b.webp', alt: 'Mío' }]);
    button(screen.card(0), 'Biblioteca').click();
    expect(screen.saved()[0]).toMatchObject({ imageId: 'i9', alt: 'Mío' });
  });

  test('subir envía el archivo con la ficha antifalsificación y deja vacío el texto alternativo que no llega', async () => {
    const screen = open([empty]);
    const request = vi.fn(async (_url: string, _init: RequestInit) =>
      new Response(JSON.stringify({ id: 'i2', url: '/uploads/n.webp', alt: '', width: 1, height: 2 })));
    vi.stubGlobal('fetch', request);
    await pickFile(screen.card(0));
    const [url, init] = request.mock.calls[0]!;
    expect(url).toBe('/admin/subir');
    expect(init.headers).toEqual({ RequestVerificationToken: 'ficha' });
    expect((init.body as FormData).get('articleId')).toBe('a1');
    expect(screen.saved()[0]).toMatchObject({ imageId: 'i2', url: '/uploads/n.webp', alt: '' });
    expect((field(screen.card(0), 'alt') as HTMLInputElement).value).toBe('');
    expect(button(screen.card(0), 'Subir').disabled).toBe(false);
  });

  test('un fallo al subir muestra el motivo', async () => {
    const screen = open([empty]);
    vi.stubGlobal('fetch', vi.fn(async () => new Response('{"error":"Pesa demasiado"}', { status: 400 })));
    await pickFile(screen.card(0));
    expect(status(screen)).toBe('Pesa demasiado');
    expect(screen.saved()).toEqual([empty]);
  });

  test('sin selector de imágenes avisa en vez de abrir otra biblioteca', () => {
    const screen = open([empty]);
    button(screen.card(0), 'Biblioteca').click();
    expect(status(screen)).toBe('El selector de imágenes no está disponible.');
    expect(screen.saved()).toEqual([empty]);
  });
});

describe('documentos', () => {
  const doc = { type: 'document', documentId: 'd1', title: null, description: null };
  const name = (card: HTMLElement) => card.querySelector('[data-document-name]')!.textContent;

  test('muestra el nombre del catálogo y avisa si ya no existe', async () => {
    vi.stubGlobal('fetch', vi.fn(async () =>
      new Response('[{"id":"d1","displayName":"Guía","extension":".pdf","sizeLabel":"2 MB"}]')));
    const screen = open([doc, { ...doc, documentId: 'd2' }], { articleBlocks: 'true' });
    await settle();
    expect(name(screen.card(0))).toBe('Guía');
    expect(screen.card(0).querySelector('[data-document-meta]')!.textContent).toBe('PDF · 2 MB');
    expect(name(screen.card(1))).toBe('Documento no disponible');
  });

  test('elegir y quitar', () => {
    window.openDocumentPicker = (callback) => callback({ id: 'd3', displayName: 'Otra', extension: '.docx' });
    const screen = open([{ ...doc, documentId: null }], { articleBlocks: 'true' });
    button(screen.card(0), 'Elegir documento').click();
    expect(name(screen.card(0))).toBe('Otra');
    expect(screen.saved()).toEqual([{ ...doc, documentId: 'd3' }]);
    button(screen.card(0), 'Quitar').click();
    expect(screen.saved()).toEqual([{ ...doc, documentId: null }]);
  });
});

describe('lo que usa el formulario de artículo', () => {
  test('la corrección con IA sustituye el cuerpo y se puede deshacer', () => {
    const screen = open([paragraph('viejo')]);
    screen.editor.replaceBlocks([paragraph('nuevo'), { type: 'desconocido' }, SAMPLE.heading]);
    expect(screen.saved()).toEqual([paragraph('nuevo'), SAMPLE.heading]);
    button(snackbar(), 'Deshacer').click();
    expect(screen.saved()).toEqual([paragraph('viejo')]);
  });

  test('marca los bloques observados hasta que se editan', () => {
    const screen = open([paragraph('a'), paragraph('b')]);
    screen.editor.markIssues([
      { severity: 'warning', message: 'Corto', blockIndexes: [1] },
      { severity: 'error', message: 'Enlace roto', blockIndexes: [1, 7] },
      { severity: 'error', message: 'General' }
    ]);
    expect(screen.card(0).className).not.toContain('has-issue');
    expect(screen.card(1).classList.contains('has-issue-error')).toBe(true);
    const notes = [...screen.card(1).querySelectorAll('.cbe-block-issue li')].map((item) => item.textContent);
    expect(notes).toEqual(['Corto', 'Enlace roto']);
    write(field(screen.card(1), 'text'), 'b más largo');
    expect(screen.card(1).querySelector('.cbe-block-issue')).toBeNull();
    screen.editor.markIssues([{ severity: 'error', message: 'x', blockIndexes: [0] }]);
    screen.editor.clearIssueMarks();
    expect(screen.root.querySelector('.cbe-block-issue')).toBeNull();
  });

  test('lleva a un bloque y dice si no existe', () => {
    const screen = open([paragraph('a'), paragraph('b')]);
    expect(screen.editor.focusBlock(1)).toBe(true);
    expect(screen.card(1).classList.contains('is-selected')).toBe(true);
    expect(screen.editor.focusBlock(9)).toBe(false);
  });
});
