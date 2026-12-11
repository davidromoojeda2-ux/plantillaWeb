# Proposal

## Why

La maqueta de la categoría tiene un selector «Ordenar» y, en móvil, una fila de filtros. La fase 6 (D8) descartó el selector porque crearía URL nuevas. La persona pide las dos cosas el 11 de diciembre de 2026, también en Publicaciones, junto con dos ajustes del pie.

## What Changes

**Cambia a propósito el HTML público.**

- **Categoría**: una barra de filtros bajo el hero, en todos los tamaños de pantalla, sustituye al panel «Especialidades y subcategorías». Ofrece «Todas» y las subcategorías; si la categoría no tiene, las categorías principales.
- **Publicaciones**: la misma barra filtra por categoría principal sin salir de la página.
- **Las dos**: selector «Ordenar por» («Más recientes» y «Más leídos») si hay más de un artículo.
- **Pie, en todas las páginas**: «Quiénes somos» y «Contacto» pasan de la columna «El proyecto» a debajo de la descripción del sitio, y la descripción queda en una frase: «Noticias y guías de energía solar, baterías y autoconsumo».

## Decisiones

- **URL**: el orden va en `?orden=mas-leidos` y el filtro de Publicaciones en `?categoria={slug}`. Las direcciones de siempre no cambian. Un valor desconocido se ignora.
- **SEO**: la canonical y el JSON-LD no incluyen ni el orden ni el filtro. Publicaciones filtrada repite la página de la categoría, así que lleva `noindex, follow` y no publica `CollectionPage`, igual que la búsqueda.
- **Búsqueda**: ordena por relevancia, así que no muestra filtros ni orden.
- **Caché de salida**: los listados varían también por `categoria` y `orden`.
- **Destacado de la categoría**: el hero muestra el primer artículo del orden elegido; la rejilla sigue con el segundo.
- **Sin JavaScript**: los filtros son enlaces y el orden tiene un botón «Aplicar».

No cambian Consent Mode, GTM, AdSense ni `ads.txt`.

## Capabilities

### New Capabilities

- `listing-filters-and-order`: filtros y orden de los listados públicos.
- `site-footer-layout`: contenido del bloque de marca del pie.

## Impact

- **Código**: consultas de categoría y publicaciones, repositorio de artículos, caché de salida, paginación, vistas, `site.js` y estilos. Se borran los del panel lateral.
- **Instantáneas**: cambian todas por el pie; categoría y publicaciones, además, por la barra.
- **Fuera de alcance**: filtrar u ordenar la búsqueda y la página de autor.
