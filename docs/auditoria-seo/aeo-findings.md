# seo-aeo y seo-geo: respuestas directas y fuentes citables

- **Estado:** provisional, sin revisar. No hay Research Pack (`research-pack.json`) ni Optimization Brief
  validados (ver §1).
- **Fecha de la evidencia:** 12/12/2026, en vivo.
- **Alcance:** los 70 artículos de los sitemaps, más el acceso de los rastreadores de buscadores con IA.
  Cubre las dos lanes, AEO (¿responde la página a la pregunta del lector de forma clara y completa?) y GEO
  (¿se puede citar: fuentes, entidad, coherencia?), porque en este sitio comparten la misma evidencia.
- **Responsable:** por designar. Redacción: dirección editorial. Prevención en el worker: `backend-implementer`
  vía `spec-writer`.
- **Relación:** el detalle por artículo está en [answer-map.md](answer-map.md). Este documento no repite lo
  que ya recogen [content-review.md](content-review.md) (experiencia, cifras sin fuente, comparativas),
  [schema-review.md](schema-review.md) (entidad en JSON-LD) ni [technical-findings.md](technical-findings.md)
  (`llms.txt` y Markdown).

No se ha cambiado nada en el sitio ni en el código.

## 1. Evidencia y límites

- **Qué se miró:** el HTML en vivo de los 70 artículos (capturas del 12/12/2026, las mismas de la lane
  técnica). De cada uno se tomaron la entradilla, los H2 y H3, las preguntas frecuentes con su respuesta y
  los enlaces externos del cuerpo. Además, una petición por rastreador a un artículo con el *user-agent* de
  OAI-SearchBot, GPTBot, PerplexityBot, ClaudeBot, Googlebot y Bingbot.
- **Lo que falta para que esto sea un informe formal de la suite:** la skill pide un Research Pack con las
  preguntas reales investigadas por motor, región y fecha, y observaciones de respuestas de motores de IA.
  **No existen.** Por eso:
  - Las «preguntas» de este documento son las que el propio sitio promete responder (títulos en forma de
    pregunta y preguntas frecuentes), no búsquedas medidas.
  - **No se afirma nada sobre si ChatGPT, Perplexity, Google AI Overviews u otro motor citan o no el sitio.**
    Eso es trabajo de `ai-search-research` y `ai-visibility-monitor`.
- **Heurística:** la posición de la «primera respuesta» se mide buscando la primera cifra con unidad o el
  primer «sí,» / «no,» (ver [answer-map.md](answer-map.md)). Señala dónde mirar; no sustituye a leer el
  artículo.

## 2. Lo que está bien

- **Las preguntas frecuentes son buenas unidades de respuesta.** 68 de 70 artículos las tienen, con 276
  preguntas en total. Cada respuesta tiene entre 44 y 87 palabras y se entiende sola en casi todos los casos
  (solo 11 dependen del texto de arriba). 99 empiezan con un «Sí» o un «No» y 100 dan una cifra.
- **Estructura por preguntas:** 108 de los 603 H2 son preguntas, y la mayoría de los artículos se pueden
  recorrer por secciones con un título claro.
- **Acceso:** los seis rastreadores probados reciben 200 con el artículo completo. El texto está en el HTML
  del servidor, sin depender de JavaScript. `robots.txt` no bloquea a ninguno (lane técnica).
- **Fuentes oficiales elegidas con criterio:** cuando el artículo cita, cita sobre todo a organismos
  primarios (IDAE en 43 artículos, CNMC en 13, BOE en 9, REE en 6, PVGIS de la Comisión Europea en 4), no a
  otros blogs.
- **Fechas visibles:** publicación y actualización en cada artículo, y las mismas en el JSON-LD.

## 3. Hallazgos

### A1. Los títulos en forma de pregunta tardan en responder — media (AEO), oportunidad respaldada

- **Observado:** 18 artículos tienen un título que es una pregunta («¿Necesito licencia de obra para
  instalar placas solares?», «¿Merece la pena instalar baterías solares en casa hoy en día?»…). Solo 2
  responden al principio. En 16 la entradilla **anuncia** lo que viene («Analizamos…», «Descubre…»,
  «Comparamos…») en vez de dar la respuesta corta. En 7 el primer dato concreto llega después de 300
  palabras. El caso extremo es el de la licencia de obra: el «Sí, cuando…» aparece tras unas 970 palabras.
- **Por qué importa:** quien llega con esa pregunta quiere la respuesta corta y sus condiciones antes de la
  explicación. Un sistema que extrae un fragmento para responder también lo tiene más fácil si la respuesta
  y sus condiciones están juntas y al principio. Esto **no garantiza** que ningún motor lo elija; es
  claridad para el lector.
- **Acción:** en esos 18 artículos, que el primer párrafo responda la pregunta del título en una o dos
  frases, con su condición principal (de qué depende, para quién, en qué comunidad) y, si la hay, la cifra
  con su fuente y año. El resto del artículo sigue igual. Es editorial y encaja con la regla de tono del
  proyecto («directo, claro»), que ya pide ir al grano.
