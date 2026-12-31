# Design

## Context

Ver `proposal.md` (Why) y la auditoría `docs/auditoria-seo/content-review.md` §3.9–3.11.

Estado actual que condiciona el diseño:

- **Tres puntos de entrada a la IA comparten piezas de prompt:** el generador de la automatización
  (`OpenAiCompatibleArticleGenerator`), el reescritor del editor y el corrector del editor. Comparten
  `DescribeTone`, `DescribeTemplate` y el contrato JSON (`ArticleJsonShape`).
- **El ciclo editorial ya está en el dominio.** `Article.Aprobar`, `Publicar` y `Programar` validan
  invariantes, y lo generado con IA queda «En revisión» hasta que una persona lo aprueba (`RequiresReview`).
- **El panel SEO** (`SeoRules`, `SearchSnippet`) es la única medida de título y resumen y la usan el editor,
  el panel y `content_health`. El generador no la usa.
- **La automatización recibe temáticas como texto** (temas base o resultados de Serper). No hay ningún sitio
  donde una persona pueda adjuntar un caso real antes de generar.
- El mapeo Mongo de `Article` usa `AutoMap` con `SetIgnoreExtraElements(true)`: un campo nuevo no exige
  migración.
- Las vistas públicas leen un DTO de respuesta. Las instantáneas HTML vigilan que no cambien.

## Goals / Non-Goals

**Goals:**

- Que la experiencia propia entre al sistema como dato de una persona y no como texto de la IA.
- Que un artículo sin la experiencia o los datos que necesita no pueda llegar a publicarse por descuido.
- Que todo lo que escribe la IA cumpla de salida las mismas reglas que el panel SEO usa para avisar.
- Que el reintento correctivo de la automatización y «Corregir con IA» del editor resuelvan los nuevos
  incumplimientos con el mismo mecanismo que ya existe.

**Non-Goals:**

- Mostrar el material de experiencia en el sitio público tal cual, o con un componente nuevo: el resultado
  público son bloques normales que una persona revisa.
- Elegir la plantilla por artículo desde el editor. La reescritura sigue usando la plantilla configurada;
  queda para un cambio posterior.
- Detectar experiencia inventada con un modelo de IA. Se usa una heurística determinista y probada.
- Corregir el contenido ya publicado. Es trabajo editorial con las herramientas que deja este cambio.

## Decisions

### 1. El material de experiencia vive en el artículo, no en la temática ni en los ajustes

Es un objeto de valor opcional del artículo (`ExperienceMaterial`) con: situación, problema, diagnóstico,
solución, resultado, lección, tipo de origen (`propia`, `lector`, `instalador`, `documento`, `calculadora`),
atribución, permiso confirmado, fecha del caso y fecha de la última edición.

- *Por qué:* la experiencia es de un caso concreto y lleva su permiso. Las temáticas de la automatización son
  textos efímeros que a veces descubre Serper. El flujo real es: la IA crea el borrador, una persona añade su
  caso en el editor y la IA lo integra.
- *Alternativa descartada:* un campo de notas por tema base en los ajustes de la automatización. Mezcla datos
  de casos con la configuración, no sirve para los artículos ya existentes y el permiso no tiene dónde vivir.
- Con origen `lector` o `instalador`, el permiso confirmado es obligatorio para usar el material. La
  validación vive en el objeto de valor, en el dominio.

### 2. El material es privado

No entra en el DTO de las vistas públicas, ni en el JSON-LD, ni en `SearchText`, ni en los sitemaps. Lo ven el
formulario del admin y, con límites, `articles_get` del MCP.

- **No se guarda en el historial de versiones.** Si alguien retira su permiso, vaciar el panel tiene que
  bastar (RGPD, art. 7.3 y 17): ni quedan copias ni restaurar una versión devuelve un permiso ya retirado.
  Restaurar conserva el material actual. Queda la copia de los artículos creados con «Reescribir con IA».
