# Proposal

## Why

Sección 5.2 del plan, «SEO» y «Panel de inicio»: vista previa del resultado en Google, comprobaciones de título, descripción, `alt` y enlaces internos, sugerencias de enlaces internos, aviso de contenido desactualizado y salud del contenido en Inicio. Parte de esas reglas ya existe, pero solo la ven los agentes por MCP, y hay tres sitios con criterios que no coinciden.

## What Changes

- **Panel SEO** (`/admin/seo`): todos los artículos publicados con sus avisos, filtro por tipo de aviso, enlaces internos que salen y que llegan, y acceso directo a editar.
- **Revisión en el formulario de artículo**: vista previa de Google con el título y la descripción que saldrán de verdad, avisos mientras se escribe y sugerencias de enlaces internos con su motivo.
- **Inicio**: resumen de la salud del contenido para quien puede editar todos los artículos.
- **Una sola lista de reglas** en la capa de aplicación para el panel, el formulario y la herramienta MCP `content_health`.
- **Enlaces internos rotos**: se detectan comparando con los artículos publicados y las redirecciones, sin hacer peticiones.
- **Correcciones**:
  - «El estado «EnRevision» no es un estado editorial reconocido» salía al validar cualquier artículo en revisión.
  - Destacar un artículo lo daba por actualizado: quitaba el aviso de desactualizado y cambiaba la fecha pública.
  - Las sugerencias de enlaces para la IA podían incluir el propio artículo.

## Capabilities

### New Capabilities

- `seo-panel`: revisión SEO del contenido en el panel.

### Modified Capabilities

<!-- Ninguna. -->

## Impact

- **HTML público, URL, canonical, JSON-LD, Consent Mode, GTM, AdSense y `ads.txt`**: sin cambios. La fecha «Actualizado el» deja de moverse al destacar.
- **MCP**: `content_health` conserva su JSON; puede incluir avisos nuevos en la misma lista de textos.
- **Base de datos**: sin cambios.
- **Fuera de alcance**: comprobar enlaces externos de forma periódica (cola `maintenance` del worker), datos de Search Console, campos propios de título y descripción SEO, y la descripción de las páginas `/info/…`, que hoy comparten el texto genérico del sitio.
