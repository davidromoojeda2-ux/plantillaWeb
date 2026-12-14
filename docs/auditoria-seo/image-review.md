# seo-images: imágenes de unautonomo.com

- **Estado:** provisional, sin revisar. No hay paquete `seo-findings.json` validado.
- **Fecha de la evidencia:** 12/12/2026, en vivo.
- **Alcance:** las imágenes de las 88 URL de los sitemaps, las tres versiones (400, 800 y 1600 px) de las
  70 portadas, el sitemap de imágenes del blog, y el código de la biblioteca de medios y de las vistas.
- **Responsable:** por designar. Contenido visual y licencias: dirección editorial. Plantillas:
  `razor-blazor-implementer`. Biblioteca de medios: `backend-implementer`.
- **Relación:** el inventario por artículo está en [media-map.md](media-map.md).

No se ha cambiado nada en el sitio ni en el código.

## 1. Evidencia y límites

- **Inventario:** 562 etiquetas `<img>` en las 88 páginas, que corresponden a solo **72 archivos distintos**:
  70 portadas y los 2 logotipos SVG. Para cada etiqueta se anotó función, texto alternativo, `srcset`,
  `sizes`, `width`/`height`, `loading` y `fetchpriority`.
- **Entrega:** se descargaron las 210 variantes de las portadas (70 × 3 tamaños): todas responden 200,
  `image/webp`, con `Cache-Control: public, max-age=31536000, immutable`.
- **Contenido visual:** se miraron **4 portadas** (la 1, la 20, la 40 y la 60 del listado por archivo). Las
  conclusiones sobre el contenido de las imágenes se limitan a esas 4. Hay que mirar las 66 restantes antes de
  generalizar.
- **Límites:** no hay datos de campo (CrUX) ni de Lighthouse; el efecto en LCP es una estimación por peso, no
  una medida. No se ha comprobado la licencia de ninguna imagen: la biblioteca no guarda ese dato (I3).

## 2. Lo que está bien

- Todas las portadas se sirven en WebP con tres tamaños (`srcset` de 400, 800 y 1600 px) y caché de un año.
  Pesos medios: 15 KB (400 px), 43 KB (800 px) y 123 KB (1600 px).
- La portada del artículo es la candidata a LCP y está bien tratada: `preload` en el `<head>`,
  `fetchpriority="high"`, sin `loading="lazy"`, con `width` y `height`, y `sizes` coherente con el diseño
  (`(min-width: 1280px) 1240px, 100vw`).
- Las tarjetas de los listados cargan en diferido (`loading="lazy"`) salvo las primeras de cada página, y
  llevan `sizes` adecuado a la rejilla (`33vw`, `50vw` o `100vw`).
- Los logotipos y los avatares de interfaz llevan `alt=""`, como corresponde a imágenes decorativas, y las
  diapositivas del carrusel de la portada también (su título se ve al lado).
- El sitemap del blog declara la portada de cada artículo con `image:image` (70/70).
- Los nombres de archivo describen el tema (`placas-bifaciales-merecen-la-pena-en-una-vivienda-…`).

## 3. Hallazgos

### I1. El texto alternativo de las 70 portadas es el nombre del archivo — alta (accesibilidad), defecto confirmado

- **Observado:** el `alt` de la portada en cada artículo es el nombre del archivo pasado a texto, en
  minúsculas y sin tildes, por ejemplo «la mejor tarifa solar con bateria virtual comparativa de 4 opciones».
  En 11 artículos ese nombre ya ni coincide con el título actual. El panel SEO del admin lo detecta: marca las
  70 como «Portada sin texto alternativo» (`cover-alt`), porque la regla trata como automático el texto sacado
  del nombre.
- **Por qué importa:** quien usa un lector de pantalla oye un nombre de archivo, no lo que muestra la imagen.
  Para Google Imágenes, el `alt` es una de las señales para entender la imagen. Pero aquí lo que falla es la
  accesibilidad, que tiene valor por sí misma.
- **Acción:** escribir en la biblioteca de medios un texto alternativo para cada una de las 70 portadas, que
  describa lo que se ve y para qué está en el artículo. No vale repetir el título ni meter palabras clave. Es
  trabajo editorial, sin código: se hace en el admin o con el MCP si se añade una herramienta para el `alt`
  (hoy `media_import_from_url` lo pide al importar, pero no permite cambiarlo después).
- **Propuestas** para las 4 portadas vistas (revisables; la persona que las apruebe tiene que mirar la imagen):

  | Portada | Propuesta de texto alternativo |
  |---|---|
  | Autoconsumo colectivo en comunidad de vecinos | «Ilustración de tres casas con placas en el tejado conectadas a una batería común y a dos aerogeneradores» |
  | Cuánto duran las placas solares | «Tejado de teja con una fila de placas solares negras, junto a un reloj y un gráfico que baja» |
  | Placas bifaciales en una vivienda | Ver I2: la imagen no corresponde a una vivienda; mejor cambiarla antes de describirla |
  | Qué capacidad de batería necesito | Ver I2: muestra un contador de gas; mejor cambiarla antes de describirla |