- **Por MCP** solo lo recibe quien puede escribir artículos, si el artículo está en borrador o en revisión y el
  material se puede usar. Si no se puede, recibe solo el motivo. Un agente no confirma permisos: lo que envíe
  en `permissionConfirmed` no cuenta; se conserva el que dio una persona mientras el caso no cambie.
- **Enlaces nuevos de la IA:** al corregir con material, el servidor no visita direcciones que no estaban en el
  artículo. Una de ellas podría llevar el caso escrito. Tampoco lo hace la validación automática que sigue a la
  corrección: salen como «sin comprobar» hasta que la persona pulsa «Validar». Se pasa la lista de los enlaces que ya
  estaban (`KnownLinks`), no la de los nuevos: el editor rehace el HTML, y un enlace nuevo escrito de forma rara se leía
  distinto después y pasaba por conocido.
- **Sin guardar, dura lo que la pestaña.** Los campos con `data-draft-private` van a `sessionStorage`, no a la copia de
  `localStorage`, y se borran al salir del panel (`Scripts/acceso`). Las demás pestañas los borran al pasar por la página de
  acceso o abrir otro artículo; una que se quede con el formulario abierto conserva lo escrito en pantalla, pero ya no lo
  guarda. Si la sesión caduca sin salir,
  no se borran, para poder recuperarlos. Algún navegador los restaura al reabrir una pestaña recién cerrada.
- **Datos personales reconocibles** (correo, teléfono, DNI o NIE, CUPS): el caso que lleve alguno no se envía a la IA ni se
  devuelve por MCP. En el texto del artículo son un aviso, porque el contacto de un organismo puede ser correcto. El
  aviso dice el tipo, nunca el dato. No se detectan nombres ni direcciones.

- *Por qué:* puede contener nombres o datos de lectores. Solo lo publicable (lo que la IA redacta a partir
  de él y una persona aprueba) llega al HTML.
- La atribución que se publica la escribe la persona en el campo «atribución» («Marta, lectora de Getafe»).
  El prompt solo puede usar ese texto para atribuir, nunca otros datos del material.

### 3. Las marcas pendientes van dentro del texto, y el dominio las bloquea

Una marca es un texto entre corchetes que empieza por `EXPERIENCIA PENDIENTE`, `DATO PENDIENTE` o
`FUENTE PENDIENTE`, seguido de dos puntos y una explicación. Por ejemplo:
`[EXPERIENCIA PENDIENTE: caso de una avería del inversor y cómo se resolvió]`. Un detector del dominio
(`Domain/Content/PendingMarkers`) las busca en todos los textos de los bloques. `Aprobar`, `Publicar` y
`Programar` lanzan `DomainValidationException` si queda alguna, con la lista de marcas.

- *Por qué en el texto:* el revisor la ve en el sitio exacto donde falta algo, funciona igual en borradores
  manuales, de la IA o del MCP, y no puede desincronizarse de lo que se publicaría.
- *Por qué en el dominio:* es una regla de negocio («no se publica contenido con huecos»), y así la cumplen
  el admin, el MCP y cualquier camino futuro sin repetirla.
- *Alternativa descartada:* un indicador booleano `ExperienciaPendiente`. Se puede quedar a `true` con el
  texto ya completo, o a `false` con el hueco todavía en el cuerpo.
- Bloquear también `Aprobar` evita que alguien apruebe un borrador con huecos pensando en rellenarlos
  después.
- Los artículos publicados no tienen marcas, así que la regla no los afecta. Si alguien intenta guardar una
  marca en un artículo publicado, `Publicar` ya no aplica, así que la regla se refuerza en
  `ValidarInvariantes` para el estado `Publicado` y `Programado`.

### 4. Integrar la experiencia reutiliza «Corregir con IA»

Cuando un artículo tiene una marca de experiencia pendiente y material válido, la validación del editor
añade una observación con el código `experience-pending`. El corrector recibe el material y sustituye cada
marca por una sección construida solo con él. Sin material, la observación pide a la persona que rellene el
panel, y el corrector tiene orden de dejar las marcas intactas.

