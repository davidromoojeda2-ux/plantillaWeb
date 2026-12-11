# Servidor MCP para agentes

`/mcp` permite que un agente como Claude consulte el portal y prepare borradores (ADR-008). Nada de lo que hace
un agente se publica sin revisión: los artículos que crea o edita quedan «En revisión» en `/admin/articulos`.

## Conectar Claude Code

1. En `/admin/claves-api`, crea una clave con los permisos justos y cópiala: solo se muestra una vez.
2. Regístrala fuera del repositorio (no uses `--scope project`, que escribe la clave en `.mcp.json`):

```powershell
claude mcp add --transport http unautonomo https://unautonomo.com/mcp --header "Authorization: Bearer <clave>"
```

Usa una clave distinta por persona y equipo: así puedes revocar una sin cortar las demás.

## Permisos

| Ámbito | Herramientas |
|---|---|
| `content:read` | `articles_search`, `articles_get`, `pages_get`, `categories_list`, `comments_list`, `content_health`, `seo_audit_url` |
| `content:write` | `articles_create_draft`, `articles_update_draft`, `media_import_from_url` |
| `settings:read` | `automation_status` |
| `automation:run` | `automation_run` (consume créditos de IA y de búsqueda) |

Ninguna herramienta publica, programa, aprueba ni borra. `comments_list` no devuelve datos de quien comenta.

`content_health` da los mismos avisos que `/admin/seo`, incluidos los enlaces internos rotos y los artículos que nadie enlaza
(`panel-seo.md`).

## Configuración

| Clave | Defecto | Efecto |
|---|---|---|
| `Mcp:Enabled` | `true` | Con `false`, `/mcp` no existe. Requiere reiniciar |
| `Mcp:RequestsPerMinute` | `60` | Peticiones por clave y minuto; al superarlo responde 429. Se cuenta en cada réplica de la web |
| `Site:BaseUrl` | | Dirección pública; `seo_audit_url` solo audita páginas de ese sitio |

En Dokploy se escriben con doble guion bajo (`Mcp__Enabled=false`).

## Si sospechas de una clave

1. Revócala en `/admin/claves-api`. Deja de funcionar en la petición siguiente.
2. Revisa «Últimas llamadas» en la misma pantalla: clave, herramienta, objetivo y resultado, también de las llamadas rechazadas. La pantalla muestra las 50 últimas; la colección `api_key_calls` guarda 180 días. Los intentos con una clave no válida (401) no se registran ahí.
3. Para cortar todo el acceso, despliega con `Mcp__Enabled=false`.

## Probar en local

Con la web en marcha, crea una clave en `http://localhost:5034/admin/claves-api` y registra el servidor con esa
dirección. `seo_audit_url` necesita `Site:BaseUrl=http://localhost:5034`; si no, auditará la web pública.
