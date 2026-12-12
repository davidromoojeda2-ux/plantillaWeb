# Proposal

## Why

Fase 8 del plan (`docs/plan-refactorizacion-proyecto-actual.md`, secciones 10 y 14; ADR-008), elegida por la persona el 10 de diciembre de 2026. Se quiere que Claude consulte el contenido del portal y prepare borradores sin abrir el admin, con un acceso acotado, revocable y auditado.

## What Changes

- **Endpoint `/mcp`** (Streamable HTTP, sin estado) en la web con el SDK oficial `ModelContextProtocol.AspNetCore`. Interruptor `Mcp:Enabled` (por defecto activo; sin claves creadas nadie entra).
- **Claves de API con ámbitos** (`content:read`, `content:write`, `automation:run`, `settings:read`): se crean y revocan en `/admin/claves-api`, se muestran una sola vez y se guardan con hash. Caducidad opcional.
- **Herramientas de lectura**: `articles_search`, `articles_get`, `pages_get`, `categories_list`, `comments_list`, `content_health`, `seo_audit_url`, `automation_status`.
- **Herramientas de escritura**: `articles_create_draft`, `articles_update_draft`, `media_import_from_url` y `automation_run`.
- **Revisión humana obligatoria**: todo lo que un agente crea o edita queda «En revisión» como contenido de IA. Ninguna herramienta publica, programa, aprueba ni borra.
- **Límite de peticiones** por clave y **auditoría** de cada llamada (180 días), visible en el admin.
- **«Ejecutar ahora»** (admin y MCP) rechaza la petición si ya hay una corrida en curso o pedida, en lugar de encolar otra que se omitiría.

## Capabilities

### New Capabilities

- `api-keys`: claves con ámbitos, caducidad, revocación y auditoría.
- `mcp-server`: endpoint, autorización por ámbito, límite de peticiones y herramientas de lectura.
- `agent-drafts`: escritura de borradores e imágenes por agentes, siempre con revisión humana.

### Modified Capabilities

<!-- Ninguna especificación vigente cubre estos comportamientos. -->

## Impact

- **HTML público, URL, SEO y AdSense**: sin cambios.
- **MongoDB**: colecciones nuevas `api_keys` y `api_key_calls` (esta con caducidad de 180 días).
- **Dependencias**: `ModelContextProtocol.AspNetCore` 2.4.1 (solo en la web).
- **Fuera de alcance**:
  - `ads_settings_get`: no hay ajustes de publicidad hasta la fase 4.
  - `comments_moderate`: aprobar un comentario lo publica; el plan fija que el MCP empieza en lectura y borradores.
