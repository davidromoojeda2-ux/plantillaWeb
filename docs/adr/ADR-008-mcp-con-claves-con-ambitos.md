# ADR-008 Servidor MCP en /mcp con claves con ámbitos

| Estado | Aceptada |
|---|---|
| Fecha | 2026-12-09 |
| Referencias | Plan actual, sección 10 |

## Contexto
Se quiere que Claude consulte y cree contenido directamente. Un acceso sin límites podría modificar producción por error.

## Opciones
| Opción | A favor | En contra | Costo / riesgo |
|---|---|---|---|
| `/mcp` en la web con el SDK oficial de C# y claves con ámbitos | Reutiliza casos de uso; remoto; auditable | Superficie expuesta que proteger | Medio |
| MCP local por stdio | Sin exposición | Necesita acceso directo a la base desde el equipo | Medio |
| Sin MCP (solo admin) | Sin riesgo nuevo | Sin automatización con agentes | Bajo |

## Decisión
Endpoint `/mcp` (Streamable HTTP, `ModelContextProtocol.AspNetCore`) que llama a los mismos casos de uso; claves con hash, ámbitos (`content:read`, `content:write`, `automation:run`, `settings:read`), límite de peticiones y auditoría. Empieza en lectura y borradores.

## Consecuencias
- Se implementa después de la fase 2 (casos de uso).
- En el plan futuro se traslada a `Cms.Host`.

## Precisión (fase 8)
Implementada en el cambio `fase-8-servidor-mcp`. Lo que se concretó o cambió respecto al plan:

- **Autenticación**: esquema propio `McpApiKey`. La sesión del admin no abre `/mcp` y una clave no abre `/admin`.
- **Claves**: 256 bits aleatorios, guardadas con SHA-256, con caducidad opcional; se gestionan en `/admin/claves-api`.
- **Borradores**: todo lo que crea o edita un agente queda «En revisión». Editar un borrador ya aprobado anula la aprobación. Lo publicado o programado no se puede editar.
- **Auditoría**: colección `api_key_calls`, 180 días, sin contenido ni datos personales. Se registra en un filtro de mensajes entrantes porque el SDK autoriza antes de los filtros de herramientas y, si no, las llamadas rechazadas no quedarían registradas.
- **Peticiones salientes**: la importación de imágenes comprueba la IP al conectar; la auditoría SEO solo admite páginas del propio sitio.
- **Sin estado**: no hay sesiones MCP en memoria, así que funciona con varias réplicas. El límite de peticiones sí se cuenta por réplica.
- **Fuera de esta fase**: `ads_settings_get` (los ajustes de publicidad llegan en la fase 4) y `comments_moderate` (aprobar un comentario lo publica, y esta decisión empieza en lectura y borradores).

## Ampliación
El [ADR-013](ADR-013-cifras-solares-versionadas-con-propuestas.md) añade `solar:read` y `solar:propose`: un agente vigila y propone las cifras de la calculadora; ningún ámbito las aprueba ni las firma.
