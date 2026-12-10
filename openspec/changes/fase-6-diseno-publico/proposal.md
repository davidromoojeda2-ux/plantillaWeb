# Proposal

## Why

Fase 6 del plan (`docs/plan-refactorizacion-proyecto-actual.md`, secciones 4.3 y 8 y fila 6 de la sección 14). La persona la adelanta el 10 de diciembre de 2026 con las decisiones de la tabla del diseño.

- La paleta está repetida en unos 600 códigos de color repartidos por vistas, estilos y scripts (P10, P11): cambiar el azul exige tocar 60 archivos.
- La portada, la categoría y el artículo no siguen el prototipo validado de `docs/prototipos/rediseno-vistas/`.
- No hay sitio previsto para los anuncios: cuando la fase 4 los active moverían el contenido (CLS).

## What Changes

**Este cambio modifica a propósito el HTML público visible.** No cambian las URL, canonical, JSON-LD, Consent Mode, GTM, AdSense ni `ads.txt`; una prueba compara esos bloques de las instantáneas.

- **Tokens de color**: la paleta de la maqueta (`#003566`, `#004F99`, `#001933`, `#000E24`, `#FFC300`, `#FFD500`, tintes `#E5F3FF` y `#CCE6FF`) vive solo en `@theme`. Vistas, estilos y scripts usan los nombres. El admin hereda los colores; sus pantallas no se rediseñan (fase 7).
- **Portada**: se mantienen el hero y la cabecera. «Lo último» (una destacada y cuatro en rejilla), «Más leídos», «Guías esenciales» (artículos destacados) y «Explora por temas» con el número de artículos. Desaparecen el texto persuasivo con estadísticas y el mosaico de categorías, que elegía imágenes al azar y usaba fotos de Unsplash.
- **Categoría y Publicaciones**: encabezado «Publicaciones» con el total, tarjetas nuevas, paginación nueva y «Más leídos» de la categoría. Una búsqueda sin resultados propone los artículos más leídos.
- **Artículo**: cabecera alineada a la izquierda, fecha de actualización, columna de lectura con índice y hueco de anuncio a la derecha, anterior y siguiente sin tarjetas duplicadas, «Sigue leyendo» y comentarios.
- **Pie**: fondo azul noche, columnas Secciones, El proyecto y Legal, «Únete a la comunidad» y «Configurar cookies».
- **Huecos de anuncio** (`AdSlot`): reservan su alto en portada, categoría, publicaciones y artículo. Se ven en desarrollo; en producción no se pintan hasta que la fase 4 tenga unidades reales, para no publicar cajas vacías.
- **Accesibilidad**: enlace «Saltar al contenido», un solo `<main>` por página, contraste AA y foco visible sobre fondos claros y amarillos.
- **Rendimiento**: menos variantes de Merriweather; la portada deja de cargar `stats-count.js`.

## Capabilities

### New Capabilities

- `public-design-tokens`: paleta única en los tokens y sin códigos de marca sueltos.
- `public-page-layouts`: estructura de portada, listados, artículo y pie.
- `public-ad-slots`: huecos de anuncio con espacio reservado.

### Modified Capabilities

<!-- Ninguna especificación vigente cubre estos comportamientos. -->

## Impact

- **Fuera de alcance**: calculadora solar, su enlace y sus paneles (esperan a que alguien revise las cifras); pantallas del admin (fase 7); gestor de anuncios y unidades reales (fase 4); orden «Más leídos» en el listado (cambiaría las URL).
- **Trabajo en paralelo**: `openspec/changes/paginas-fijas-en-bd` elimina `Contacto.cshtml` y `QuienesSomos.cshtml` y cambia el admin de Secciones. Este cambio no toca esos archivos. Sus instantáneas cambian por la cabecera y el pie: quien se integre segundo las regenera.

### Lista cerrada de archivos

**Nuevos**
- `paginaWeb/PublicSite/AdSlots.cs`, `paginaWeb/ViewComponents/AdSlotViewComponent.cs`, `paginaWeb/Views/Shared/Components/AdSlot/Default.cshtml`
- `paginaWeb/Styles/components/public-pages.css`
- `paginaWeb/Views/Shared/Partials/_MostRead.cshtml`, `paginaWeb/Views/Shared/Partials/_SectionHeader.cshtml`
- `tests/Architecture.Tests/ColoresDeMarcaTests.cs`, `tests/Web.IntegrationTests/RedisenoPublicoTests.cs`

**Modificados**
- `paginaWeb/Styles/**`, `paginaWeb/wwwroot/css/tailwind.css`, `paginaWeb/wwwroot/css/admin.css`, `paginaWeb/wwwroot/js/{article,app-dialogs,document-manager}.js`
- Solo colores: `paginaWeb/Areas/Admin/Views/**` (menos Secciones), `paginaWeb/Components/Admin/**`, `paginaWeb/Helpers/EnergyIllustrations.cs`, `paginaWeb/Views/Home/{Info,Privacy}.cshtml`, `paginaWeb/Views/DevComponentes/Index.cshtml` y el resto de parciales públicos
- `paginaWeb/Views/Home/{Index,Articulo}.cshtml`, `paginaWeb/Views/Category/Categoria.cshtml`, `paginaWeb/Views/Publicaciones/Index.cshtml`, `paginaWeb/Views/Shared/_Layout.cshtml`, `paginaWeb/Views/Shared/Components/SiteFooter/Default.cshtml`, `paginaWeb/Views/Shared/Partials/**`
- `paginaWeb/ViewComponents/SiteFooterViewComponent.cs`, `paginaWeb/Program.cs` (una línea), `paginaWeb/appsettings.Development.json`
- `paginaWeb/Controllers/HomeController.cs` (solo la acción `Index`), `paginaWeb/Models/**` de portada, categoría y publicaciones
- `Application/PublicSite/{HomePage,CategoryPage,PublicationsPage,IPublicContentReader,PublicContentReader}.cs`, `Application/Services/{ArticleService,CategoryService}.cs`, `Application/Interfaces/RepositoryInterfaces.cs`, `Infrastructure/Repositories/ArticleRepository.cs`
- Pruebas afectadas e instantáneas
- `docs/plan-refactorizacion-proyecto-actual.md`, `docs/adr/ADR-005-componentes-de-vista-y-tokens.md`

**Eliminados**: `Partials/Home/_CategoryBentoCard.cshtml`, `Views/Home/Partials/_EntryCardContent.cshtml`, `wwwroot/js/stats-count.js`, `wwwroot/css/{home,site}.css` (sin uso) y los estilos que dejan de usarse.
