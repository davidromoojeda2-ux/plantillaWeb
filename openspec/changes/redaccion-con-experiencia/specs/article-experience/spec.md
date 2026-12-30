# Spec Delta

## Purpose

Garantiza que la experiencia propia de los artículos (casos reales, problemas descubiertos y cómo se
resolvieron) la aporta una persona, que la IA solo la redacta a partir de ese material y que ningún artículo
con huecos de experiencia o de datos se aprueba ni se publica.

## ADDED Requirements

### Requirement: Material de experiencia del artículo

El sistema SHALL permitir guardar en cada artículo un material de experiencia opcional con: situación,
problema, diagnóstico, solución, resultado, lección, origen (propia, lector, instalador, documento o
calculadora), atribución publicable, permiso confirmado y fecha del caso. El material MUST poder editarse
desde el formulario del artículo y desde las herramientas MCP de crear y editar borradores.

#### Scenario: Una editora añade un caso real a un borrador

- **WHEN** una editora rellena el panel «Experiencia propia» de un borrador con la situación, el problema, la
  solución, el resultado, el origen «propia» y la atribución, y guarda
- **THEN** el material queda guardado en el artículo y se muestra al volver a abrirlo

#### Scenario: Material enviado por MCP

- **WHEN** un agente crea o edita un borrador por MCP con un material de experiencia
- **THEN** el material se guarda en el artículo, que queda «En revisión» como cualquier edición por MCP

#### Scenario: Artículos anteriores sin material

- **WHEN** se abre un artículo guardado antes de este cambio
- **THEN** se muestra sin material de experiencia y se puede editar y publicar como hasta ahora

### Requirement: Permiso para casos de terceros

Cuando el origen del material es «lector» o «instalador», el sistema MUST exigir el permiso confirmado para
considerarlo utilizable. Un material sin el permiso que necesita MUST NOT llegar a la IA.

#### Scenario: Caso de un lector sin permiso

- **WHEN** alguien guarda un material con origen «lector» sin marcar el permiso confirmado
- **THEN** el sistema no lo acepta como material utilizable e indica que falta el permiso del lector

#### Scenario: Corregir con IA con un material sin permiso

- **WHEN** una editora usa «Corregir con IA» en un artículo cuyo material de origen «instalador» no tiene el
  permiso confirmado
- **THEN** la petición a la IA no incluye el material y las marcas de experiencia pendiente se conservan

#### Scenario: Un agente marca el permiso

- **WHEN** un agente envía por MCP un material de origen «lector» con el permiso confirmado
- **THEN** el material se guarda sin permiso, y no se puede usar hasta que una persona lo confirme en el admin

#### Scenario: El lector retira su permiso

- **WHEN** una editora vacía el panel «Experiencia propia» y guarda, y después restaura una versión anterior
- **THEN** el historial no contiene el material y la restauración no lo recupera

### Requirement: El material de experiencia es privado

El material de experiencia MUST NOT aparecer en las páginas públicas, en los datos estructurados, en los
sitemaps, en la búsqueda pública ni en ningún otro recurso público. Solo MUST llegar al público el texto de los
bloques del artículo que una persona apruebe. La única parte del material que la IA MAY citar en el texto es
la atribución publicable.

#### Scenario: Página pública de un artículo con material

- **WHEN** un visitante abre un artículo publicado que tiene material de experiencia
- **THEN** la página muestra solo los bloques del artículo, y su HTML no contiene los campos del material

#### Scenario: Atribución en el texto generado

- **WHEN** la IA redacta una sección a partir de un material con atribución «Marta, lectora de Getafe»
- **THEN** el texto atribuye el caso con esa atribución y no incluye otros datos personales del material

### Requirement: Datos personales en el caso y en el texto

Un material que contenga un correo electrónico, un teléfono, un DNI o NIE o un CUPS MUST NOT enviarse a la IA ni
devolverse por MCP, y el panel MUST decir qué tipo de dato sobra sin repetirlo. Lo escrito en el panel sin guardar MUST
quedar solo en su pestaña, y MUST borrarse de ella al salir del panel.

#### Scenario: Caso con un teléfono

- **WHEN** una editora escribe «Chalet de Marta, 612 345 678» en la situación
- **THEN** el panel pide quitar el teléfono y la IA no recibe el material hasta que se quite

#### Scenario: Salir sin guardar

- **WHEN** una editora escribe un caso, no lo guarda y sale del panel
- **THEN** el navegador no conserva ningún campo del caso, aunque sí la copia del título, el resumen y el cuerpo