- **No es una regla de longitud:** no se pide un número fijo de palabras ni una plantilla de frase.
- **Verificación:** [answer-map.md](answer-map.md) con los 18 en «Responde al principio», confirmado por
  una persona.

### A2. La mayoría de las fuentes enlazan a la portada del organismo, no a la página del dato — alta (GEO y confianza), defecto confirmado

- **Observado:** los 70 artículos tienen 118 enlaces externos en el cuerpo (sin contar WhatsApp). **Solo 30
  apuntan a una página concreta**; los otros 88 van a la portada del sitio (`idae.es`, `cnmc.es`,
  `boe.es`…). Por ejemplo, 40 de los 43 enlaces a IDAE son a la portada. Además, **14 artículos no tienen
  ninguna fuente externa**.
- **Por qué importa:** un enlace a la portada del IDAE no permite comprobar la cifra de una ayuda. Para el
  lector, la cita no respalda nada. Para cualquier sistema que intente verificar una afirmación, tampoco: no
  hay un texto concreto con el que contrastarla. En temas de dinero (ayudas, precios, compensación) es lo
  que más resta confianza. Se suma a las cifras sin fuente de `content-review.md` §3.
- **Acción:**
  1. **Editorial:** en cada cifra de ayudas, precios, normativa o compensación, enlazar la página exacta (la
     convocatoria, el artículo del BOE, la tabla de la CNMC) con el año del dato.
  2. **Prevención:** añadir al cambio C12 (worker: enlaces internos solo a slugs publicados y aviso de cifras
     sin fuente) un aviso más, para enlaces externos que apunten a la raíz de un dominio. Es un aviso para
     quien revisa, no un bloqueo.
- **Verificación:** recuento de enlaces externos a raíz de dominio en los artículos reescritos; 0 artículos
  sin fuente en los que den cifras.

### A3. Las cifras de las respuestas cortas no dicen de cuándo son — media (AEO), riesgo confirmado

- **Observado:** de las 276 respuestas de preguntas frecuentes, 100 dan una cifra (precio por kWh,
  porcentaje de bonificación, años de amortización…) y **solo 1 menciona un año**. La fecha de actualización
  del artículo existe, pero la respuesta corta, leída sola, no la lleva.
- **Por qué importa:** la respuesta corta es la parte que más se lee suelta (en un fragmento, en una
  respuesta de IA, en un mensaje). Una cifra de ayudas o tarifas sin año parece vigente aunque no lo sea.
- **Acción:** cuando una respuesta dé una cifra que cambia con el tiempo (ayudas, precios, compensación,
  impuestos), indicar el año o «a fecha de…» y la fuente. Las cifras físicas estables (rendimiento de un
  panel, grados de inclinación) no lo necesitan.
- **Verificación:** muestreo de 20 respuestas con cifra en artículos reescritos.

### A4. Enlaces a `localhost` en un artículo publicado — alta, defecto confirmado

- **Observado:** el artículo `cuanto-pagan-por-kwh-de-excedentes-segun-la-comercializadora` tiene dos
  enlaces internos a `http://localhost:5034/articulos/…`. Para cualquier visitante son enlaces rotos. Uno de
  ellos apunta además a un slug que no existe en producción
  (`la-mejor-tarifa-solar-con-bateria-virtual-comparativa-de-4-opciones-reales` da 404).
- **Por qué importa:** son enlaces rotos en un artículo publicado y dejan ver una dirección del entorno de
  desarrollo. Es el mismo tipo de fallo que los enlaces internos rotos de `content-review.md` (C2), pero
  este no se arregla con una redirección, porque el dominio es otro.
- **Acción:**
  1. **Ahora:** cambiar los dos enlaces en el editor por las rutas relativas correctas (`/articulos/…`).
  2. **Prevención (C12):** que el saneador del cuerpo o el worker rechacen o avisen de enlaces a
     `localhost`, `127.0.0.1` y dominios que no sean el público.
- **Verificación:** búsqueda de `localhost` en el HTML en vivo de los 88 URL: 0 resultados.

### A5. Errata en el título y el slug de un artículo — media, defecto confirmado

- **Observado:** el título, el H1 y la URL de un artículo dicen «¿Cuánto **tie tardan** en amortizarse las
  placas solares en una vivienda?» (`/articulos/cuanto-tie-tardan-en-amortizarse-las-placas-solares-en-una-vivienda`).
- **Por qué importa:** es lo primero que se ve en el resultado de búsqueda y en cualquier cita. Además, este
  artículo se solapa con el de amortización de baterías y con otros de rentabilidad (fusiones de C7 en
  `content-decisions.md`).
- **Acción:** corregir el título. Para el slug, dos opciones: dejarlo como está, o cambiarlo con una
  redirección 301 desde el antiguo (en `/admin/redirecciones`). Lo más sencillo es decidirlo dentro de la
  fusión C7.
