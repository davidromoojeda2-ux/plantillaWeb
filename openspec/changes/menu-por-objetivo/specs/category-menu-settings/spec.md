# Spec Delta

## Purpose

Permitir que el equipo editorial decida dónde y cómo aparece cada categoría en el menú.

## ADDED Requirements

### Requirement: Grupo y texto del menú

Una categoría principal SHALL poder tener un grupo del menú, elegido de una lista fija, y un texto del menú de hasta 70 caracteres. Los dos son opcionales.

#### Scenario: Guardar

- **WHEN** una persona con permiso guarda el grupo y el texto de una categoría
- **THEN** el menú del sitio los muestra en la siguiente visita, sin esperar a que caduque la caché

#### Scenario: Texto demasiado largo

- **WHEN** el texto supera los 70 caracteres
- **THEN** la categoría no se guarda y se explica el límite

#### Scenario: Grupo desconocido

- **WHEN** se envía un grupo que no está en la lista
- **THEN** la categoría no se guarda y se indica el error

#### Scenario: Descripción intacta

- **WHEN** se guarda el texto del menú
- **THEN** no cambian la descripción ni la metadescripción de la categoría

### Requirement: Solo en categorías principales

Las subcategorías no SHALL tener grupo ni texto del menú.

#### Scenario: Convertir en subcategoría

- **WHEN** una categoría con grupo pasa a depender de otra
- **THEN** se guarda sin grupo ni texto del menú

### Requirement: Mismos datos desde los dos formularios

La pantalla de categorías y la ventana de categorías del editor de artículos SHALL mostrar y conservar los dos campos.

#### Scenario: Guardar desde el editor de artículos

- **WHEN** se cambia el orden de una categoría desde la ventana del editor
- **THEN** conserva su grupo y su texto del menú
