# Spec Delta

## Purpose

Guarda los eventos de dominio en MongoDB antes de entregarlos, para que los avisos no dependan de la memoria del proceso (ADR-003).

## ADDED Requirements

### Requirement: Eventos guardados en el outbox

Cada cambio de un artículo (crear, actualizar, eliminar, publicar, programar, enviar a revisión, aprobar) SHALL guardar un evento en la colección `outbox` con su tipo, carga y fecha.

#### Scenario: Publicación

- **WHEN** un artículo se publica
- **THEN** se guarda un evento `article.published` pendiente en el outbox

### Requirement: Despacho con reintentos

El despachador SHALL entregar cada evento pendiente a sus manejadores, marcarlo como procesado y reintentarlo hasta 5 veces si un manejador falla; un evento reclamado por un proceso no SHALL entregarse a la vez desde otro.

#### Scenario: Aviso al panel

- **WHEN** se despacha un evento de artículo
- **THEN** el panel del admin recibe el cambio en tiempo real y el menú público se invalida

#### Scenario: Manejador que falla

- **WHEN** un manejador lanza una excepción
- **THEN** el evento queda pendiente con el intento contado y se reintenta más tarde
