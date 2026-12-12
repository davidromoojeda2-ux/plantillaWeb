# Spec Delta

## Purpose

La corrección con IA del editor solo cambia enlaces externos caídos y nunca altera ni inventa enlaces internos.

## ADDED Requirements

### Requirement: Distinción de enlaces internos

El sistema SHALL considerar internos los enlaces relativos, las anclas, los esquemas no web (`mailto:`, `tel:`…) y los absolutos del mismo dominio (con o sin `www.`), y la validación SHALL marcar cada observación de enlace como interna o externa.

#### Scenario: Enlace del mismo dominio

- **WHEN** se valida un artículo con un enlace a `https://www.unautonomo.com/articulos/x`
- **THEN** la observación de ese enlace se marca como interna

#### Scenario: Dominio parecido

- **WHEN** el enlace apunta a `https://unautonomo.com.otro-sitio.com/x`
- **THEN** se trata como externo

### Requirement: La IA no corrige enlaces internos

La corrección con IA SHALL enviar al modelo solo los errores de enlaces externos caídos y SHALL proponer acciones solo para enlaces externos caídos presentes en el artículo corregido.

#### Scenario: Enlace interno caído

- **WHEN** se pide corregir un artículo con un enlace interno caído
- **THEN** la observación no se envía a la IA y no se propone ninguna acción sobre ese enlace

#### Scenario: Acción sobre un enlace sano

- **WHEN** la IA propone quitar un enlace externo que responde
- **THEN** la propuesta se descarta

### Requirement: Enlaces internos inventados

Tras la corrección, el sistema SHALL quitar los enlaces internos nuevos a artículos inexistentes conservando su texto, y SHALL mantener los enlaces internos que ya estaban.

#### Scenario: Slug inventado

- **WHEN** la IA añade un enlace a `/articulos/inventado` y ese artículo no existe
- **THEN** el enlace se quita y su texto queda en el párrafo

### Requirement: Edición de enlaces solo externos

Quitar enlaces caídos y aplicar cambios de enlaces SHALL ignorar los enlaces internos y SHALL aplicar solo cambios sobre enlaces externos caídos.

#### Scenario: Petición para quitar un interno

- **WHEN** el editor pide quitar un enlace interno caído
- **THEN** el enlace se conserva