- **Verificación:** `content_health` sin avisos `cover-alt`. En el HTML en vivo, ningún `alt` de portada
  coincide con el nombre del archivo.

### I2. Portadas que no corresponden al tema o al mercado español — media, defecto confirmado en 2 de 4 vistas

- **Observado en las 4 portadas vistas:** todas son collages de una foto o ilustración principal con 2 o 3
  círculos de fotos de stock.
  - **«Qué capacidad de batería necesito según mi consumo»:** la foto principal es un **contador de gas**
    (lectura en m³) y uno de los círculos muestra un **enchufe de tipo estadounidense**. Ninguno de los dos
    tiene que ver con dimensionar una batería en una casa española.
  - **Placas bifaciales para una vivienda** (`son-una-buena-opcion-las-placas-bifaciales-para-una-vivienda`): la imagen principal es una **marquesina de
    aparcamiento de un edificio de oficinas** con flechas rojas superpuestas, y el círculo incluye un rótulo en
    inglés ilegible («BIFACIAL SOLAR PANE…»). No muestra una vivienda.
- **Por qué importa:** la imagen es lo primero que se ve, en el artículo y en Discover y las redes (es la
  `og:image`). Una imagen que contradice el texto resta credibilidad justo en un tema de dinero. El enchufe
  estadounidense repite el problema del artículo de kits en dólares (`content-review.md` §3.2).
- **Acción:**
  1. Revisar las 70 portadas con este criterio: muestra el tema, encaja con España (enchufes, contadores,
     tejados, moneda) y no tiene texto incrustado en otro idioma.
  2. Sustituir las que fallen. Mejor con fotos propias (instalaciones reales, la calculadora, facturas sin
     datos personales), que además sirven como prueba de experiencia (`content-decisions.md` §10) y no tienen
     problemas de licencia.
- **Verificación:** la lista de [media-map.md](media-map.md) con la columna «Revisada» completa.

### I3. La biblioteca no guarda ni el origen ni la licencia de las imágenes — media, riesgo sin verificar

- **Observado:** `ImageMetadata` guarda nombre original, `alt`, tamaños, etiquetas y punto focal, pero **no
  tiene campos de origen, autor ni licencia**. Las portadas vistas mezclan fotos de stock, un render 3D y lo
  que parece una imagen generada. Un círculo muestra un producto de una marca reconocible.
- **Por qué importa:** sin saber de dónde viene cada imagen no se puede demostrar el derecho a publicarla, ni
  retirarla si alguien la reclama, ni dar el crédito que pidan algunas licencias. Las propias instrucciones
  del MCP ya dicen «usa solo imágenes con licencia».
- **Acción:**
  1. Añadir a la biblioteca de medios «origen» (propia, stock, IA o tercero), «autor o fuente», «licencia» y
     «URL de la licencia». Es un cambio de OpenSpec pequeño, sin efecto en el HTML público.
  2. Rellenarlos al menos para las 70 portadas.
  3. Si alguna resulta ser generada con IA, decidir si se indica.
- **Verificación:** las 70 portadas con origen y licencia; el formulario de subida los pide.

### I4. No hay imágenes dentro de los artículos — media, oportunidad respaldada

- **Observado:** los 70 artículos tienen **una sola imagen**, la portada. Ningún artículo usa el bloque de
  imagen en el cuerpo, ni para esquemas, tablas visuales, capturas de la calculadora o fotos de instalaciones.
- **Por qué importa:** en guías técnicas (conexión de una batería, orientación de placas, lectura de una
  factura), un esquema o una foto explica lo que el texto no puede, y es la forma más directa de mostrar
  experiencia real. También es la vía para aparecer en Google Imágenes con algo más que la portada.
- **Acción:** dentro de la plantilla de experiencia (`content-decisions.md` §10.2) y del material de
  experiencia del cambio `redaccion-con-experiencia`, pedir al menos una imagen propia por caso (foto, captura
  o esquema) con su pie y su origen. Sin código: el editor de bloques ya admite imágenes con `alt`.
- **Verificación:** en los artículos reescritos, al menos una imagen de contenido con `alt` y pie.

### I5. Las tarjetas repiten el título como texto alternativo — baja (accesibilidad), defecto confirmado

- **Observado:** en los listados (portada, publicaciones, categorías, autores y «relacionados» de cada
  artículo), la imagen de cada tarjeta lleva como `alt` el título del artículo, que aparece justo debajo como
  enlace. Son 298 imágenes en las 88 páginas; la tarjeta destacada de la portada usa además el nombre del
  archivo (I1).
- **Por qué importa:** un lector de pantalla lee el título dos veces por tarjeta. La imagen de la tarjeta no
  aporta información que no esté en el título, así que es decorativa.
