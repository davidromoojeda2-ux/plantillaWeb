# Spec Delta

## Purpose

Ejecuta la automatización y la publicación programada como trabajos de Hangfire, en la web o en un proceso aparte según `Worker:Mode` (ADR-004).

## ADDED Requirements

### Requirement: Modo de ejecución

El sistema SHALL leer `Worker:Mode`. Con `InProcess` (valor por defecto) la web SHALL ejecutar los trabajos; con `External` la web SHALL solo encolarlos y el proceso `Worker` SHALL ejecutarlos.

#### Scenario: Modo por defecto

- **WHEN** la web arranca sin `Worker:Mode`
- **THEN** ejecuta los trabajos recurrentes como antes de este cambio

#### Scenario: Worker externo

- **WHEN** la web arranca con `Worker:Mode=External` y el worker está en marcha
- **THEN** «Ejecutar ahora» encola la corrida y la ejecuta el worker

### Requirement: Publicación de programados

El sistema SHALL publicar cada minuto los artículos programados cuya fecha haya vencido, esté o no habilitada la automatización.

#### Scenario: Automatización deshabilitada

- **WHEN** la automatización está deshabilitada y vence la fecha de un artículo programado
- **THEN** el artículo se publica en el minuto siguiente

### Requirement: Corrida programada

El sistema SHALL comprobar cada minuto si toca una corrida: automatización habilitada, no pausada, con temáticas base y transcurrida la frecuencia desde el inicio de la última corrida guardada. Las corridas no SHALL reintentarse automáticamente.

#### Scenario: Frecuencia cumplida

- **WHEN** la frecuencia es de 60 minutos y la última corrida empezó hace 61
- **THEN** se inicia una corrida programada

#### Scenario: Pausada

- **WHEN** la automatización está pausada
- **THEN** no se inicia ninguna corrida programada

### Requirement: Panel de trabajos

El panel de Hangfire SHALL estar en `/admin/trabajos` y SHALL exigir una sesión del admin.

#### Scenario: Sin sesión

- **WHEN** alguien sin sesión abre `/admin/trabajos`
- **THEN** no ve el panel