#### Scenario: Salir con la sesión cerrada desde otra pestaña

- **WHEN** una editora sale del panel en una pestaña y pulsa «Salir» en otra donde tenía un caso sin guardar
- **THEN** la segunda pestaña tampoco conserva el caso

#### Scenario: Teléfono en el texto del artículo

- **WHEN** se valida un artículo cuyo cuerpo contiene un teléfono o un enlace `mailto:`
- **THEN** sale un aviso con el bloque y el tipo de dato, sin repetirlo, y se puede guardar

### Requirement: Enlaces nuevos tras corregir con un caso

El servidor MUST NOT visitar un enlace que la IA añadió con un caso privado delante hasta que una persona lo haya visto
y pida validar. Mientras tanto, la validación MUST avisar de que está sin comprobar.

#### Scenario: La IA añade un enlace al corregir

- **WHEN** la IA corrige un artículo con un caso y añade un enlace que no estaba
- **THEN** el panel lo muestra como «sin comprobar» y el servidor no lo visita hasta que se pulsa «Validar»

#### Scenario: Enlace nuevo escrito para que se lea de dos formas

- **WHEN** la IA añade un enlace con el `href` repetido, con entidades poco corrientes o con la forma `~//otra-web`
- **THEN** el servidor tampoco lo visita, aunque el editor lo reescriba antes de validar

### Requirement: Marcas de contenido pendiente

El sistema SHALL reconocer como marca pendiente un texto entre corchetes que empiece por «EXPERIENCIA
PENDIENTE», «DATO PENDIENTE» o «FUENTE PENDIENTE», seguido de dos puntos y una explicación, aunque falte el
corchete de cierre. Un artículo con al menos una marca pendiente en el título, el resumen o cualquiera de sus bloques MUST NOT poder aprobarse, publicarse ni programarse, por
ningún camino (admin, MCP ni automatización). El rechazo MUST indicar qué marcas quedan.

#### Scenario: Aprobar un artículo con un hueco de experiencia

- **WHEN** una revisora intenta aprobar un artículo que contiene «[EXPERIENCIA PENDIENTE: caso de una avería
  del inversor]»
- **THEN** el sistema rechaza la aprobación y muestra la marca que falta por resolver

#### Scenario: Publicar un borrador con un dato pendiente

- **WHEN** alguien intenta publicar o programar un borrador que contiene «[DATO PENDIENTE: precio medio con
  fuente]»
- **THEN** el sistema rechaza la operación y el artículo sigue sin publicarse

#### Scenario: Corchetes que no son una marca

- **WHEN** un artículo contiene un texto entre corchetes que no empieza por una de las tres fórmulas
- **THEN** el sistema no lo trata como marca pendiente y el artículo se publica con normalidad

#### Scenario: Aviso en el panel SEO

- **WHEN** un artículo tiene marcas pendientes
- **THEN** el panel SEO del editor y el resumen de salud del contenido muestran un aviso de contenido
  pendiente con el número de marcas

### Requirement: Añadir un hueco de experiencia desde el editor

El editor del artículo SHALL ofrecer una acción que inserte, en la posición elegida, un bloque con una marca
de experiencia pendiente, para preparar la integración de un caso en artículos que no la tienen.

#### Scenario: Preparar un artículo publicado para añadir un caso

- **WHEN** una editora pasa a borrador un artículo y usa «Añadir hueco de experiencia» después de la
  introducción
- **THEN** se inserta en esa posición un bloque con «[EXPERIENCIA PENDIENTE: …]» y el artículo no se puede
  volver a publicar hasta resolverlo

### Requirement: La IA redacta la experiencia solo a partir del material

Cuando un artículo tiene material de experiencia utilizable, la reescritura y la corrección con IA SHALL
redactar la experiencia exclusivamente con los datos del material. Deben sustituir cada marca de experiencia
pendiente por una sección con la situación, el problema, la solución, el resultado y la lección, sin añadir
hechos, cifras ni personas que no estén en el material. Cuando no hay material utilizable, la IA MUST dejar
intactas las marcas de experiencia pendiente.

#### Scenario: Corregir con IA un artículo con hueco y material

- **WHEN** una editora usa «Corregir con IA» en un artículo con una marca de experiencia pendiente y un
  material utilizable
- **THEN** la propuesta sustituye la marca por una sección redactada con los datos del material, y la editora
  la confirma antes de guardar

#### Scenario: Corregir con IA un artículo con hueco y sin material

