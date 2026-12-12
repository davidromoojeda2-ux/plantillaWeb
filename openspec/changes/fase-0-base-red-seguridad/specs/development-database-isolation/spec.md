# Spec Delta

## Purpose

Impide que el entorno local o de pruebas lea o modifique la base de datos de producción por error.

## ADDED Requirements

### Requirement: Marca de entorno en la base de datos

Cada base de datos SHALL guardar en la colección `_environment` un documento que indica si es de producción o de desarrollo. La aplicación en `Production` SHALL marcar su base como producción al arrancar.

#### Scenario: Arranque en producción

- **WHEN** la aplicación arranca en el entorno `Production`
- **THEN** la base queda marcada como `production`

### Requirement: Bloqueo fuera de producción

Fuera de `Production`, la aplicación SHALL comprobar la marca **antes** de crear índices, migrar o sembrar datos, y SHALL negarse a arrancar si la base está marcada como `production`, o si no tiene marca y contiene datos.

#### Scenario: Desarrollo contra producción

- **WHEN** la aplicación arranca en `Development` contra una base marcada como `production`
- **THEN** el arranque se detiene con un mensaje que explica cómo usar una base de desarrollo
- **AND** no se escribe nada en esa base

#### Scenario: Base sin marca con datos

- **WHEN** la aplicación arranca en `Development` contra una base sin marca que contiene documentos
- **THEN** el arranque se detiene sin escribir nada

#### Scenario: Base vacía

- **WHEN** la aplicación arranca en `Development` contra una base vacía
- **THEN** la base se marca como `development` y el arranque continúa

#### Scenario: Copia de producción para desarrollo

- **WHEN** una base sin marca contiene una copia de datos y se arranca una vez con `MongoDB:ClaimAsDevelopment=true`
- **THEN** la base se marca como `development` y el arranque continúa
- **AND** esa opción no tiene efecto sobre una base ya marcada como `production`