- **Acción:** `alt=""` en las imágenes de las tarjetas (`_PostCardSplit.cshtml` y las demás plantillas de
  tarjeta). La portada dentro del artículo conserva su `alt` descriptivo (I1). **Cambia el HTML público:
  necesita OpenSpec**; se puede añadir al cambio de la auditoría técnica (TA2).
- **Verificación:** instantáneas de las páginas de listado con `alt=""` en las tarjetas; prueba con un lector
  de pantalla (NVDA) en una página de categoría.

### I6. Peso de algunas portadas y tamaños intermedios — baja, oportunidad respaldada

- **Observado:**
  - 11 portadas pesan más de 200 KB en su versión de 1600 px; la mayor, 399 KB
    (`autoconsumo-compartido-a-menos-de-2-km-…`).
  - En escritorio con pantalla normal, la portada del artículo ocupa 1240 px, pero no hay variante entre 800 y
    1600, así que el navegador descarga la de 1600.
  - Las tarjetas declaran `width="800" height="500"` (16:10) para imágenes 16:9. El hueco se reserva, pero
    con una proporción distinta de la real; el recorte lo hace el CSS.
- **Por qué importa poco:** con caché de un año y `preload`, el coste es la primera visita. Sin datos de campo
  no se puede decir que el LCP sea malo.
- **Acción:**
  - Volver a comprimir las 11 portadas de más de 200 KB (el WebP admite más compresión sin pérdida visible).
  - Valorar una variante de 1200 px en el optimizador de imágenes; si se añade, el `srcset` cambia y necesita
    OpenSpec.
  - Igualar `width`/`height` de las tarjetas a 16:9.
- **Verificación:** pesos antes y después; Lighthouse en móvil y escritorio en un artículo con portada pesada.

### I7. El sitemap de imágenes usa `image:title`, que Google ya no lee — baja, sin efecto

- **Observado:** cada `image:image` lleva `image:title`. Google dejó de usar `image:title`, `image:caption`,
  `image:geo_location` e `image:license` en 2022; solo lee `image:loc`.
- **Acción:** ninguna urgente. Es inofensivo; se puede quitar cuando se toque el generador del sitemap.

## 4. Plan de acción y decisiones

| Id | Acción | Hallazgo | Responsable | Requisito | Verificación |
|---|---|---|---|---|---|
| IA1 | Revisar las 70 portadas (tema, mercado español, texto incrustado) y sustituir las que fallen | I2 | Dirección editorial | Ninguno (contenido) | Columna «Revisada» de media-map.md |
| IA2 | Escribir el texto alternativo de las 70 portadas | I1 | Dirección editorial | Ninguno; opcional, una herramienta MCP para el `alt` | `content_health` sin `cover-alt` |
| IA3 | Origen, autor y licencia en la biblioteca de medios | I3 | `backend-implementer` + `razor-blazor-implementer` | OpenSpec pequeño (DI1) | Campos en el formulario y en las 70 portadas |
| IA4 | Imagen propia con pie en cada caso de experiencia | I4 | Dirección editorial | Plantilla de §10.2 y `redaccion-con-experiencia` | Artículos reescritos |
| IA5 | `alt=""` en las imágenes de las tarjetas | I5 | `razor-blazor-implementer` | OpenSpec (con TA2) | Instantáneas y prueba con lector de pantalla |
| IA6 | Recomprimir las 11 portadas pesadas; valorar la variante de 1200 px; proporción 16:9 en las tarjetas | I6 | `backend-implementer` | Recompresión sin OpenSpec; `srcset` con OpenSpec | Pesos y Lighthouse |

Decisiones pendientes:

| Id | Pregunta | Propuesta |
|---|---|---|
| DI1 | ¿Se exige origen y licencia para publicar una imagen? | Sí, como aviso en el panel SEO: igual que el `alt`, no bloquea, pero queda a la vista |
| DI2 | ¿Se siguen usando collages con fotos de stock en las portadas? | Preferir una sola imagen clara y, cuando exista, propia. El collage resta legibilidad en tamaño pequeño (tarjetas, Discover) |
| DI3 | ¿Se indica cuándo una imagen está generada con IA? | Sí, en el pie o en el crédito. Coherente con la política de que lo generado con IA pasa revisión humana |

## 5. Verificación

- **Accesibilidad:** HTML en vivo de una página por plantilla. Ningún `alt` de portada igual al nombre del
  archivo; `alt=""` en tarjetas y elementos decorativos. Una prueba con NVDA en un artículo y una categoría.
- **Entrega:** pesos de las 3 variantes de las portadas cambiadas; Lighthouse (laboratorio) en móvil para el
  LCP. Los datos de campo, solo si CrUX llega a tener muestra para el sitio.
- **Descubrimiento:** el sitemap del blog sigue declarando la portada de los 70 artículos. Que Google Imágenes
  muestre una imagen no se puede prometer ni verificar desde aquí.
- **Línea base del 12/12/2026:** 70/70 portadas con `alt` automático; 0 imágenes de contenido; 298 tarjetas
  con el título como `alt`; 11 portadas de más de 200 KB.