- **WHEN** una editora usa «Corregir con IA» en un artículo con una marca de experiencia pendiente y sin
  material
- **THEN** la validación pide rellenar el panel «Experiencia propia» y la propuesta conserva la marca sin
  cambios

#### Scenario: La IA borra la marca sin escribir el caso

- **WHEN** hay material utilizable y la IA devuelve el artículo sin la marca y sin contar el caso
- **THEN** el sistema lo pide otra vez y, si persiste, repone la marca y avisa

#### Scenario: Reescribir con IA con material

- **WHEN** una editora usa «Reescribir con IA» en un artículo con material utilizable
- **THEN** el artículo reescrito incluye una sección de experiencia basada solo en el material

### Requirement: Prohibido inventar experiencia

Las instrucciones a la IA MUST prohibir presentar como reales casos, instalaciones, personas o testimonios
que no vengan en el material, y escribir experiencia en primera persona del plural sin material. Los ejemplos
ilustrativos MAY usarse si se presentan expresamente como hipotéticos.

#### Scenario: Instrucciones sin material

- **WHEN** el sistema prepara las instrucciones de generación, reescritura o corrección de un artículo sin
  material utilizable
- **THEN** las instrucciones prohíben presentar casos como reales y permiten solo ejemplos hipotéticos

### Requirement: Detección de experiencia inventada

Cuando el artículo no tiene material utilizable, el sistema SHALL detectar en el texto las fórmulas de
experiencia en primera persona o de caso real. En la automatización, cada coincidencia MUST ir al reintento
correctivo y, si persiste, dejar el artículo pendiente de confirmación. En el editor MUST mostrarse como
aviso.

#### Scenario: La automatización genera un caso sin origen

- **WHEN** la IA devuelve, para un artículo sin material, un texto como «Una vivienda unifamiliar en Madrid
  instaló 3 kWp en 2022. Según datos de la instalación…»
- **THEN** la validación lo rechaza citando la frase, y el reintento pide presentarlo como hipotético o
  quitarlo

#### Scenario: Ejemplo hipotético permitido

- **WHEN** el texto generado dice «Supongamos una casa en Madrid con 80 € de luz al mes…»
- **THEN** la validación no lo trata como experiencia inventada

#### Scenario: Noticia con nombre o con fuente

- **WHEN** el texto dice «La empresa Iberdrola instaló 500 MW en 2023» o cita la fuente con «según…»
- **THEN** la validación no lo trata como experiencia inventada

#### Scenario: Una persona escribe su propia experiencia en el editor

- **WHEN** una editora escribe «instalamos las placas en junio» en un artículo sin material y pulsa «Validar»
- **THEN** el sistema muestra un aviso para que añada el material o lo confirme, sin impedir guardar

### Requirement: Exigir experiencia propia en la automatización

La configuración de la automatización SHALL incluir la opción «Exigir experiencia propia», activada por
defecto. Con la opción activada, cada artículo generado sin material MUST incluir una única sección con una
marca de experiencia pendiente que describa el caso que haría falta, y la validación MUST rechazar el artículo
si falta esa marca. Con la opción desactivada, el artículo no lleva marca, pero sigue prohibido inventar
experiencia.

#### Scenario: Corrida con la opción activada

- **WHEN** la automatización genera un artículo con «Exigir experiencia propia» activada
- **THEN** el borrador llega «En revisión» con una sección «[EXPERIENCIA PENDIENTE: …]» y no se puede aprobar
  hasta sustituirla por un caso real

#### Scenario: Corrida con la opción desactivada

- **WHEN** la automatización genera un artículo con la opción desactivada
- **THEN** el borrador no contiene marcas de experiencia y la validación sigue rechazando la experiencia
  inventada

### Requirement: Plantilla «Caso práctico»

El sistema SHALL ofrecer la plantilla «Caso práctico», con la estructura: respuesta corta, situación, problema,
diagnóstico, solución, resultado, lección y para quién sirve. Sin material, las secciones del caso MUST
sustituirse por una única marca de experiencia pendiente, y el resto del artículo se redacta con normalidad.

#### Scenario: Elegir la plantilla en la automatización

- **WHEN** un administrador elige «Caso práctico» en la configuración y se genera un artículo sin material
- **THEN** el artículo explica el tema y deja una única marca de experiencia pendiente en lugar del caso

#### Scenario: Caso práctico con material

- **WHEN** se reescribe con la plantilla «Caso práctico» un artículo con material utilizable
- **THEN** el artículo sigue la estructura del caso con los datos del material
