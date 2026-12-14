## 1. Servidores locales

- [x] 1.1 `ArticleFormValidator.IsLocalHost(Uri)` con pruebas: `localhost`, `*.localhost`, `127.x`, `0.0.0.0`,
  `::1`, y casos negativos (IP pública, dominio parecido como `localhost.example.com`).
- [x] 1.2 `IsInternalLink` devuelve verdadero para un servidor local; pruebas de `InternalLinkGraph` que
  resuelven `http://localhost:5034/articulos/x` al artículo `x`.

## 2. Normalización al guardar

- [x] 2.1 `LinkNormalizer` en `Application/Services/` (HTML en línea y URL sueltas), con pruebas de los
  escenarios de la especificación.
- [x] 2.2 `ContentSecurityOptions` recibe la dirección pública desde `Site:BaseUrl`; sin ella, solo se
  normalizan los servidores locales.
- [x] 2.3 `ContentBodySanitizer` aplica el normalizador al HTML en línea y, antes de crear el `SafeUrl`, a las
  URL de `cta` y `quote`. Pruebas en `tests/ContenidoBloques.Tests`.

## 3. Panel SEO

- [x] 3.1 `SeoContent` expone los enlaces locales y los externos a la portada de un dominio.
- [x] 3.2 Reglas `link-local` (error) y `link-source-root` (informativo) en `SeoRules` y en la lista de tipos,
  con pruebas.
- [x] 3.3 `content_health` y el panel muestran los avisos nuevos; `link-source-root` no cuenta como
  pendiente.

## 4. Automatización

- [x] 4.1 `ArticleAutomationService` quita los internos desconocidos con `RemoveUnknownInternalLinks` antes
  de validar y guardar, y lo anota en el detalle de la corrida. Pruebas en `tests/ArticleAutomation.Tests`.
- [x] 4.2 Prueba del caso que se queda sin enlaces: activa el reintento correctivo.

## 5. Cierre

- [x] 5.1 `docs/operacion/panel-seo.md` con los dos avisos nuevos.
- [x] 5.2 Compilación en Release y suite completa en verde; instantáneas sin cambios.
- [ ] 5.3 Tras desplegar, `content_health` muestra `link-local` en
  `cuanto-pagan-por-kwh-de-excedentes-segun-la-comercializadora` (si no se ha corregido antes en el admin).
