# Spec Delta

## Purpose

Garantiza que ningún artículo generado con IA se publique ni se programe sin la aprobación de una persona, y permite programar su publicación al aprobarlo.

## ADDED Requirements

### Requirement: Artículos de IA en revisión

La automatización SHALL crear los artículos generados con IA en estado `EnRevision`, con origen `Ia` y la publicación que habría aplicado (inmediata o en una fecha) guardada como propuesta, sin publicarlos ni programarlos.

#### Scenario: Publicación automática activada

- **WHEN** la automatización genera un artículo con `AutoPublish` activado
- **THEN** el artículo queda `EnRevision` con la propuesta de publicación inmediata y no es visible en el sitio público

#### Scenario: Hora de publicación configurada

- **WHEN** la automatización genera un artículo con hora de publicación configurada
- **THEN** el artículo queda `EnRevision` con esa fecha como propuesta y no se programa

### Requirement: Publicación solo tras aprobar

Un artículo de origen `Ia` sin revisar SHALL rechazar las transiciones a `Publicado` y `Programado` y el publicador de programados no SHALL publicarlo.

#### Scenario: Intento de publicar sin aprobar

- **WHEN** alguien intenta publicar o programar un artículo de IA que no ha sido aprobado
- **THEN** la operación falla con un error de validación que indica que necesita revisión

### Requirement: Aprobación con programación

Al aprobar un artículo en revisión, la persona SHALL poder publicarlo ya, programarlo en una fecha futura (por defecto la propuesta) o dejarlo como borrador revisado; la aprobación SHALL registrar quién y cuándo.

#### Scenario: Aprobar y programar

- **WHEN** una persona aprueba un artículo en revisión eligiendo programarlo para una fecha futura
- **THEN** el artículo queda `Programado` en esa fecha, con revisor y fecha de revisión registrados, y se publica cuando llega la fecha

#### Scenario: Fecha pasada

- **WHEN** una persona elige programar en una fecha que ya pasó
- **THEN** la aprobación falla con un error de validación y el artículo sigue en revisión

### Requirement: Programar desde el formulario

El formulario del artículo SHALL ofrecer el estado `Programado` con fecha y hora para artículos manuales o ya revisados.

#### Scenario: Programar un artículo revisado

- **WHEN** se guarda un artículo revisado con estado `Programado` y una fecha futura
- **THEN** el artículo queda programado para esa fecha
