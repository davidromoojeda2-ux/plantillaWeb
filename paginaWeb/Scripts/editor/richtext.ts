// Texto con formato: el subconjunto de HTML que acepta el servidor (ContentBodySanitizer).
const ALLOWED_TAGS = new Set(['strong', 'b', 'em', 'i', 'u', 's', 'mark', 'a', 'code', 'br']);
const DANGEROUS_TAGS = new Set(['script', 'style', 'iframe', 'object', 'embed', 'svg', 'math', 'template', 'noscript']);
const LINK_SCHEMES = new Set(['http:', 'https:', 'mailto:']);

export function plainText(html: string): string {
  // Los saltos de línea y cierres de bloque separan palabras: sin esto, «contacto<br>Titular»
  // acaba como «contactoTitular» al convertir un párrafo en encabezado.
  const text = html
    .replace(/<\s*br\s*\/?>/gi, ' ')
    .replace(/<\s*\/\s*(p|div|li|h[1-6]|blockquote)\s*>/gi, ' ');
  // En un documento aparte, donde un `onerror` no se ejecuta ni una imagen se pide.
  const { body } = new DOMParser().parseFromString(`<body>${text}</body>`, 'text/html');
  return (body.textContent ?? '').replace(/ /g, ' ').replace(/\s+/g, ' ').trim();
}

export function isSafeHref(value: string): boolean {
  const href = value.trim();
  if (!href || href.startsWith('//') || href.includes('\\')) return false;
  if (href.startsWith('/') || href.startsWith('#')) return true;

  try {
    const url = new URL(href, window.location.origin);
    return LINK_SCHEMES.has(url.protocol) && !url.username && !url.password;
  } catch {
    return false;
  }
}

/** Pone la dirección; los enlaces externos se abren en otra pestaña. */
export function setLink(anchor: Element, href: string): void {
  anchor.setAttribute('href', href);
  if (/^https?:/i.test(href)) {
    anchor.setAttribute('target', '_blank');
    anchor.setAttribute('rel', 'noopener noreferrer');
  } else {
    anchor.removeAttribute('target');
    anchor.removeAttribute('rel');
  }
}

/**
 * Deja solo el formato que acepta el servidor. No sustituye a su saneado: evita insertar
 * código activo mientras se edita o se pega.
 */
export function sanitizeInline(html: string): string {
  if (!html.trim()) return '';
  const { body } = new DOMParser().parseFromString(`<body>${html}</body>`, 'text/html');
  cleanChildren(body);
  return body.innerHTML;
}

function cleanChildren(parent: Element): void {
  for (const node of [...parent.childNodes]) {
    if (node.nodeType === Node.TEXT_NODE) continue;
    if (!(node instanceof Element) || DANGEROUS_TAGS.has(node.tagName.toLowerCase())) {
      node.remove();
      continue;
    }

    cleanChildren(node);
    const tag = node.tagName.toLowerCase();
    if (!ALLOWED_TAGS.has(tag)) {
      node.replaceWith(...node.childNodes);
      continue;
    }

    const href = node.getAttribute('href') ?? '';
    for (const { name } of [...node.attributes]) {
      if (tag !== 'a' || (name !== 'href' && name !== 'title')) node.removeAttribute(name);
    }
    if (tag === 'a') {
      if (isSafeHref(href)) setLink(node, href);
      else node.removeAttribute('href');
    }
  }
}

/**
 * Destaca el término inicial de un elemento de lista con la forma «Etiqueta: descripción».
 * Solo se ve al editar: el saneado quita el span al guardar.
 */
export function decorateListLead(rich: HTMLElement): void {
  const first = rich.firstChild;
  if (rich.querySelector('.cbe-list-lead') || first?.nodeType !== Node.TEXT_NODE) return;

  const text = first.textContent ?? '';
  const colon = text.indexOf(':');
  const lead = text.slice(0, Math.max(0, colon));
  if (lead.length > 80 || !/\p{L}/u.test(lead) || /https?|www\./i.test(lead)) return;

  const span = document.createElement('span');
  span.className = 'cbe-list-lead';
  span.textContent = text.slice(0, colon + 1);
  first.textContent = text.slice(colon + 1);
  rich.insertBefore(span, first);
}
