# Tasks

## 1. Marcas pendientes en el dominio

- [ ] 1.1 Crear `Domain/Content/PendingMarkers` que encuentre en los textos de todos los tipos de bloque las
  marcas `[EXPERIENCIA PENDIENTE: …]`, `[DATO PENDIENTE: …]` y `[FUENTE PENDIENTE: …]` (mayúsculas y dos puntos
  obligatorios) y devuelva su lista; verificar con pruebas unitarias en `tests/ContenidoBloques.Tests` que
  cubran párrafos, listas, tablas, FAQ y citas, y corchetes que no son marca.
- [ ] 1.2 Hacer que `Article.Aprobar`, `Publicar` y `Programar` rechacen con `DomainValidationException` un
  artículo con marcas (mensaje con las marcas encontradas), y reforzar `ValidarInvariantes` para `Publicado` y
  `Programado`; verificar en `tests/CasosDeUso.Tests/Articulos/ArticleTransitionsTests.cs` los escenarios
  «Aprobar un artículo con un hueco de experiencia», «Publicar un borrador con un dato pendiente» y «Corchetes
  que no son una marca».
- [ ] 1.3 Comprobar que el bloqueo llega a la aprobación del admin y a la publicación desde el formulario con
  un mensaje legible; verificar con una prueba de `ApproveArticleHandler` en `tests/CasosDeUso.Tests` que
  devuelve el error tipado y no guarda.

## 2. Material de experiencia

- [ ] 2.1 Crear el objeto de valor `ExperienceMaterial` en `Domain/Content` (situación, problema, diagnóstico,
  solución, resultado, lección, origen, atribución, permiso, fecha del caso) con `IsUsable` y la regla de
  permiso obligatorio para `lector` e `instalador`, con límites de longitud en `ContentLimits`; verificar con
  pruebas unitarias del escenario «Caso de un lector sin permiso».
- [ ] 2.2 Añadir `Article.Experience` (opcional) y llevarlo en `ArticleDto`, en los comandos de guardado y en
  el historial de versiones, **sin** añadirlo a `ArticleResponseDto`, a `SearchText` ni al JSON-LD; verificar
  con una prueba de integración que guarda y relee el material con MongoDB efímero, una prueba de que un
  documento antiguo sin el campo se lee con `Experience = null`, y que `HtmlSnapshotTests` sigue en verde sin
  instantáneas nuevas.
- [ ] 2.3 Añadir el material a `articles_create_draft`, `articles_update_draft` y `articles_get` (aplicar el
  filtro por ámbito que decida la revisión de seguridad; ver Open Questions del diseño); verificar en
  `tests/Web.IntegrationTests/Mcp/McpServerTests.cs` el escenario «Material enviado por MCP» y que el artículo
  queda «En revisión».
- [ ] 2.4 Añadir al formulario del artículo el panel plegable «Experiencia propia» (componente nuevo en
  `paginaWeb/Components/Admin/Articles`, con `<select>` nativo para el origen y aviso de permiso) y la acción
  «Añadir hueco de experiencia» en el editor de bloques; verificar con la prueba del formulario en
  `tests/Web.IntegrationTests` que se guarda y se vuelve a mostrar, y con `webapp-testing` una captura del
  panel en escritorio y móvil.
- [ ] 2.5 Documentar el panel, el permiso, la privacidad del material y las marcas en
  `docs/operacion/editor-de-bloques.md` y los campos nuevos en `docs/operacion/mcp.md`; verificar que los
  ejemplos de los documentos coinciden con los nombres de campo de la herramienta MCP.

## 3. Normas de redacción compartidas por los tres prompts

- [ ] 3.1 Sustituir el mensaje de sistema de generador, reescritor y corrector por el contexto de España
  (diseño, decisión 11) en una pieza compartida en `Infrastructure/Ai`; verificar con pruebas de prompt de los
  tres en `tests/ArticleAutomation.Tests` que incluyen «España», «euros» y la regla de fuentes extranjeras, y
  que ya no dicen «portal de noticias».
