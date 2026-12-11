# Spec Delta

## Purpose

Encontrar, describir y limpiar las imágenes y los documentos del sitio sin romper lo publicado.

## ADDED Requirements

### Requirement: Dónde se usa

La biblioteca SHALL enseñar todos los contenidos que usan un medio, en cualquier estado, y el lugar.

#### Scenario: Imagen en una página informativa

- **WHEN** una imagen está solo en el cuerpo de una página
- **THEN** aparece como usada en esa página, en el cuerpo

#### Scenario: Portada puesta por URL

- **WHEN** la portada de un artículo es la URL de cualquier variante de la imagen
- **THEN** aparece como usada en ese artículo, en la portada

#### Scenario: Foto de autor

- **WHEN** la foto de un autor es una variante de la imagen
- **THEN** aparece como usada en ese autor

#### Scenario: Documento enlazado

- **WHEN** el texto de un artículo o de una página enlaza la descarga de un documento
- **THEN** aparece como usado, en un enlace

#### Scenario: Enlace relativo

- **WHEN** el texto enlaza un documento o una imagen con una ruta sin barra inicial («documentos/descargar/…», «../uploads/…»)
- **THEN** cuenta como uso igual que la ruta con barra; un enlace «mailto:», «tel:» o un ancla no cuenta

#### Scenario: Muchos artículos

- **WHEN** el artículo que usa el medio es el más antiguo de cientos
- **THEN** aparece igual

### Requirement: Borrado seguro

Un medio en uso SHALL NOT borrarse, desde ninguna pantalla.

#### Scenario: Borrar una imagen publicada

- **WHEN** se intenta borrar una imagen que está en un artículo
- **THEN** no se borra y se dice dónde está

#### Scenario: Borrado masivo

- **WHEN** se borran varias y solo algunas están libres
- **THEN** se borran las libres y se informa de las demás una por una

#### Scenario: Solo en el historial

- **WHEN** un medio solo aparece en versiones antiguas
- **THEN** se avisa de cuántas antes de confirmar y se puede borrar
- **AND** la ficha de un medio que está en uso no cuenta versiones: no se puede borrar

#### Scenario: Borrado masivo con historial

- **WHEN** se van a borrar varios medios y algunos de los que se borrarían aparecen en versiones antiguas
- **THEN** la confirmación dice cuántos de la selección aparecen en versiones antiguas, con una sola lectura del historial
- **AND** si el historial no se puede leer, se dice y no se pregunta ni se borra nada

#### Scenario: Borrado masivo de muchos

- **WHEN** se borran muchos medios a la vez
- **THEN** el uso se lee una vez por lote y se vuelve a leer antes de borrar cada cinco, no por cada elemento
- **AND** un medio que alguien empezó a usar justo entre dos lecturas puede borrarse todavía: la ventana es la de unos pocos borrados

#### Scenario: Fecha de los artículos

- **WHEN** se borra o se edita un medio
- **THEN** ningún artículo cambia su fecha de actualización

### Requirement: Texto alternativo

El texto alternativo SHALL escribirlo una persona.

#### Scenario: Guardar sin texto alternativo

- **WHEN** se guardan los datos de una imagen con el texto alternativo vacío o igual al nombre del archivo
- **THEN** se rechaza y se explica por qué

#### Scenario: Subir sin describir

- **WHEN** se sube una imagen sin texto alternativo
- **THEN** se guarda sin él y aparece en el filtro «Sin texto alternativo»

#### Scenario: Texto propio del artículo

- **WHEN** el bloque de imagen tiene un texto alternativo escrito y la biblioteca otro
- **THEN** la página pública usa el del bloque

#### Scenario: Imagen renombrada

- **WHEN** una imagen se renombra y el bloque conserva como texto el nombre con el que se subió
- **THEN** ese texto sigue contando como automático: gana el de la biblioteca si lo escribió una persona, y si no, la imagen sale en «Sin texto alternativo»

#### Scenario: Elegir una imagen antigua

- **WHEN** se elige en la biblioteca una imagen cuyo texto es su nombre de archivo
- **THEN** el bloque queda con el texto vacío y obliga a escribirlo

### Requirement: Subida íntegra

Una subida SHALL dejar la biblioteca y el almacenamiento en el mismo estado, salga bien o mal.

#### Scenario: Artículo no válido

- **WHEN** se sube una imagen con un identificador de artículo que no es válido
- **THEN** se rechaza con un mensaje claro y no queda ningún archivo en el almacenamiento

#### Scenario: Fallo a mitad de la subida

- **WHEN** falla el guardado de los datos después de subir las variantes
- **THEN** las variantes ya subidas se borran y el error no enseña detalles internos

#### Scenario: Nombre visible de un documento

- **WHEN** se guarda un documento con una barra en el nombre («RD 244/2019»)
- **THEN** el nombre se conserva entero; con el nombre vacío se rechaza en ese campo
- **AND** el archivo se descarga con un guion en lugar de la barra y siempre con su extensión, aunque el nombre lleve puntos

### Requirement: Punto focal

El punto focal SHALL decidir qué parte se ve cuando el sitio recorta la imagen.

#### Scenario: Con punto focal

- **WHEN** la portada de un artículo tiene punto focal en 30 % y 20 %
- **THEN** su tarjeta lleva esa posición

#### Scenario: Sin punto focal

- **WHEN** no se ha elegido
- **THEN** el HTML público no cambia

### Requirement: Etiquetas y filtros

La biblioteca SHALL filtrar por texto, etiqueta, almacenamiento, uso y falta de texto alternativo.

#### Scenario: Volver a un filtro

- **WHEN** se recarga la página con un filtro y una página elegidos
- **THEN** se conservan

### Requirement: Permisos del selector

El selector SHALL ofrecer solo lo que el rol puede hacer.

#### Scenario: Autor

- **WHEN** una persona con rol Autor abre el selector
- **THEN** puede elegir y subir, pero no renombrar ni borrar
