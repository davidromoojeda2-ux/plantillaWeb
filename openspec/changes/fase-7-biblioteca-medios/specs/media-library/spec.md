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
