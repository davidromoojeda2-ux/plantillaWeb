# Spec Delta

## Purpose

Qué puede hacer cada rol del panel.

## ADDED Requirements

### Requirement: Permisos en la capa de aplicación

Toda operación de escritura del panel SHALL comprobar el permiso en la capa de aplicación y denegar por defecto a un actor sin identificar.

#### Scenario: Petición directa

- **WHEN** un autor envía a mano la petición de borrar un artículo
- **THEN** se rechaza y el artículo sigue existiendo

### Requirement: Autores

Un autor SHALL editar solo artículos propios sin publicar, y SHALL entregarlos enviándolos a revisión.

#### Scenario: Publicar sin permiso

- **WHEN** un autor guarda un artículo con el estado «Publicado»
- **THEN** se rechaza

#### Scenario: Artículo ajeno

- **WHEN** un autor guarda cambios en el artículo de otra persona
- **THEN** se rechaza

### Requirement: Revisores

Un revisor SHALL poder editar y aprobar artículos en revisión y moderar comentarios, y nada más.

#### Scenario: Aprobar y publicar

- **WHEN** un revisor aprueba un artículo en revisión con «publicar ahora»
- **THEN** el artículo se publica