- **Verificación:** título y H1 sin errata; si cambia el slug, el antiguo devuelve 301 al nuevo y sale del
  sitemap.

### A6. La entidad que firma el sitio es difusa — media (GEO), riesgo confirmado

- **Observado:** ya está en [schema-review.md](schema-review.md) (S1 y S2). El titular del aviso legal es
  «unautonomo.com», sin denominación ni NIF, y `sameAs` apunta a las portadas genéricas de Facebook y X. 30
  de los 70 artículos los firma «Grupo de Redactores», sin personas con nombre detrás.
- **Por qué importa aquí:** para que una afirmación sea citable, quien la hace tiene que ser identificable.
  Un sitio de dinero y normativa sin titular claro y con un autor colectivo cuesta más de evaluar, para el
  lector y para cualquier sistema que pondere fuentes. No se puede medir su efecto en las citas sin
  observaciones de motores (§1).
- **Acción:** la de schema-review (SA1, SA2) y content-decisions (autores con nombre y experiencia). No se
  añade nada nuevo aquí.

## 4. Afirmaciones que se descartan

Para que no se cuelen en el plan:

- «Hay que escribir respuestas de 40 a 60 palabras para salir en las respuestas de IA»: no hay
  documentación de ningún motor que fije una longitud. Lo que se pide (A1) es que la respuesta esté al
  principio y con sus condiciones, no un tamaño.
- «Añadir FAQPage hará que citen las preguntas frecuentes»: Google retiró los resultados de FAQ y no hay
  evidencia de que el marcado cambie las citas (schema-review, DS2).
- «Hace falta `llms.txt` para aparecer en buscadores con IA»: Google dice que no se necesitan archivos
  especiales. Su publicación es una decisión propia del sitio, pendiente en D6.
- «Bloquear o permitir un rastreador cambia las citas»: no se ha medido, y hoy todos tienen acceso.

## 5. Plan de acción y decisiones

| Id | Acción | Hallazgo | Responsable | Requisito | Verificación |
|---|---|---|---|---|---|
| AA1 | Respuesta corta con su condición al principio de los 18 artículos con título-pregunta | A1 | Dirección editorial | Ninguno (contenido) | answer-map.md |
| AA2 | Enlazar la página exacta y el año de cada cifra de ayudas, precios o normativa; dar fuente a los 14 artículos sin ninguna | A2 | Dirección editorial | Ninguno (contenido) | Recuento de enlaces a raíz de dominio |
| AA3 | Año o «a fecha de» en las respuestas cortas con cifras que cambian | A3 | Dirección editorial | Ninguno (contenido) | Muestreo de 20 respuestas |
| AA4 | Corregir los 2 enlaces a `localhost` | A4 | Editor | Ninguno (contenido) | 0 `localhost` en el HTML en vivo |
| AA5 | Corregir la errata del título y decidir el slug | A5 | Dirección editorial | 301 en el admin si cambia el slug | Título, H1 y redirección |
| AA6 | Ampliar C12: avisos de enlaces a `localhost` o dominios no públicos y de enlaces externos a la raíz de un dominio (propuesto en [`enlaces-fiables-en-articulos`](../../openspec/changes/enlaces-fiables-en-articulos/proposal.md)) | A2, A4 | `backend-implementer` vía `spec-writer` | OpenSpec (C12) | Pruebas del saneador o del worker |
| AA7 | Antes de medir citas en motores de IA, preparar un Research Pack con 10 a 20 preguntas reales por región | §1 | Por designar | Ninguno | Research Pack validado por `ai-search-research` |

Decisiones pendientes:

| Id | Pregunta | Propuesta |
|---|---|---|
| DA1 | ¿La respuesta corta al principio pasa a ser regla de redacción para los títulos en forma de pregunta? | Sí, como requisito del cambio `redaccion-con-experiencia` (especificación `ai-writing-standards`), sin fijar longitud |
| DA2 | ¿Se mide la presencia en buscadores con IA? | No por ahora. Primero AA1–AA5; luego un Research Pack (AA7) y, si interesa, un seguimiento con `ai-visibility-monitor` |

## 6. Verificación

- **Contenido:** releer las capturas en vivo de los artículos reescritos con la misma heurística de
  [answer-map.md](answer-map.md), y que una persona confirme cada fila.
- **Enlaces:** búsqueda de `localhost` y recuento de enlaces externos a raíz de dominio en las 88 URL.
- **Lo que no se puede verificar desde aquí:** si un motor de IA cita una página, la elige o la resume bien.
  Eso requiere observaciones fechadas por motor (AA7).
- **Línea base del 12/12/2026:**
  - 18 títulos en forma de pregunta: 2 responden al principio, 8 tarde, 7 enterrados y 1 por revisar.
  - 118 enlaces externos, 30 a una página concreta; 14 artículos sin fuente.
  - 100 respuestas cortas con cifra, 1 con año.
  - 2 enlaces a `localhost`; 1 errata en el título.
