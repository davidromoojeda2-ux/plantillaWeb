# Proposal

## Why

Fase 7 del plan, sección 5.2 («Gestor de redirecciones 301, con alta automática al cambiar un slug»). Hoy, al cambiar la dirección de un artículo, categoría o página publicados, la anterior responde 404 y se pierde su posicionamiento en Google.

## What Changes

- **Alta automática** de una redirección 301 al cambiar el slug de un artículo que haya estado publicado, de una categoría o de una página informativa.
- **Gestor** en `/admin/redirecciones` (Blazor): ver, añadir y borrar, con el número de usos.
- **Sin cadenas ni bucles**: si A lleva a B y B pasa a C, A lleva directamente a C.

## Capabilities

### New Capabilities

- `redirects`: redirecciones permanentes de direcciones públicas.

### Modified Capabilities

<!-- Ninguna. -->

## Impact

- **HTML público, canonical, JSON-LD y AdSense**: sin cambios. Solo cambia la respuesta de direcciones que hoy dan 404 y tienen redirección.
- **MongoDB**: colección nueva `redirects`.
- **Fuera de alcance**: patrones con comodines, redirecciones a otros dominios e importación masiva.
