# Proposal

## Why

Fase 3 del plan (`docs/plan-refactorizacion-proyecto-actual.md`, sección 4 y fila 3 de la sección 14), adelantada en paralelo con la fase 2 por decisión de la persona el 9 de diciembre de 2026. Solo toca el lado público.

- Los controladores públicos encadenan varios servicios por acción: `HomeController` usa 6 y `Articulo` hace 9 lecturas y pasa 15 valores por `ViewBag` (P1).
- Las vistas inyectan servicios: `_Layout` (páginas, categorías y ajustes), `Articulo` (ajustes), los 5 parciales de bloques (saneador) y `_ViewImports` (`IConfiguration`) (P8).
- `_Layout.cshtml` tiene 320 líneas que mezclan SEO, Consent Mode, GTM, AdSense, cabecera, pie, botón de WhatsApp y aviso de cookies.
- No hay caché de salida: cada visita a la portada hace 5 consultas a MongoDB (P14).

## What Changes

- **Lector público (`IPublicContentReader`)**: fachada de solo lectura con lo que necesita el sitio público. Es la costura del plan futuro (CMS como API). Se apoya en los servicios de lectura existentes sin modificar `IArticleService`.
- **Consultas de página** con `Result` (handlers de `Application/Common`, commit `4f98be2`): portada, artículo, categoría, publicaciones, página informativa y «marco del sitio» (menú, pie, perfiles sociales). El envío de comentarios pasa a un comando.
- **Controladores públicos finos**: cada acción llama a un caso de uso y solo decide entre `View`, `NotFound` o `Redirect`. Se acaba el `ViewBag` en el artículo y en las páginas informativas.
- **Componentes (ADR-005)**: View Components `Navbar` (pasa a usar la consulta), `SiteFooter` y `SiteStructuredData`; Tag Helpers `<json-ld>` y `<safe-html>`; parciales de `_Layout`: `_Head`, `_ConsentTags`, `_AdSenseTag`, `_WhatsAppFloat` y `_CookieConsent`. Los cortes siguen los prototipos de `docs/prototipos/rediseno-vistas/` (cabecera, pie, portada, categoría y artículo) para que la fase 6 pueda cambiar el diseño dentro de cada componente.
- **Fuera los `@inject`** de las vistas públicas, incluido `IConfiguration`: la URL base y el correo de contacto llegan por un contexto de petición tipado que pone un filtro de resultado.
- **Caché de salida** de la portada, categorías, publicaciones y páginas institucionales, con etiquetas que se invalidan con el bus de cambios del CMS y una caducidad corta de respaldo. El artículo no se cachea (contador de lecturas y formulario con antiforgery).
- **Catálogo de componentes** en `/dev/componentes`, solo en desarrollo.
- **Regla de arquitectura nueva** sin línea base: las vistas públicas no usan `@inject`, y los controladores de páginas y los View Components no dependen de servicios de aplicación.

## Capabilities

### New Capabilities

- `public-page-queries`: consultas de página del sitio público sobre un lector público y controladores finos.
- `public-view-components`: vistas públicas por componentes, sin servicios inyectados, con catálogo en desarrollo.
- `public-output-cache`: caché de salida de las páginas públicas con invalidación por etiquetas.

### Modified Capabilities

<!-- Ninguna especificación vigente cubre estos comportamientos. -->

## Impact

- **HTML público**: idéntico. Las instantáneas de `tests/Web.IntegrationTests/Instantaneas/` no cambian, ni las URL, canonical, JSON-LD, Consent Mode, GTM, AdSense o `ads.txt`.
- **Rendimiento**: la portada, las categorías, las publicaciones y las páginas institucionales se sirven desde memoria hasta 60 segundos o hasta que cambie un artículo o una categoría.
- **Fuera de alcance**: el rediseño de los prototipos (paleta, calculadora, menú de celular y CSS nuevo, fase 6); `<ad-slot>` y el gestor de publicidad (fase 4); `SeoController` y `DescargasController`, que no pintan vistas; cualquier archivo de la fase 2.

### Lista cerrada de archivos

Solo se pueden tocar estos archivos. Cualquier otro necesita ampliar antes esta lista.

