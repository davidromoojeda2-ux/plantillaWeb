# Proposal

## Why

El JSON-LD de cada página describe bien la página, pero sus entidades están sueltas. La organización aparece dos veces por página (como `Organization` y como `publisher` del artículo) sin decir que es la misma. El autor de un artículo y la entidad de su página de autor tampoco están enlazados. Sin un identificador común, Google y los buscadores con IA tienen que adivinar que «unautonomo» y cada autor son una sola entidad. Eso debilita las señales de autoría y confianza (E-E-A-T) que más pesan en un portal de divulgación sobre energía y dinero.

La auditoría del 12-12-2026, hecha con la skill `schema-markup` de SearchFit SEO sobre `StructuredDataBuilder`, no encontró errores de validación. La mejora con más efecto y menos riesgo es enlazar las entidades con `@id`.

## What Changes

- **Identificadores estables.** `Organization` lleva `@id` `{base}/#organization` y `WebSite` lleva `{base}/#website`. Cada autor con página pública lleva `@id` `{url del autor}#autor`, en los artículos y en su `ProfilePage`.
- **Referencias en lugar de copias sueltas.** El `publisher` del artículo conserva nombre, URL y logotipo y añade el `@id` de la organización. `WebSite` declara `publisher` con ese `@id`. Un artículo sin autor con nombre usa la organización, también con su `@id`.
- **Pertenencia al sitio.** `NewsArticle`, `ProfilePage`, `CollectionPage` y `WebPage` (y sus variantes `AboutPage` y `ContactPage`) añaden `isPartOf` con el `@id` del sitio.
- **Limpieza.** Se corrige el comentario de `BuildOrganization`, que dice que el logotipo es SVG cuando es `logo.png`.

No cambian las URL, la etiqueta canonical, los tipos de cada página, Consent Mode, GTM, AdSense ni `ads.txt`. El JSON-LD solo gana propiedades: no se quita ninguna. Las instantáneas HTML cambiarán en los bloques `application/ld+json`; el cambio es intencionado y se explica en el PR.

## Capabilities

### New Capabilities

- `structured-data`: el JSON-LD de las páginas públicas, con sus entidades enlazadas por identificadores estables.

### Modified Capabilities

Ninguna.

## Impact

- **Fuera de alcance**: cambiar `NewsArticle` por `Article` o `BlogPosting` (exigiría distinguir noticia de guía en el dominio); `WebApplication` para la calculadora (Google pide valoraciones o reseñas para ese tipo y Search Console marcaría avisos); quitar el `SearchAction` (Google retiró el cuadro de búsqueda en 2024, pero la marca sigue siendo válida); `HowTo` (Google lo retiró en 2023); imágenes en varias proporciones; datos nuevos de autor (`knowsAbout`, `alumniOf`).
- **Archivos**: `paginaWeb/Seo/StructuredDataBuilder.cs`, `tests/Seo.Tests/StructuredDataBuilderTests.cs` y las instantáneas `tests/Web.IntegrationTests/Instantaneas/*.verified.html` que contienen JSON-LD, y las guías `docs/operacion/panel-seo.md` y `docs/operacion/autores.md`. Las vistas no cambian: siguen llamando a los mismos métodos.
- **Riesgo**: bajo. Las propiedades nuevas son válidas en schema.org. Antes de fusionar se valida con el validador de schema.org (tarea 4.3); la prueba de resultados enriquecidos de Google se pasa sobre el sitio desplegado (`design.md`, «Migration Plan»).
