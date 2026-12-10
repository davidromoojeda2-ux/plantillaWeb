# ADR-005 Taxonomía de componentes de vista y tokens de diseño en Tailwind

| Estado | Aceptada |
|---|---|
| Fecha | 2026-12-09 |
| Referencias | Plan actual, sección 4 |

## Contexto
Las vistas inyectan servicios (`_Layout`, `Articulo`), hay vistas de más de 300 líneas y ≈ 370 clases con colores hexadecimales escritos a mano.

## Opciones
| Opción | A favor | En contra | Costo / riesgo |
|---|---|---|---|
| View Components + Tag Helpers + partials con reglas claras, tokens en `@theme` | Nativo de ASP.NET Core; sin cambiar de tecnología | Disciplina para mantener las reglas | Bajo |
| Pasar el sitio público a Blazor | Un solo modelo de componentes | Peor para SEO y rendimiento en páginas de contenido | Alto |
| Dejarlo como está | Nada que hacer | Deuda creciente | Medio |

## Decisión
View Component si la pieza tiene datos propios, Tag Helper si es marcado con lógica, partial si es solo marcado; las vistas no inyectan servicios. Colores, tipografías y radios como tokens del `@theme` de Tailwind v4.

## Consecuencias
- Las instantáneas HTML protegen el resultado durante la migración.
- Catálogo de componentes en `/dev/componentes` (solo desarrollo).

## Aplicación (fase 3, `fase-3-vistas-publicas`)
- Las vistas públicas no usan `@inject`, tampoco `IConfiguration`: la URL base y el correo de contacto llegan en un `SiteRequestContext` que pone un filtro de resultado en `ViewData`. Lo vigila `tests/Architecture.Tests/VistasPublicasTests.cs`, sin línea base.
- Los View Components y los controladores de páginas solo llaman a casos de uso (`GetSiteChromeQuery` y las consultas de página), nunca a servicios.
- Tag Helpers `<json-ld>` y `<safe-html>`. Dentro de un bloque de código Razor (`@if { }`) se sigue usando `@JsonLd.Render(...)`, porque una etiqueta añadiría su indentación y su salto de línea al HTML.
- Los tokens de color quedan para la fase 6, junto con el rediseño de los prototipos.

## Aplicación (fase 6, `fase-6-diseno-publico`)
- La paleta vive solo en `@theme` (`paginaWeb/Styles/tailwind.css`). Vistas, estilos, componentes y scripts usan los tokens; las transparencias, `color-mix`. Lo vigila `tests/Architecture.Tests/ColoresDeMarcaTests.cs`.
- Los estilos de las páginas públicas están en `Styles/components/public-pages.css`, con una clase por componente. Las utilidades de Tailwind quedan para casos sueltos.
- `AdSlot` es un View Component porque depende de la configuración; la fase 4 le dará las unidades de anuncio.