En los artículos sin marca (los 70 actuales), el editor ofrece «Añadir hueco de experiencia», que inserta
un bloque con la marca donde la persona quiere el caso. Después se usa «Corregir con IA» como siempre.

- *Por qué:* el corrector ya trabaja sobre observaciones con referencia a bloques, conserva imágenes, FAQ y
  enlaces, y su resultado lo confirma la persona. Un botón nuevo con su propia tubería duplicaría todo eso.
- El reescritor también recibe el material: si existe, lo integra; si no, conserva las marcas.

### 5. Sin material no hay experiencia, y una heurística lo vigila

El prompt de los tres puntos de entrada prohíbe:

- presentar casos, instalaciones o personas como reales si no vienen en el material;
- escribir experiencia en primera persona del plural («instalamos», «medimos», «hemos probado»);
- inventar testimonios.

Los ejemplos ilustrativos se permiten si se presentan como hipotéticos («Supongamos una casa en…»).

Un detector de Application (`FabricatedExperienceDetector`) busca, solo cuando el artículo no tiene material
válido:

- verbos de experiencia en primera persona del plural;
- fórmulas de caso real («caso real», «según datos de la instalación», «nos contó», «un lector»);
- un sujeto concreto con un año pasado y un verbo de instalación («una vivienda en Madrid instaló … en
  2022»).

En la automatización, cada coincidencia es un error de validación que va al reintento correctivo con la cita
exacta. En el editor es un aviso, porque una persona puede estar escribiendo su propia experiencia.

- *Por qué una heurística y no otro modelo:* es barata, determinista y se prueba con los textos reales de la
  auditoría (el artículo de rentabilidad debe dispararla). Un falso positivo en la automatización termina,
  como mucho, en «pendiente de confirmación», donde una persona decide.

### 6. «Exigir experiencia propia» es un ajuste de la automatización, activado por defecto

Con `RequireExperience = true` y sin material (el caso normal en la automatización), el generador debe
incluir exactamente una sección con una marca `[EXPERIENCIA PENDIENTE: …]` que describa qué caso haría falta.
El validador exige esa marca. Cada artículo automático llega así a revisión con su hueco, y no se puede
aprobar sin una experiencia real.

Con el ajuste desactivado no se añade ninguna marca, pero sigue prohibido inventar experiencia.

### 7. Plantilla `case` («Caso práctico»)

Es una entrada nueva en `ParagraphStyleDefaults` (perfil de párrafo de 40 a 90 palabras, máximo 2 seguidos),
en `DescribeTemplate` y en el selector del formulario de automatización. Estructura: respuesta corta → la
situación → el problema → el diagnóstico → la solución → el resultado → la lección → para quién sirve.

Sin material, las secciones de caso se sustituyen por una sola marca de experiencia pendiente, y el resto (la
explicación general) se redacta con normalidad.

### 8. Reglas del panel SEO compartidas, no copiadas

`GeneratedArticleValidator` llama a `SeoRules.MinTitle`, `SeoRules.MaxTitle`, `SearchSnippet.Title(title +
SeoRules.TitleSuffix)`, `SeoRules.MinSummary` y `SeoRules.MaxSummary`. Los prompts escriben los mismos números
leyéndolos de esas constantes.

- En la generación, el corte con el sufijo es un **error**, aunque en el panel sea información. Acortar un
  título es trivial para la IA, y de los 36 títulos de 65 caracteres o menos, 30 no caben con el sufijo.
- El **resumen es la metadescripción.** Se quita `metaDescription` de lo que se pide en el JSON y de lo que se
  exige al validar. La propiedad se mantiene en `GeneratedArticle` como opcional e ignorada, para poder leer
  los borradores pendientes de decisión que ya están guardados (`DraftJson`).

### 9. Palabra clave: se prohíbe la repetición en vez de fijar una densidad

