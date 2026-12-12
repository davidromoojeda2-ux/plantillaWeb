# Design

## Context

Todo el JSON-LD sale de `paginaWeb/Seo/StructuredDataBuilder.cs`, una clase estática y pura: recibe la dirección base y los DTO, y devuelve diccionarios. Las vistas los pintan con el tag helper `<json-ld>`. El layout añade `Organization` y `WebSite` en todas las páginas (`SiteStructuredDataViewComponent`). Cada vista añade los suyos: `NewsArticle` (más `BreadcrumbList` y `FAQPage`), `ProfilePage`, `CollectionPage` o `WebPage` (con `AboutPage` y `ContactPage`). Cada página tiene varios bloques `<script>` independientes, no un único `@graph`.

`tests/Seo.Tests/StructuredDataBuilderTests.cs` prueba el builder, y las instantáneas de `Web.IntegrationTests` vigilan el HTML final.

## Goals / Non-Goals

**Goals:**
- Que las entidades repetidas (organización, sitio, autor) se reconozcan como una sola entre bloques y entre páginas.
- Cambiar solo el builder: ni las vistas ni sus parámetros.

**Non-Goals:**
- Fundir los bloques en un único `@graph` por página.
- Tocar los tipos, las URL o los datos de origen.

## Decisions

### `@id` con fragmento sobre la URL canónica

`{base}/#organization`, `{base}/#website` y `{url del autor}#autor`. Es la convención que siguen Yoast y Rank Math, y la que entienden Google y los rastreadores de los buscadores con IA. El fragmento distingue la entidad de la página que la describe: la URL del autor, sin fragmento, ya es el `url` de la persona y el de su `ProfilePage`.

*Alternativa descartada*: identificadores opacos (`urn:uuid:…`). No aportan nada y no se pueden deducir desde otra página.

### Conservar las copias completas y añadir el `@id`

El `publisher` sigue llevando nombre, URL y logotipo, además del `@id`. Google admite referencias `@id` entre bloques de la misma página, pero otros consumidores leen cada bloque por separado. Repetir los datos no cuesta nada y evita que un lector que no resuelve referencias pierda el logotipo del editor.

*Alternativa descartada*: `publisher: {"@id": …}` a secas. El HTML queda más corto, pero se apoya en que todos los lectores resuelvan referencias.

### Varios bloques en lugar de un `@graph`

Mantener los `<script>` actuales hace que el diff de las instantáneas sea pequeño y fácil de revisar: solo propiedades nuevas. El `@id` ya consigue el enlace que daría el `@graph`.

### `@id` del autor solo con página pública

Sin `PublicPath` no hay una URL estable que identifique al autor. Inventar una crearía entidades que cambian si luego se le crea la página.

## Risks / Trade-offs

- [Un `@id` mal formado (doble barra, falta de fragmento) duplicaría entidades en vez de unirlas] → Se construye con `SitemapDocumentBuilder.ToAbsoluteUrl` y lo prueban `StructuredDataBuilderTests` con la dirección base con y sin barra final.
- [Cambiar la `PublicPath` de un autor cambia su `@id`] → Es lo esperado: la redirección 301 del autor lleva a la URL nueva y Google recalcula la entidad. Se documenta en la guía de autores.
- [Las instantáneas cambian en varias páginas] → Es el cambio intencionado. El PR enumera las páginas y muestra el diff de un bloque de cada tipo.

## Migration Plan

Despliegue normal, sin datos que migrar. Para volver atrás basta con revertir el commit: las propiedades nuevas son aditivas. Tras desplegar, se pasa la prueba de resultados enriquecidos de Google sobre un artículo, un autor y una categoría, y se vigila el informe «Mejoras» de Search Console durante una semana.
