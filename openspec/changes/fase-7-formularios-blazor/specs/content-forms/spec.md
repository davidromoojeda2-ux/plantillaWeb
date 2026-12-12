# Spec Delta

## Purpose

Escribir y publicar artículos y páginas sin perder trabajo ni cambiar lo público sin querer.

## ADDED Requirements

### Requirement: Dirección pública estable

La dirección SHALL cambiar solo si alguien la escribe o si el contenido nunca se ha publicado.

#### Scenario: Cambiar el título de algo publicado

- **WHEN** se cambia el título de un artículo publicado y se guarda
- **THEN** conserva su dirección

#### Scenario: Artículo nuevo

- **WHEN** se escribe el título de un artículo nuevo
- **THEN** la dirección sale del título hasta que alguien la escribe a mano

#### Scenario: Dirección no válida

- **WHEN** se guarda una dirección nueva con espacios, mayúsculas o barras
- **THEN** se rechaza junto al campo

#### Scenario: Dirección antigua

- **WHEN** se guarda un contenido cuya dirección no cumple el formato y no se ha cambiado
- **THEN** se guarda

### Requirement: No perder lo escrito

El formulario SHALL conservar lo escrito ante un error, un corte o una salida accidental.

#### Scenario: Error al guardar

- **WHEN** el guardado se rechaza
- **THEN** el formulario conserva todo y enseña cada error junto a su campo

#### Scenario: Corte de conexión

- **WHEN** se pierde la conexión con cambios sin guardar y se vuelve a abrir el formulario
- **THEN** se ofrece recuperar la copia local

#### Scenario: Salir con cambios

- **WHEN** se cierra la pestaña con cambios en cualquier campo
- **THEN** el navegador avisa

#### Scenario: Escribir mientras se guarda

- **WHEN** se sigue escribiendo mientras el servidor guarda
- **THEN** lo escrito después sigue contando como cambio sin guardar, con su copia local

#### Scenario: Guardar con una copia por decidir

- **WHEN** se guarda sin haber recuperado ni descartado la copia local
- **THEN** la copia se puede seguir recuperando, el aviso dice que es anterior a lo guardado y lo que se escribe después vuelve a tener copia

#### Scenario: Recuperar una copia antigua

- **WHEN** se recupera una copia de un artículo que se guardó después o que está en revisión
- **THEN** vuelve lo escrito, pero el estado y la fecha siguen siendo los actuales

### Requirement: Edición simultánea

El formulario SHALL avisar si el contenido cambió desde que se abrió.

#### Scenario: Otra persona guardó antes

- **WHEN** se guarda sobre una versión más nueva
- **THEN** no se guarda, se avisa y se puede ver lo nuevo o guardar encima

#### Scenario: Guardar encima de algo ya publicado

- **WHEN** otra persona publicó el artículo y se guarda encima sin haber tocado el estado
- **THEN** cambia el texto y el artículo sigue publicado

#### Scenario: Aprobar de todas formas

- **WHEN** el artículo cambió desde que se abrió y se aprueba de todas formas
- **THEN** se aprueba el texto que se ve en pantalla, o se avisa si otra persona ya lo revisó y, si ya no se puede editar, el formulario se cierra

#### Scenario: Guardar encima de algo recién publicado

- **WHEN** la dirección seguía al título y otra persona publica el artículo antes de guardar encima
- **THEN** se conserva la dirección que ya es pública

#### Scenario: Agentes y tareas

- **WHEN** guardan el worker, una herramienta MCP o el historial
- **THEN** funcionan como antes

### Requirement: Campos que no se ven

Guardar SHALL conservar los datos que el formulario no enseña.

#### Scenario: Etiquetas e imágenes

- **WHEN** se abre un artículo con etiquetas e imágenes en el cuerpo y se guarda
- **THEN** conserva las etiquetas y la lista de imágenes coincide con el cuerpo y la portada

#### Scenario: Portada sin URL

- **WHEN** un artículo tiene portada de la biblioteca sin URL escrita y se guarda sin tocarla
- **THEN** sigue sin URL escrita

#### Scenario: Subcategoría borrada

- **WHEN** se abre y se guarda un artículo cuya subcategoría ya no existe
- **THEN** conserva su categoría

#### Scenario: Documento del cuerpo

- **WHEN** se quita el bloque de un documento que solo estaba en el cuerpo y se guarda
- **THEN** deja de estar adjunto y se dice al guardar; si se marca en «Elegir documentos», se queda adjunto

#### Scenario: Documento adjuntado a mano

- **WHEN** un documento adjuntado a mano también se pone en el cuerpo y luego se quita su bloque
- **THEN** sigue adjunto

#### Scenario: Destacado

- **WHEN** se marca un artículo como destacado con su formulario abierto y después se guarda el formulario
- **THEN** sigue destacado

### Requirement: Aprobación

Un artículo en revisión SHALL publicarse solo con una decisión explícita de una persona con permiso.

#### Scenario: Sin decisión

- **WHEN** se aprueba sin elegir qué hacer
- **THEN** no se publica y se pide elegir; ninguna opción viene marcada, aunque la automatización proponga una

#### Scenario: Con cambios sin guardar

- **WHEN** se aprueba con cambios sin guardar
- **THEN** se avisa antes de continuar

### Requirement: Permisos por campo

El formulario SHALL enseñar a cada rol solo lo que puede hacer, y la capa de aplicación SHALL comprobarlo.

#### Scenario: Autor

- **WHEN** una persona con rol Autor edita su borrador
- **THEN** puede guardarlo como borrador o enviarlo a revisión, y no ve opciones de publicación

#### Scenario: Reescribir un artículo ajeno

- **WHEN** una persona con rol Autor pide reescribir con IA un artículo que no puede abrir
- **THEN** se rechaza

### Requirement: Páginas fijas

Las páginas fijas SHALL conservar su dirección.

#### Scenario: Cambiar la dirección de una página fija

- **WHEN** se intenta cambiar la dirección de Quiénes somos, Contacto, la política de privacidad o la de cookies
- **THEN** no se puede y se explica; tampoco se pueden eliminar

#### Scenario: Sin subtítulo

- **WHEN** se guarda una página sin subtítulo
- **THEN** se guarda

### Requirement: Revisión con IA

La validación, la corrección y la reescritura con IA SHALL ayudar sin guardar ni publicar nada por su cuenta.

#### Scenario: Corregir con IA

- **WHEN** se corrige un artículo con IA
- **THEN** el título, el resumen y el cuerpo corregidos quedan en pantalla sin guardar, el cuerpo se puede deshacer y los cambios de enlaces se confirman aparte

#### Scenario: Escribir mientras la IA corrige

- **WHEN** se sigue escribiendo mientras la IA trabaja
- **THEN** se pregunta antes de sustituir lo escrito

#### Scenario: Validar mientras se escribe

- **WHEN** se sigue escribiendo mientras se valida o después de validar
- **THEN** el resultado avisa de que es de una versión anterior y no marca bloques que ya pueden haber cambiado

#### Scenario: Reescribir con IA

- **WHEN** se reescribe un artículo con cambios sin guardar
- **THEN** se avisa de que la IA usa la versión guardada y de que el resultado es otro artículo en revisión
