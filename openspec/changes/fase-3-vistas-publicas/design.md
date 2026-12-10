# Design

## Context

- El sitio público tiene 5 controladores; 3 pintan páginas (`Home`, `Category`, `Publicaciones`). `SeoController` (robots y sitemaps) y `DescargasController` (descarga de archivos) no pintan vistas y quedan fuera.
- La fase 2 se está haciendo a la vez en el worktree `proyecto-en-desarrollo`: modifica `Application/DependencyInjection.cs` (registra `AddUseCases`), `Program.cs`, `ArticleService` y el admin. Esta fase no toca esos archivos salvo dos líneas de `Program.cs`, en otra zona.
- Las instantáneas HTML solo normalizan saltos de línea, huellas, tokens y el año: un espacio de más rompe la prueba. Cada corte del layout tiene que respetar el texto exacto.
- Los prototipos de `docs/prototipos/rediseno-vistas/` separan cabecera (`SiteHeader`), pie (`SiteFooter`), portada, categoría y artículo, con versiones de celular. Esos son los límites de los componentes.

## Goals / Non-Goals

**Goals**: controladores finos sobre consultas de página; lector público; sin `@inject` en vistas públicas; layout dividido; caché de salida con etiquetas; catálogo de componentes; regla de arquitectura que lo vigile.

**Non-Goals**: cambiar el HTML o los estilos (fase 6), `<ad-slot>` y publicidad configurable (fase 4), migrar `SeoController` y `DescargasController`, eventos de dominio (fase 2).

## Decisions

### D1. Lector público en `Application/PublicSite`
`IPublicContentReader` es el puerto y `PublicContentReader` su implementación actual, que delega en los servicios de lectura (`IArticleService`, `ICategoryService`, `ICommentService`, `IPageService`, `IImageService`, `IDocumentService`, `ISiteSettingsService`, `IMenuService`). Solo expone lecturas de contenido publicado y `RegisterArticleViewAsync`. Cuando llegue el CMS como API, otra implementación lo sustituye sin tocar consultas ni vistas. Alternativa descartada: añadir métodos a `IArticleService` (archivo de la fase 2).

### D2. Consultas de página que devuelven datos, no modelos de vista
Cada handler devuelve un registro de datos (`ArticlePageData`, `HomePageData`…) con DTOs de aplicación. El controlador lo convierte en el modelo de vista con las fábricas existentes (`HomePageViewModelFactory`) o con un constructor sencillo, porque la conversión usa `Url.Action` y modelos de `paginaWeb`. Así `Application` sigue sin ASP.NET.

### D3. Registro compatible con la fase 2
`AddPublicSite()` (en `paginaWeb`) registra el lector y, si nadie lo ha hecho ya, llama a `AddUseCases(...)`. La comprobación mira si ya existe el handler de la portada: cuando se integre la fase 2, que registra los casos de uso en `AddApplication()`, no hay doble registro.

Al integrar la fase 3 en `proyecto-en-desarrollo` (con la fase 2 ya dentro) se quitó esa comprobación: `AddApplication()` registra `IPublicContentReader` y todos los casos de uso, y `Application/PublicSite/PublicSiteRegistration.cs` desaparece. Así el worker, que solo llama a `AddApplication()`, valida su contenedor completo.

### D4. Contexto de petición en lugar de `IConfiguration` en las vistas
Un filtro de resultado global (`SiteRequestContextFilter`) pone en `ViewData` un `SiteRequestContext` con la URL base (`SiteUrl.Resolve`) y el correo de contacto. Las vistas lo leen con `ViewData.Site()`. Alternativa descartada: buscar el servicio desde la vista (`RequestServices`), que es un `@inject` escondido.

### D5. Taxonomía aplicada (ADR-005)
- View Components (tienen datos): `Navbar` (marco del sitio), `SiteFooter` (secciones, páginas y perfiles), `SiteStructuredData` (Organization y WebSite con los perfiles sociales).
- Tag Helpers: `<json-ld graph="...">` (misma salida que `JsonLd.Render`) y `<safe-html html="..." highlight-list-lead>` (saneado con `IHtmlSanitizer`).
- Parciales del layout: `_Head`, `_ConsentTags` (Consent Mode y GTM), `_AdSenseTag`, `_WhatsAppFloat`, `_CookieConsent`. Las secciones de Razor (`Preloads`, `Styles`, `StructuredData`, `Scripts`) siguen en el layout porque solo él puede pintarlas; por eso AdSense va en su propio parcial y no junto a GTM.
- El marco del sitio se lee una sola vez por petición: el lector guarda el resultado en su ámbito.

### D6. Caché de salida
Política `PaginaPublica`: 60 s, variación por `q` y `page`, etiquetas `publico` y, si lista artículos, `articulos`. Se aplica con `[OutputCache(PolicyName = ...)]` a portada, categoría, publicaciones, páginas informativas, quiénes somos y contacto. El artículo no se cachea: suma lecturas y lleva el token antiforgery del formulario. `OutputCacheInvalidator` (servicio en segundo plano) se suscribe a `ICmsChangeStream`: `Articles` vacía `articulos`; `Categories` vacía `publico`. Los cambios de páginas y ajustes no pasan por el bus todavía: los cubre la caducidad de 60 s hasta que la fase 2 publique esos eventos.

### D7. Regla de arquitectura nueva sin línea base
`VistasPublicasTests` comprueba que ningún `.cshtml` de `paginaWeb/Views` tiene `@inject` y que `HomeController`, `CategoryController`, `PublicacionesController` y los tipos de `paginaWeb.ViewComponents` no dependen de `Application.Services` ni de `Application.Interfaces`. Va en un archivo propio para no tocar `LineaBase.cs`, que la fase 2 puede editar.

### D8. Catálogo de componentes
`DevComponentesController` responde en `/dev/componentes` solo si el entorno es `Development` (404 en otro caso) y pinta tarjetas, rejilla, estado vacío, paginación, bloques de contenido, barra de compartir y ficha de autor con datos de ejemplo de `ComponentCatalogSamples`. Lleva `noindex`.

## Risks / Trade-offs

- **Espacios en blanco**: un corte mal hecho cambia el HTML. Mitigación: cortes por bloques de líneas completas, archivos sin salto final y las instantáneas como prueba. Razor descarta las líneas que solo tienen código o comentario, así que cada parcial empieza en su primera línea de marcado sin indentación. Dentro de un `@if { }` se mantiene `@JsonLd.Render(...)`: un `<json-ld>` ahí añadiría indentación y salto de línea (pasó en `Publicaciones/Index.cshtml`).
- **Contenido viejo**: hasta 60 s en páginas y ajustes. Aceptado; la fase 2 lo reduce con eventos.
- **Doble registro de casos de uso** al integrar la fase 2: evitado con la comprobación de D3.
- **Pruebas que cambian datos**: `ResetViewCountsAsync` vacía también la caché de salida para que las instantáneas no lean una página guardada antes.
