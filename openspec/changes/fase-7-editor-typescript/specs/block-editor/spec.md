# Spec Delta

## Purpose

Edición por bloques del cuerpo de artículos y páginas, y su contrato con el servidor.

## ADDED Requirements

### Requirement: Contrato con el servidor

El editor SHALL leer y escribir los tipos de bloque y las propiedades que define el servidor, ni más ni menos.

#### Scenario: Abrir y guardar sin tocar nada

- **WHEN** se abre un artículo con todos los tipos de bloque y se guarda sin cambios
- **THEN** el cuerpo enviado contiene los mismos bloques, en el mismo orden y con los mismos datos

#### Scenario: El servidor cambia un bloque

- **WHEN** cambia una propiedad o un tipo de bloque en el servidor y no se regeneran los tipos del editor
- **THEN** una prueba falla y dice cómo regenerarlos

#### Scenario: Tipo de bloque sin editor

- **WHEN** el servidor define un tipo de bloque que el editor no sabe editar
- **THEN** la comprobación de tipos falla

### Requirement: Cambios que se pueden deshacer

Insertar, quitar, mover, duplicar, convertir y sustituir bloques SHALL poder deshacerse y rehacerse.

#### Scenario: Quitar un bloque con contenido

- **WHEN** se quita un bloque con contenido y se confirma
- **THEN** desaparece, se ofrece deshacerlo y al deshacer vuelve igual

#### Scenario: Conversión con pérdida

- **WHEN** se convierte en otro tipo una tabla, una imagen o un documento con datos
- **THEN** se avisa de lo que se pierde antes de hacerlo

#### Scenario: Corrección con IA

- **WHEN** la corrección con IA sustituye el cuerpo
- **THEN** se puede volver al cuerpo anterior

### Requirement: Texto seguro

El editor SHALL admitir en el texto solo el formato que acepta el servidor.

#### Scenario: Contenido con scripts

- **WHEN** el texto incluye `<script>`, atributos de evento o enlaces `javascript:`
- **THEN** no llegan al lienzo ni al cuerpo enviado

### Requirement: Límites

El editor SHALL respetar los límites de bloques, elementos de lista, filas y columnas configurados en el servidor, y avisar al alcanzarlos.

#### Scenario: Máximo de bloques

- **WHEN** el cuerpo ya tiene el máximo de bloques
- **THEN** no se añade otro y se avisa

### Requirement: Observaciones de la validación

El editor SHALL marcar los bloques señalados por la validación y quitar la marca al editarlos.

#### Scenario: Observación en un bloque

- **WHEN** la validación señala el segundo bloque
- **THEN** ese bloque muestra la observación hasta que se edita
