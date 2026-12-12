# Tasks

## 1. Organización y sitio

- [x] 1.1 Añadir en `StructuredDataBuilder` los identificadores `{base}/#organization` y `{base}/#website`, construidos con `SitemapDocumentBuilder.ToAbsoluteUrl`. Verificación: una prueba en `StructuredDataBuilderTests` con la dirección base con y sin barra final da exactamente `https://unautonomo.com/#organization` y `https://unautonomo.com/#website`.
- [x] 1.2 `BuildOrganization` añade `@id` y `BuildWebSite` añade `@id` y `publisher` con el `@id` de la organización. Se corrige el comentario sobre el logotipo SVG. Verificación: pruebas de los dos métodos con el escenario «Portada» de la especificación.

## 2. Artículo y autor

- [x] 2.1 `BuildPublisher` añade el `@id` de la organización sin quitar nombre, URL ni logotipo. `BuildAuthor` sin nombre devuelve la organización con ese `@id`. Verificación: pruebas de los escenarios «Artículo con autor» y «Artículo sin autor con nombre».
- [x] 2.2 `BuildAuthor` con `PublicPath` añade `@id` `{url del autor}#autor`, y sin ella no añade ninguno. `BuildProfilePage` reutiliza esa misma entidad. Verificación: una prueba de «Mismo autor en dos páginas» compara el `@id` de `BuildNewsArticle` y de `BuildProfilePage` para el mismo `AuthorDto`, y otra cubre «Autor sin página».

## 3. Pertenencia al sitio

- [x] 3.1 `BuildNewsArticle`, `BuildProfilePage`, `BuildCollectionPage` y `BuildWebPage` (con cualquier `type`) añaden `isPartOf` con el `@id` del sitio. Verificación: una prueba por método y una con `type: "ContactPage"`.

## 4. Instantáneas y comprobación

- [x] 4.1 Ejecutar `dotnet test paginaWeb.slnx -c Release`, revisar el diff de cada `.verified.html` y aceptarlo. Verificación: las diferencias están solo dentro de los bloques `application/ld+json` y son solo `@id`, `isPartOf` y `publisher` añadidos (escenario «Instantáneas»). Después, toda la suite en verde.
- [x] 4.2 `dotnet build paginaWeb.slnx -c Release -p:SkipTailwind=true` sin errores ni avisos nuevos. Verificación: salida del comando.
- [x] 4.3 Validar el JSON-LD de las instantáneas de artículo, autor y categoría en el validador de schema.org (validator.schema.org), pegando el HTML. Verificación: sin errores; los resultados se anotan en el PR.
  - Resultado del 12-12-2026, pegando los bloques JSON-LD de cada instantánea (no el HTML completo): 0 errores y 0 advertencias en las tres. El validador une `Organization` y `WebSite` por su `@id` a la entidad de cada página y solo muestra `NewsArticle`, `ProfilePage` y `CollectionPage` con su `BreadcrumbList`.
- [x] 4.4 Documentar en `docs/operacion/panel-seo.md` (o en la guía de autores) qué identificadores usa el JSON-LD y que cambiar la dirección de un autor cambia su `@id`. Verificación: la sección existe y la enlaza el PR.

## Workflow follow-up

- Tras desplegar: prueba de resultados enriquecidos de Google sobre un artículo, un autor y una categoría en producción, y una semana vigilando el informe «Mejoras» de Search Console.
- Archivar el cambio con `openspec-archive-change` cuando esté en `main`.
