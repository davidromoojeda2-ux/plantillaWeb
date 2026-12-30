# Panel SEO

`/admin/seo` revisa los artículos publicados y dice qué mejorar. La portada del panel muestra el resumen y el formulario
de artículo repite las mismas comprobaciones sobre lo que estás escribiendo. La herramienta MCP `content_health` usa las
mismas reglas (`Application/Seo/SeoRules.cs`), así que los tres dan los mismos avisos.

Ningún aviso impide guardar. Tampoco publicar, salvo el de contenido pendiente: un artículo con marcas no se puede aprobar,
publicar ni programar.

## Qué comprueba

| Aviso | Cuándo sale | Gravedad |
|---|---|---|
| Contenido pendiente | Queda alguna marca `[EXPERIENCIA PENDIENTE: …]`, `[DATO PENDIENTE: …]` o `[FUENTE PENDIENTE: …]` en el cuerpo; dice cuántas (ver `editor-de-bloques.md`) | Error |
| Título corto / largo | Menos de 20 o más de 65 caracteres | Aviso |
| Título con el nombre del sitio | Con « - unautonomo» no cabe en unos 600 píxeles, igual que en la vista previa | Información |
| Sin resumen | Está vacío | Error |
| Resumen fuera de medida | Menos de 70 o más de 160 caracteres | Aviso |
| Resumen repetido | Es igual al de otro publicado, comparte seis palabras seguidas con otros cuatro o empieza con las mismas tres palabras que otros cuatro (el límite sube a partir de 125 publicados). No mira tildes, mayúsculas ni signos | Aviso |
| Sin imágenes | Ni portada ni imágenes en el cuerpo | Aviso |
| Imágenes o portada sin texto alternativo | Vacío o igual al nombre del archivo | Aviso |
| Sin categoría, sin subtítulos | Falta | Aviso |
| Texto corto | Menos de 300 palabras | Aviso |
| Desactualizado | Más de 12 meses sin editar | Aviso |
| Enlace interno roto | Lleva a un artículo que no está publicado y no tiene redirección | Error |
| Enlace a un servidor local | Algún enlace va a `localhost`, `*.localhost`, `127.x.x.x`, `0.0.0.0` o `::1`: ningún visitante lo puede abrir | Error |
| Fuente sin página concreta | Algún enlace externo lleva a la portada de un dominio (por ejemplo, `https://www.idae.es/`) en lugar de a la página del dato | Información |
| Sin enlaces internos | No enlaza a ningún artículo | Aviso |
| Bloque de enlace mal colocado | Un botón o un «Lee también» incumple el reparto (ver «Enlaces internos») | Aviso |
| Enlace interno repetido | El texto enlaza más de una vez al mismo artículo | Información |
| Nadie lo enlaza | Ningún artículo publicado lo enlaza | Información |

Las medidas son recomendaciones propias, no límites de Google.

Las medidas del título y del resumen también se le exigen a la IA cuando genera, reescribe o corrige: salen de `SeoRules`, así
que cambiar un límite ahí cambia el panel y la automatización a la vez.

## Enlaces internos

Solo se siguen los enlaces escritos en el cuerpo. No cuentan el menú, las categorías ni «Artículos relacionados». Un
enlace a una dirección antigua con redirección 301 no es un enlace roto.

Un enlace a `localhost` (o a otro servidor local) se resuelve como interno: si el artículo existe no sale «Enlace interno
roto», pero sí «Enlace a un servidor local», porque el visitante no puede abrirlo. Al guardar, el editor, el MCP y la
automatización convierten en ruta relativa (`/articulos/…`) los enlaces absolutos a un servidor local o al propio dominio
(`Site:BaseUrl`, con o sin `www`). Lo ya guardado no cambia hasta que se vuelve a guardar.

La automatización quita, antes de dejar el artículo en revisión, los enlaces a `/articulos/…` que no llevan a ningún
publicado ni tienen redirección. El texto del enlace se queda, y el detalle de la corrida dice cuáles se quitaron.

En el formulario, «Enlaces internos que puedes añadir» propone publicados de la misma categoría o con etiquetas y palabras en
común, y dice por qué. Copia el enlace y pégalo donde encaje: el panel no toca tu texto.

### Reparto

Un **bloque de enlace** es un botón hacia un artículo, o un párrafo, un destacado o una lista que son casi solo el enlace
(cinco palabras o menos fuera de él, como «Lee también: …»). Corta la lectura, así que tiene límites:

- tres como máximo, uno por sección (h2) y con al menos cuatro bloques de contenido entre dos seguidos;
- nunca justo antes o después de un anuncio del cuerpo: provoca clics por error. Solo cuentan los anuncios que salen de
  verdad con la configuración de `/admin/publicidad`;
- nunca hacia un artículo ya enlazado en el texto o en un bloque anterior.

Un enlace dentro de una frase no tiene límite; solo se avisa si repite destino. En lo escrito a mano, el panel avisa y no
cambia nada. En lo generado con IA, la automatización quita lo que sobra y lo dice en el detalle de la corrida.

Las reglas están en `Application/Seo/InternalLinkPlacement.cs`.

## Vista previa de Google

El título y el resumen se muestran con los recortes habituales. Google puede enseñar otro texto: es una orientación.

## Por dónde empezar

1. «Con errores»: contenido pendiente, enlaces rotos y artículos sin resumen.
2. «Nadie lo enlaza»: añade un enlace desde un artículo relacionado.
3. «Desactualizado»: revisa cifras, ayudas y normativa antes de volver a guardar.

## Datos estructurados (JSON-LD)

Cada página pública lleva sus bloques `application/ld+json`, generados por `paginaWeb/Seo/StructuredDataBuilder.cs`. No se escriben a mano en las vistas. Sus entidades se enlazan con identificadores fijos, para que Google y los buscadores con IA reconozcan que son la misma en todas las páginas:

| Entidad | `@id` | Dónde aparece |
|---|---|---|
| Organización | `{base}/#organization` | `Organization`, el `publisher` del sitio y de cada artículo, y el `author` de un artículo sin autor con nombre |
| Sitio | `{base}/#website` | `WebSite` y el `isPartOf` de cada página |
| Autor con página pública | `{url del autor}#autor` | El `author` de sus artículos y la `mainEntity` de su página |

Cambiar la dirección de un autor cambia su `@id`. La antigua redirige con un 301, y la entidad del autor pasa a identificarse con la dirección nueva. Cualquier cambio del JSON-LD necesita un cambio de OpenSpec y modifica las instantáneas HTML.
