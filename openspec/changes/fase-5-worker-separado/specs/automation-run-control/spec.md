# Spec Delta

## Purpose

Controla la corrida de automatización aunque se ejecute en otro proceso: una sola a la vez, detenible desde el admin y con progreso en vivo.

## ADDED Requirements

### Requirement: Una corrida a la vez

El sistema SHALL impedir dos corridas simultáneas en cualquier combinación de procesos mediante un bloqueo en MongoDB que caduca si el proceso que lo tiene se detiene.

#### Scenario: Dos peticiones

- **WHEN** hay una corrida en curso y llega otra (manual o programada)
- **THEN** la segunda termina sin generar nada

#### Scenario: Proceso caído

- **WHEN** el proceso que tenía el bloqueo se detiene sin liberarlo
- **THEN** el bloqueo caduca y la siguiente corrida puede empezar

### Requirement: Detener

«Detener» SHALL cancelar la corrida en curso aunque la ejecute otro proceso; la corrida SHALL quedar con estado `Detenido`.

#### Scenario: Corrida en el worker

- **WHEN** la persona pulsa «Detener» en la web y la corrida está en el worker
- **THEN** la corrida se detiene en unos segundos y queda `Detenido`

### Requirement: Progreso en vivo

Cada cambio de la corrida (inicio, artículo generado, decisión, fin) SHALL guardarse y avisarse por el outbox para que la barra de progreso del admin se actualice.

#### Scenario: Artículo generado en el worker

- **WHEN** el worker genera un artículo
- **THEN** la barra de progreso del admin muestra el nuevo recuento

#### Scenario: Estado tras reiniciar la web

- **WHEN** la web se reinicia durante una corrida del worker
- **THEN** el admin sigue mostrando «Procesando…» con los datos de la corrida en curso
