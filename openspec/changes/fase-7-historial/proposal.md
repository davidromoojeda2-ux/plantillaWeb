# Proposal

## Why

Fase 7 del plan, sección 5.2 («Historial: versiones de cada artículo y página, comparación y restauración»). Hoy guardar un artículo o una página sobrescribe el texto anterior: un error al editar, o un cambio de un agente, no se puede deshacer, y no se ve qué cambió entre dos guardados. La auditoría dice quién y cuándo, pero no guarda contenido.

## What Changes

- **Versiones**: cada guardado que cambia el contenido de un artículo o de una página informativa deja una versión, con quién y cuándo. Se conservan las 50 últimas de cada uno.
- **Contenido anterior al historial**: la primera vez que se edita algo ya existente, se guarda antes tal como estaba.
- **Pantallas** `/admin/articulos/{id}/historial` y `/admin/secciones/{id}/historial`: lista de versiones, comparación con la anterior o con la actual, y restauración.
- **Restaurar** es una edición más: mismos permisos, saneado, auditoría y eventos; deja una versión nueva y no borra ninguna. No cambia la dirección ni el estado.
- **Contenido de IA**: una versión que nadie aprobó no se puede restaurar en algo publicado; en un borrador, lo devuelve a revisión.

## Capabilities

### New Capabilities

- `content-history`: versiones de artículos y páginas, comparación y restauración.

### Modified Capabilities

<!-- Ninguna en openspec/specs. -->

## Impact

- **HTML público, URL, JSON-LD, AdSense, Consent Mode, GTM y `ads.txt`**: sin cambios.
- **MongoDB**: colección nueva `content_versions`. Sin migración: no cambia ningún documento existente.
- **Borrado**: al borrar un artículo o una página se borran sus versiones.
- **Fuera de alcance**: recuperar contenido borrado, guardado automático, versiones de categorías, autores y ajustes, y exponer el historial por MCP.
