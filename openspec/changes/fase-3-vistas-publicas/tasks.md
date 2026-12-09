# Tasks

## 1. Lector público y consultas de página

- [ ] 1.1 `IPublicContentReader` y `PublicContentReader` con el marco del sitio memorizado por petición.
- [ ] 1.2 Consultas de portada, artículo, categoría, publicaciones, página informativa y marco del sitio con pruebas unitarias.
- [ ] 1.3 Comando de envío de comentarios con pruebas.
- [ ] 1.4 `AddPublicSite()` compatible con el registro de la fase 2.

## 2. Controladores finos

- [ ] 2.1 `HomeController`, `CategoryController` y `PublicacionesController` solo con casos de uso.
- [ ] 2.2 Modelos de vista del artículo y de la página informativa en lugar de `ViewBag`.
- [ ] 2.3 `NavbarViewComponent` con la consulta del marco del sitio.

## 3. Componentes y vistas sin `@inject`

- [ ] 3.1 Contexto de petición (URL base y correo) con filtro de resultado; fuera `IConfiguration` de `_ViewImports`.
- [ ] 3.2 Tag Helpers `<json-ld>` y `<safe-html>`; los 5 parciales de bloques sin saneador inyectado.
- [ ] 3.3 `_Layout` dividido en `_Head`, `_ConsentTags`, `_AdSenseTag`, `_WhatsAppFloat`, `_CookieConsent` y los View Components `SiteFooter` y `SiteStructuredData`.
- [ ] 3.4 `Articulo`, `Info`, `Contacto`, `QuienesSomos`, `Categoria` y `Publicaciones` sin `@inject` ni `ViewBag`.

## 4. Caché de salida

- [ ] 4.1 Política `PaginaPublica` con etiquetas y `UseOutputCache()`.
- [ ] 4.2 Invalidación desde el bus de cambios del CMS.
- [ ] 4.3 Pruebas de integración (cacheada, sin caché en el artículo, invalidación) y vaciado en `ResetViewCountsAsync`.

## 5. Catálogo y reglas

- [ ] 5.1 Catálogo `/dev/componentes` solo en desarrollo, con prueba de 404 fuera de desarrollo.
- [ ] 5.2 Regla de arquitectura de vistas públicas y controladores de páginas.

## 6. Verificación

- [ ] 6.1 Compilación en Release sin errores y pruebas en verde con las instantáneas sin cambios.
- [ ] 6.2 ADR-005 y plan actualizados (fase 3 hecha).
