## Why

La auditoría de contenido del 12/12/2026 (`docs/auditoria-seo/content-review.md` §3.9–3.11) encontró que
ninguno de los 70 artículos publicados aporta experiencia propia, y que uno presenta como reales casos sin
origen. También que 34 títulos y 43 resúmenes incumplen las reglas del propio panel SEO, que el tono es
irregular y que en 7 artículos el texto anuncia el tono («con un tono cercano») en vez de tenerlo. La causa
está en el sistema de redacción con IA: no tiene dónde recibir experiencia real, no prohíbe inventarla, no
conoce las reglas del panel SEO y se presenta como «portal de noticias» sin el contexto de España. Hay que
corregirlo antes de volver a activar la automatización, que hoy está apagada.

## What Changes

- **Material de experiencia en el artículo.** Un apartado privado del artículo para las notas de un caso real:
  situación, problema, diagnóstico, solución, resultado, lección, origen y permiso. Se rellena en el admin y
  en las herramientas MCP de borradores. No se publica tal cual: la IA lo convierte en bloques que revisa una
  persona.
- **La IA integra la experiencia y no la inventa.** El generador, el reescritor y el corrector usan el
  material cuando existe. Sin material, no escriben casos «reales» ni experiencia en primera persona, y en su
  lugar dejan una marca visible `[EXPERIENCIA PENDIENTE: …]` (si la automatización exige experiencia). El
  validador detecta los casos presentados como reales sin material de origen: en la automatización los
  rechaza con reintento; en el editor, avisa.
- **Las marcas pendientes bloquean.** Un artículo con una marca `[EXPERIENCIA PENDIENTE` (o cualquier
  `[… PENDIENTE` del sistema) no se puede aprobar, publicar ni programar. El panel SEO y `content_health` lo
  avisan.
- **Plantilla nueva «Caso práctico»** (`case`): problema → diagnóstico → solución → resultado → lección.
- **Tono y contexto del sitio en los prompts.** El mensaje de sistema describe un portal de divulgación de
  España (euros, normativa española, hogares y autónomos). El tono «amigable» se amplía: empezar por la
  respuesta, no anunciar el tono ni el estilo, no abrir con «Descubre…». En instalaciones nuevas, el tono por
  defecto pasa a ser «amigable» y el país, «es».
- **Reglas del panel SEO dentro de la generación.** Título de 20 a 65 caracteres que quepa con
  « - unautonomo», y resumen de 70 a 160 caracteres. Se usa la misma medida que el panel; si falla, hay
  reintento correctivo. El resumen pasa a ser el único texto de metadescripción: se deja de generar una
  `metaDescription` que luego se descarta.
- **Palabra clave sin densidad.** Se quita la consigna «densidad 1–2 %». El validador rechaza la repetición
  excesiva de la frase exacta de la palabra clave o del título.
- **Cifras sin fuente.** El validador avisa (sin bloquear) de los importes, porcentajes y precios que no
  tengan un enlace en su bloque, para que el revisor los compruebe.
- No cambia la plantilla del HTML público, ni las URL, el canonical, el JSON-LD, AdSense o el Consent Mode.
  Las instantáneas HTML no cambian.

## Capabilities

### New Capabilities

- `article-experience`: el material de experiencia de un artículo, cómo lo usa la IA, la prohibición de
  inventar experiencia, las marcas pendientes que bloquean la publicación y la plantilla «Caso práctico».
- `ai-writing-standards`: las normas de redacción que cumple todo texto generado o reescrito con IA (tono y
  contexto del sitio, título y resumen según el panel SEO, uso de la palabra clave y aviso de cifras sin
  fuente).

### Modified Capabilities

Ninguna en `openspec/specs/`. Este cambio amplía el comportamiento descrito en el cambio abierto
`automatizacion-articulos-ia` (plantillas, tonos y validación de lo generado); al archivarlo, sus requisitos
se sincronizan junto a los de `article-automation`.

## Impact

- **Dominio:** `Domain/Entities/Article.cs` (material de experiencia; bloqueo por marcas pendientes al aprobar,
  publicar y programar), objeto de valor nuevo para el material, detector de marcas pendientes en
  `Domain/Content`, valores por defecto de `Domain/Entities/AutomationSettings.cs` (exigir experiencia, tono,
  país).
- **Aplicación:** contratos de petición a la IA (`IAiArticleGenerator`, `IAiArticleRewriter`,
  `IAiArticleCorrector`), `GeneratedArticleValidator`, `ArticleAutomationService` (resumen único),
  `ArticleAiUseCases` (reescritura y corrección con material), `ParagraphStyleDefaults` (plantilla `case`),
  `SeoRules` y `SeoContent` (aviso de experiencia pendiente), DTO y mapeos del artículo, detector nuevo de
  experiencia inventada, repetición de palabra clave y cifras sin fuente.
- **Infraestructura:** prompts de `OpenAiCompatibleArticleGenerator`, `OpenAiCompatibleArticleRewriter` y
  `OpenAiCompatibleArticleCorrector`. El mapeo Mongo de `Article` usa `AutoMap`: el campo nuevo se guarda sin
  migración y los documentos existentes se leen con el campo vacío.
- **Web:** formulario del artículo en Blazor (panel «Experiencia propia»), formulario de automatización
  (exigir experiencia y plantilla nueva), herramientas MCP `articles_create_draft`, `articles_update_draft` y
  `articles_get`.
- **Documentación:** `docs/operacion/editor-de-bloques.md`, `docs/operacion/panel-seo.md`,
  `docs/operacion/mcp.md`, `docs/operacion/worker.md`.
- **Pruebas:** unitarias de prompts, validador, detectores y dominio; integración del formulario del admin y de
  las herramientas MCP. Instantáneas HTML sin cambios; arquitectura sin entradas nuevas en la línea base.
- **Fuera de alcance:** reescribir los 70 artículos publicados (es trabajo editorial: `content-decisions.md`
  C1–C16), enlaces internos rotos por cambios de slug en borradores (C12), espejos Markdown públicos (D6) y
  cualquier cambio del HTML público.
