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