La consigna de densidad se sustituye por: palabra clave en el título, en la introducción y donde sea natural,
sin repetir la frase exacta. El validador cuenta las apariciones de la frase exacta, sin distinguir mayúsculas
ni tildes, de la palabra clave principal (o del título si no hay palabra clave y tiene 3 o más palabras
significativas). Es un error si supera `max(4, palabras / 300)`. Con 1.700 palabras el límite es 5; la
auditoría encontró de 8 a 11.

### 10. Cifras sin fuente: aviso, nunca error

Un detector marca los bloques con importes en euros, porcentajes o €/kWh sin ningún enlace en el bloque. En
las tablas, cuenta el enlace del bloque anterior o siguiente. Sale como aviso en la validación del editor y en
la decisión pendiente de la automatización, nunca bloquea.

- *Por qué no bloquea:* hay cifras que no necesitan enlace (ejemplos hipotéticos, cálculos del propio
  artículo). La revisión humana es la que decide; el aviso le dice dónde mirar.

### 11. Contexto del sitio y valores por defecto

- El mensaje de sistema pasa a describir un portal de divulgación en español de España sobre energía solar,
  baterías y autoconsumo para hogares y autónomos, con precios en euros y normativa española. Si una fuente es
  de otro país, hay que decirlo y no extrapolar precios, ayudas ni tensiones de red.
- El tono «amigable» añade cuatro reglas: empieza por la respuesta, no anuncies el tono ni el estilo, no abras
  con «Descubre…», «Analizamos…» ni «Te explicamos…», y usa tuteo con frases cortas.
- Los valores por defecto de `AutomationSettings` pasan a `Tone = "amigable"`, `Country = "es"` y
  `RequireExperience = true`. Mongo solo los aplica a documentos sin ese campo: **los ajustes ya guardados en
  producción no cambian.** El tono se cambia en el admin (acción C15 de la auditoría). `RequireExperience` no
  existe todavía en ningún documento, así que empieza activado en todos.

## Risks / Trade-offs

- [Más reintentos y gasto de tokens por las reglas de título, resumen y repetición] → Las reglas van en el
  primer prompt, no solo en la corrección. Si se agotan los intentos, el artículo queda pendiente de
  confirmación (comportamiento actual). Las pruebas cubren que el aviso de corrección cita la regla exacta.
- [Falsos positivos del detector de experiencia inventada, por ejemplo «comprobamos» en un sentido
  genérico] → Lista de patrones cerrada y probada contra los 70 artículos actuales. En el editor solo avisa.
  En la automatización termina en una decisión humana.
- [Datos personales de lectores en el material] → El material no sale del admin ni del MCP. El permiso es
  obligatorio con origen `lector` o `instalador`. `security-reviewer` revisa el cambio, sobre todo la
  exposición en `articles_get` a claves MCP de solo lectura (ver la pregunta abierta).
- [Una persona escribe a mano un texto entre corchetes que coincide con una marca] → El formato exige la
  palabra `PENDIENTE` en mayúsculas y los dos puntos; el mensaje de error dice qué texto bloquea.
- [Las piezas compartidas de prompt cambian también el reescritor y el corrector] → Es lo que se busca. Las
  pruebas de prompt de los tres se actualizan en el mismo grupo de tareas.

## Migration Plan

1. Desplegar como siempre (sin migración de datos: `AutoMap` e `IgnoreExtraElements`).
2. Tras el despliegue, en `/admin` → Automatización: comprobar que «Exigir experiencia propia» está activo y
   elegir el tono «amigable».
3. Volver a activar la automatización solo después de probar una corrida manual y revisar el borrador
   resultante.
4. **Vuelta atrás:** revertir el despliegue. El campo del material queda guardado e ignorado por la versión
   anterior; las marcas pendientes quedan como texto en los borradores y no se pueden publicar sin borrarlas a
   mano, que es el comportamiento seguro.

## Open Questions

Ninguna. Quién ve el material por MCP se decidió en la revisión de seguridad (decisión 2).