**Nuevos**
- `Application/PublicSite/IPublicContentReader.cs`
- `Application/PublicSite/PublicContentReader.cs`
- `Application/PublicSite/PublicSiteRegistration.cs`
- `Application/PublicSite/SiteChrome.cs`
- `Application/PublicSite/HomePage.cs`
- `Application/PublicSite/ArticlePage.cs`
- `Application/PublicSite/CategoryPage.cs`
- `Application/PublicSite/PublicationsPage.cs`
- `Application/PublicSite/InfoPage.cs`
- `Application/PublicSite/SubmitComment.cs`
- `paginaWeb/PublicSite/PublicSiteRegistration.cs`
- `paginaWeb/PublicSite/PublicOutputCache.cs`
- `paginaWeb/PublicSite/OutputCacheInvalidator.cs`
- `paginaWeb/PublicSite/SiteRequestContext.cs`
- `paginaWeb/TagHelpers/JsonLdTagHelper.cs`
- `paginaWeb/TagHelpers/SafeHtmlTagHelper.cs`
- `paginaWeb/ViewComponents/SiteFooterViewComponent.cs`
- `paginaWeb/ViewComponents/SiteStructuredDataViewComponent.cs`
- `paginaWeb/Controllers/DevComponentesController.cs`
- `paginaWeb/Models/Article/ArticlePageViewModel.cs`
- `paginaWeb/Models/Info/InfoPageViewModel.cs`
- `paginaWeb/Models/PublicPageMappings.cs` (añadido al implementar: tarjetas de categoría y publicaciones)
- `paginaWeb/Models/Dev/ComponentCatalogSamples.cs`
- `paginaWeb/Views/Shared/Partials/Layout/_Head.cshtml`
- `paginaWeb/Views/Shared/Partials/Layout/_ConsentTags.cshtml`
- `paginaWeb/Views/Shared/Partials/Layout/_AdSenseTag.cshtml`
- `paginaWeb/Views/Shared/Partials/Layout/_WhatsAppFloat.cshtml`
- `paginaWeb/Views/Shared/Partials/Layout/_CookieConsent.cshtml`
- `paginaWeb/Views/Shared/Components/SiteFooter/Default.cshtml` (sustituye a `Partials/_Footer.cshtml`)
- `paginaWeb/Views/Shared/Components/SiteStructuredData/Default.cshtml`
- `paginaWeb/Views/DevComponentes/Index.cshtml`
- `tests/CasosDeUso.Tests/PaginasPublicas/*.cs`
- `tests/Web.IntegrationTests/OutputCacheTests.cs`
- `tests/Web.IntegrationTests/ComponentCatalogTests.cs`
- `tests/Architecture.Tests/VistasPublicasTests.cs`
- `openspec/changes/fase-3-vistas-publicas/**`

**Modificados**
- `paginaWeb/Program.cs` (dos líneas: `AddPublicSite()` y `UseOutputCache()`)
- `paginaWeb/Controllers/HomeController.cs`, `CategoryController.cs`, `PublicacionesController.cs`
- `paginaWeb/ViewComponents/NavbarViewComponent.cs`
- `paginaWeb/Views/_ViewImports.cshtml`
- `paginaWeb/Views/Shared/_Layout.cshtml`
- `paginaWeb/Views/Shared/Partials/_Footer.cshtml` (se elimina)
- `paginaWeb/Views/Home/Articulo.cshtml`, `Info.cshtml`, `Contacto.cshtml`, `QuienesSomos.cshtml`
- `paginaWeb/Views/Category/Categoria.cshtml`, `paginaWeb/Views/Publicaciones/Index.cshtml`
- `paginaWeb/Views/Shared/Partials/ContentBlocks/_ParagraphBlock.cshtml`, `_BulletListBlock.cshtml`, `_OrderedListBlock.cshtml`, `_QuoteBlock.cshtml`, `_CalloutBlock.cshtml`
- `tests/Web.IntegrationTests/Infraestructura/SiteFactory.cs` (vaciar la caché al restaurar las lecturas)
- `docs/plan-refactorizacion-proyecto-actual.md`, `docs/adr/ADR-005-componentes-de-vista-y-tokens.md`

**Prohibidos (fase 2 en paralelo)**: `Domain/Entities/Article*`, `Domain/Events/`, `Application/Articles/`, `Application/Common/`, `Application/DependencyInjection.cs`, `Application/DTOs/ArticleResponseDto.cs`, `Application/Mappers/ArticleMapper.cs`, `Application/Services/ArticleService.cs`, `Infrastructure/**`, `paginaWeb/Areas/Admin/**`, `paginaWeb/Components/Admin/**`, `tests/Architecture.Tests/LineaBase.cs`.