- [ ] 3.2 Ampliar `DescribeTone("amigable")` con las cuatro reglas (respuesta primero, no anunciar el tono,
  sin «Descubre…», tuteo y frases cortas); verificar con pruebas de prompt.
- [ ] 3.3 Quitar «densidad natural 1-2 %» y escribir la consigna de uso natural sin repetir la frase exacta;
  verificar con una prueba que el prompt no contiene «densidad».
- [ ] 3.4 Escribir en el prompt los límites de título y resumen leídos de `SeoRules` (y la regla del sufijo),
  quitar `metaDescription` del JSON pedido y dejar la propiedad en `GeneratedArticle` como opcional ignorada;
  verificar con una prueba que el prompt muestra 20–65 y 70–160 a partir de las constantes y con una prueba de
  deserialización de un `DraftJson` antiguo con `metaDescription` (escenario «Borrador pendiente anterior»).
- [ ] 3.5 Escribir las reglas de experiencia en los tres prompts: integrar solo el material si es utilizable
  (la atribución es el único dato personal que se puede citar), conservar las marcas si no lo es, no presentar
  casos como reales y permitir ejemplos hipotéticos; y en el generador, con `RequireExperience`, exigir una
  única sección con marca de experiencia pendiente; verificar con pruebas de prompt con y sin material.
- [ ] 3.6 Añadir el material a `ArticleRewriteRequest` y `ArticleCorrectionRequest` y pasarlo desde
  `ArticleAiUseCases` solo si es utilizable; verificar con pruebas de los casos de uso que el material llega
  al puerto, que sin material la petición va vacía y el escenario «Corregir con IA con un material sin
  permiso».

## 4. Validación de lo generado

- [ ] 4.1 Validar en `GeneratedArticleValidator` el título (límites de `SeoRules` y corte de
  `SearchSnippet.Title` con `SeoRules.TitleSuffix` como error) y el resumen (`SeoRules.MinSummary`–`MaxSummary`),
  y dejar de exigir `metaDescription`; verificar con pruebas de los escenarios «Título demasiado largo», «Título
  que no cabe con el sufijo», «Resumen demasiado largo» y «Misma regla que el panel».
- [ ] 4.2 Crear en Application el detector de frases que anuncian el tono y de resúmenes que empiezan por
  «Descubre», «Analizamos», «Aprende» o «Te explicamos», y conectarlo al validador; verificar con pruebas
  basadas en las 7 fugas y los resúmenes reales de la auditoría (`docs/auditoria-seo/content-review.md`
  §3.10).
- [ ] 4.3 Crear el contador de repetición de la frase exacta (sin mayúsculas ni tildes; límite
  `max(4, palabras / 300)`) y conectarlo al validador; verificar con los escenarios «Frase repetida en exceso»
  y «Uso natural».
- [ ] 4.4 Crear `FabricatedExperienceDetector` con la lista cerrada de patrones del diseño (decisión 5), activo
  solo sin material utilizable, como error en la automatización y aviso en el editor; verificar con pruebas que
  el texto real de «Rentabilidad… con ejemplos reales» lo dispara, que «Supongamos una casa en Madrid…» no, y
  que pasado por los 70 artículos actuales no da más falsos positivos que los anotados en la prueba.
- [ ] 4.5 Exigir la marca de experiencia pendiente cuando `RequireExperience` está activo y no hay material;
  verificar con los escenarios «Corrida con la opción activada» y «Corrida con la opción desactivada».
- [ ] 4.6 Crear el detector de cifras sin fuente (euros, %, €/kWh sin enlace en el bloque; en tablas también
  el bloque anterior o siguiente) como aviso en la validación del editor y en la decisión pendiente; verificar
  con los escenarios «Tabla de precios sin fuente» y «Cifra con enlace», y que el artículo se puede guardar.
