# Spec Delta

## Purpose

Reservar el espacio de los anuncios para que no muevan el contenido cuando se activen.

## ADDED Requirements

### Requirement: Huecos con espacio reservado

Cada hueco de anuncio SHALL tener formato cerrado con alto definido por CSS y la etiqueta «Publicidad».

#### Scenario: Hueco visible

- **WHEN** `AdSlots:ShowReserved` está activo
- **THEN** la portada, la categoría, las publicaciones y el artículo pintan sus huecos con el alto del formato

### Requirement: Sin cajas vacías en producción

Mientras no existan unidades de anuncio reales, los huecos SHALL estar desactivados por defecto.

#### Scenario: Configuración por defecto

- **WHEN** no se configura `AdSlots:ShowReserved`
- **THEN** ninguna página pública contiene huecos de anuncio
