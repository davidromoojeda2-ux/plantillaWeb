# Design

## Reglas (`Application/Seo/`)

- `SeoRules.Check(SeoContent content, DateTime now)` devuelve `IReadOnlyList<SeoIssue>`. Función pura, sin base de datos. `SeoIssue(string Code, SeoSeverity Severity, string Message, string? Field)`; `Field` usa los identificadores que ya entiende el formulario (`titleInput`, `Summary`, `slugInput`, `categorySelect`, `coverImageUrlInput`, `contentBlocksEditor`).
- `SeoContent` describe lo que se va a publicar, venga de la entidad o del formulario: título, resumen, dirección, bloques, si hay portada, si la portada tiene texto alternativo, categoría, palabras, fecha de actualización, enlaces internos que salen, que llegan (si se conocen) y rotos.
- Umbrales públicos en un solo sitio. Los de `content_health` no cambian: título de 65, resumen de 70 a 160, 300 palabras y 12 meses. Códigos nuevos: título demasiado corto (menos de 20), el sufijo « - unautonomo» no cabe (informativo; se mide en píxeles con `SearchSnippet.Title`, como la vista previa), portada sin texto alternativo, sin enlaces internos, ningún artículo lo enlaza y enlace interno a un artículo que no existe.
- Gravedades: `Error` (enlace interno roto, sin resumen), `Aviso` e `Info`.
- `GetContentHealthHandler` usa las reglas y conserva su forma y sus textos. `SitePageAuditor` no cambia: mide el HTML servido.

## Enlaces internos

- Una ruta del sitio nunca se lee con `Uri.TryCreate(…, Absolute)`: en Linux da `file://`. Todo el código usa `WebUri.TryCreateAbsolute` (`Domain/ValueObjects`) y una prueba sobre el código fuente lo vigila.
- Los enlaces relativos se resuelven desde `/articulos/{slug}`, como el navegador. Los slugs se comparan sin ignorar mayúsculas, porque la ruta pública no lo hace.
- `InternalLinkGraph` (puro): con los artículos publicados y las redirecciones calcula enlaces que salen, que llegan y rotos. Reutiliza `ArticleFormValidator.ExtractLinks` e `IsInternalLink`.
- `InternalLinkSuggestions` (puro): puntúa por coincidencia de palabras del título y etiquetas, y por categoría; excluye el propio artículo, los ya enlazados y los no publicados. Cada sugerencia lleva su motivo. Sin coincidencias no rellena con los más recientes: no serían sugerencias.
- `GetInternalLinkCandidatesAsync` conserva su comportamiento para la IA y admite excluir el propio artículo.

## Consultas

- `GetSeoOverviewQuery`: `ArticlesEditAll`. Una sola carga de publicados y una de imágenes; el filtro y la página se resuelven en la pantalla.
- `ReviewArticleSeoQuery(string? ArticleId, ArticleSeoDraft Draft)`: lo que hay en pantalla, sin guardar. Exige sesión y, con `ArticleId`, poder editar ese artículo. Devuelve avisos, sugerencias, palabras y enlaces internos.
- El resumen de salud de Inicio es el componente `DashboardSeoHealth`, que usa `GetSeoOverviewQuery` (`ArticlesEditAll`) y solo escucha los cambios de artículos. `GetDashboardQuery` ya no lo calcula: un comentario nuevo no recalcula el SEO.

## Pantallas

- `SeoOverview` en `/admin/seo`, en el menú con `ArticlesEditAll`.
- `GooglePreview(Title, Description, Url, FallbackDescription)`: compone el título como `_Head.cshtml` (con `SiteBrand.Name`), recorta como Google (unos 600 px en el título y 160 caracteres en la descripción) y avisa si la descripción será la genérica. Si no se le pasa `FallbackDescription`, dice que la página saldría sin descripción (lo que publica hoy un artículo sin resumen).
- `ArticleSeoPanel`: `[Parameter] Func<Task<ArticleSeoDraft?>> GetDraft`, `[Parameter] string? ArticleId`, `[Parameter] EventCallback<SeoIssue> OnGoToIssue`, y `Title`, `Summary` y `Slug` para la vista previa en vivo. No depende del formulario.

## Fecha de actualización

- Destacar usa una actualización dirigida (`SetFeaturedAsync`) que no toca `UpdatedAt` ni reemplaza el documento, así que tampoco pierde lecturas.
