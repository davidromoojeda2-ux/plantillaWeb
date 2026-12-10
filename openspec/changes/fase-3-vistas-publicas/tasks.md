# Tasks

## 1. Lector público y consultas de página

- [x] 1.1 `IPublicContentReader` y `PublicContentReader` con el marco del sitio memorizado por petición.
- [x] 1.2 Consultas de portada, artículo, categoría, publicaciones, página informativa y marco del sitio con pruebas unitarias.
- [x] 1.3 Comando de envío de comentarios con pruebas.
- [x] 1.4 `AddPublicSite()` compatible con el registro de la fase 2.

## 2. Controladores finos

- [x] 2.1 `HomeController`, `CategoryController` y `PublicacionesController` solo con casos de uso.
- [x] 2.2 Modelos de vista del artículo y de la página informativa en lugar de `ViewBag`.
- [x] 2.3 `NavbarViewComponent` con la consulta del marco del sitio.

## 3. Componentes y vistas sin `@inject`

- [x] 3.1 Contexto de petición (URL base y correo) con filtro de resultado; fuera `IConfiguration` de `_ViewImports`.
- [x] 3.2 Tag Helpers `<json-ld>` y `<safe-html>`; los 5 parciales de bloques sin saneador inyectado.
- [x] 3.3 `_Layout` dividido en `_Head`, `_ConsentTags`, `_AdSenseTag`, `_WhatsAppFloat`, `_CookieConsent` y los View Components `SiteFooter` y `SiteStructuredData`.
- [x] 3.4 `Articulo`, `Info`, `Contacto`, `QuienesSomos`, `Categoria` y `Publicaciones` sin `@inject` ni `ViewBag`.

## 4. Caché de salida

- [x] 4.1 Política `PaginaPublica` con etiquetas y `UseOutputCache()`.
- [x] 4.2 Invalidación desde el bus de cambios del CMS.
- [x] 4.3 Pruebas de integración (cacheada, sin caché en el artículo, invalidación) y vaciado en `ResetViewCountsAsync`.

## 5. Catálogo y reglas

- [x] 5.1 Catálogo `/dev/componentes` solo en desarrollo, con prueba de 404 fuera de desarrollo.
- [x] 5.2 Regla de arquitectura de vistas públicas y controladores de páginas.

## 6. Verificación

- [x] 6.1 Compilación en Release sin errores y pruebas en verde con las instantáneas sin cambios.
- [x] 6.2 ADR-005 y plan actualizados (fase 3 hecha).
