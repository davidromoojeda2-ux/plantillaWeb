## Why

La revisión de la skill «el profe zapas» (28/12/2026) dejó cinco controles que el proyecto no tiene. Los cinco
tapan huecos ya vistos en la auditoría o previstos en `docs/plan-flujo-editorial-ia.md`:

- **Restos de la IA:** el prompt ya se coló en el texto de 7 artículos (`docs/auditoria-seo/content-review.md`
  §3.10). Nada detecta frases como «espero que te sirva», «como modelo de lenguaje» o un «[nombre de la
  empresa]» sin rellenar.
- **Resúmenes repetidos:** 38 de 70 empiezan con la misma fórmula (§3.10). `SeoRules` revisa cada artículo por
  separado, así que no lo ve.
- **Datos sin contrastar:** el país solo se comprueba en el tema, antes de redactar. Nadie revisa si el
  texto terminado cita un lugar, un organismo o una norma de otro país.
- **Enlaces internos amontonados:** el prompt pide de 2 a 5 enlaces y nada evita dos bloques «Lee también»
  seguidos, el mismo destino repetido o un enlace pegado a un anuncio, que se presta a clics por error.
- **Cambios de diseño sin medir los anuncios:** no hay forma de comparar el antes y el después de los espacios
  llenos, los saltos de página y la velocidad.

## What Changes

- **El validador de lo generado rechaza los restos de la IA.** Se citan en el error y activan el reintento
  correctivo que ya existe. Las marcas `[EXPERIENCIA/DATO/FUENTE PENDIENTE: …]` de `redaccion-con-experiencia`
  no cuentan como resto.
- **El panel SEO avisa de los resúmenes repetidos** (`summary-repeated`): idénticos, con una frase común o con
  el mismo arranque que otros publicados. Sale también en el formulario y en `content_health`.
- **La automatización pasa cada artículo por un revisor de datos independiente.** Es una llamada de IA nueva
  que solo recibe el texto final y el país. Sus observaciones, con la cita exacta, salen en el detalle de la
  corrida. No cambia el texto, no bloquea y no publica: decide quien revisa.
- **Reglas de reparto de los enlaces internos.** Máximo tres bloques de enlace, uno por sección, separados, sin
  repetir destino y nunca junto a un anuncio. La automatización las aplica y lo anota; en lo escrito a mano, el
  panel SEO avisa (`link-blocks` y `link-repeated`).
- **Prueba de anuncios antes y después** (`tools/publicidad/`): mide los espacios llenos, el CLS y la velocidad
  en móvil y en escritorio, y compara dos mediciones. Nunca hace clic. Solo pide anuncios si están en modo de
  prueba.

Fuera de alcance: el expediente con hechos y fuentes (fases E1 y E2 del plan editorial), corregir el contenido
ya publicado, insertar enlaces solos y medir los ingresos de AdSense a los 28 días.

## Capabilities

### New Capabilities
- `ai-output-review`: revisión automática de lo que escribe la IA antes de la revisión humana: restos del
  asistente y datos que no encajan con el país.
- `summary-uniqueness`: resúmenes distintos entre los artículos publicados.
- `internal-link-placement`: reparto de los enlaces internos dentro de un artículo.
- `ad-layout-check`: comparación de los anuncios y la velocidad antes y después de un cambio de diseño.

### Modified Capabilities
- Ninguna especificación vigente cambia. `article-automation` (cambio `automatizacion-articulos-ia`) y
  `article-link-hygiene` (cambio `enlaces-fiables-en-articulos`) siguen igual; este cambio añade pasos.

## Impact

- **HTML público:** no cambia. Las instantáneas deben seguir iguales. El cálculo de la posición de los anuncios
  se mueve de la web a `Application/Advertising` con el mismo resultado.
- **Código:** `GeneratedArticleValidator`, `ArticleAutomationService`, `SeoRules`, `SeoContent`, `SeoAnalysis`,
  `InternalLinkGraph`, prompt del generador, `AutomationRun`, detalle de la corrida y registro de dependencias.
- **Datos:** sin migración. Las corridas antiguas se leen sin los campos nuevos.
- **Coste:** una llamada de IA más por artículo generado. Sus tokens se suman a los de la corrida.
- **Herramienta:** Python 3.12 con Playwright, solo en el equipo de desarrollo. Nada llega a la imagen de Docker.
- **Documentación:** `panel-seo.md`, `worker.md`, `publicidad.md` y `plan-flujo-editorial-ia.md`.