- [ ] 4.7 Hacer que los errores nuevos lleguen al reintento correctivo con la cita exacta y la regla; verificar
  con una prueba de `ArticleAutomationService` con un generador falso que devuelve primero un título largo y
  luego uno válido.

## 5. Automatización y editor

- [ ] 5.1 Usar solo el resumen al montar el artículo en `ArticleAutomationService` (quitar el respaldo a
  `MetaDescription`); verificar con la prueba existente de montaje del artículo.
- [ ] 5.2 Añadir `RequireExperience` (por defecto `true`) a `AutomationSettings` y al formulario de
  automatización, y cambiar los valores por defecto a `Tone = "amigable"` y `Country = "es"`; verificar con una
  prueba que un documento guardado con `informativo` y `us` se lee igual (escenario «Configuración existente»)
  y que uno nuevo sale con los valores nuevos.
- [ ] 5.3 Añadir la plantilla `case` en `ParagraphStyleDefaults`, `DescribeTemplate` y el selector del
  formulario de automatización; verificar con pruebas de `ParagraphStyleTests` y de prompt de los escenarios de
  «Caso práctico».
- [ ] 5.4 Añadir a la validación del editor la observación `experience-pending` (con material: «Corregir con
  IA» la resuelve; sin material: pide rellenar el panel) y el aviso de experiencia inventada; verificar con las
  pruebas de `ArticleValidationPanel` o de `ValidateArticleQuery` de los escenarios «Corregir con IA un artículo
  con hueco y material» y «… sin material».
- [ ] 5.5 Documentar «Exigir experiencia propia», la plantilla nueva, los valores por defecto y el paso de
  activar el tono «amigable» tras el despliegue en `docs/operacion/worker.md`; verificar que el texto coincide
  con las etiquetas del formulario.

## 6. Panel SEO y salud del contenido

- [ ] 6.1 Añadir a `SeoRules`/`SeoContent` el aviso de contenido pendiente con el número de marcas, visible en
  el panel del editor, en el panel SEO del admin y en `content_health`; verificar en `tests/CasosDeUso.Tests/Seo`
  el escenario «Aviso en el panel SEO».
- [ ] 6.2 Documentar el aviso nuevo en `docs/operacion/panel-seo.md`; verificar que la tabla de reglas del
  documento coincide con `SeoRules`.

## 7. Verificación de conjunto

- [ ] 7.1 Ejecutar `dotnet build paginaWeb.slnx -c Release -p:SkipTailwind=true` y
  `dotnet test paginaWeb.slnx -c Release`, y verificar que pasan las unitarias, la integración, las
  instantáneas HTML (sin cambios) y la arquitectura (sin entradas nuevas en la línea base).
- [ ] 7.2 Ejecutar `pnpm run build:css` en `paginaWeb/` si el panel nuevo añade clases, y
  `pnpm run check:js` y `pnpm run test:js` si cambia `paginaWeb/Scripts`; verificar que terminan sin errores.
- [ ] 7.3 Hacer una corrida manual de la automatización contra la base de desarrollo con un tema base de
  prueba y verificar que el borrador llega «En revisión», con un título que cabe con el sufijo, un resumen de
  70 a 160 caracteres y una sola marca de experiencia, y que no se puede aprobar hasta sustituirla.
- [ ] 7.4 Pedir la revisión de `reviewer` y de `security-reviewer` (privacidad del material y exposición por
  MCP) y verificar que no quedan hallazgos abiertos.

## Workflow follow-up

- Tras el despliegue: activar el tono «amigable» en `/admin` → Automatización (acción C15 de
  `docs/auditoria-seo/content-decisions.md`) y comprobar que «Exigir experiencia propia» está activo antes de
  volver a encender la automatización.
- Archivar el cambio cuando se apruebe el PR y sincronizar sus requisitos con los de `article-automation`.
