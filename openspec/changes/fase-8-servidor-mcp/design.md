# Design

## Capas

- `Domain/Entities/ApiKey.cs` (`ApiKey`, `ApiScopes`) y `ApiKeyCall.cs` (registro de auditoría).
- `Application/ApiKeys`: casos de uso de las claves. `Application/Agents`: consultas y comandos que usan las herramientas.
- `Infrastructure`: `ApiKeyRepository`, `AgentArticleSearch`, `SafeImageDownloader`, `SitePageAuditor`.
- `paginaWeb/Mcp`: esquema de autenticación, políticas, herramientas y filtro de auditoría. Las herramientas solo llaman a casos de uso.

## Claves

- Formato `una_` + 32 bytes aleatorios en base64url. Se guarda SHA-256 (la entropía hace innecesario un hash lento) y los 12 primeros caracteres para reconocerla en el admin.
- La clave se pinta en la respuesta del formulario con `Cache-Control: no-store`; no pasa por `TempData` (iría a una cookie) ni por los logs.
- Cada petición busca la clave por hash: revocar surte efecto en la petición siguiente. `LastUsedAt` se actualiza como mucho una vez por minuto.

## Autorización

- Esquema propio `McpApiKey` (`Authorization: Bearer`). La política de `/mcp` nombra el esquema: la cookie del admin no abre `/mcp` y una clave no abre `/admin`.
- Cada herramienta lleva `[Authorize(Policy = ...)]` con su ámbito; `AddAuthorizationFilters()` oculta en la lista las que la clave no puede usar y rechaza su llamada.

La auditoría se registra en un filtro de mensajes entrantes, que envuelve a la autorización del SDK; un filtro de herramientas no vería las llamadas rechazadas por ámbito.

| Ámbito | Herramientas |
|---|---|
| `content:read` | `articles_search`, `articles_get`, `pages_get`, `categories_list`, `comments_list`, `content_health`, `seo_audit_url` |
| `content:write` | `articles_create_draft`, `articles_update_draft`, `media_import_from_url` |
| `settings:read` | `automation_status` |
| `automation:run` | `automation_run` |

## Borradores de agentes

- `articles_create_draft` usa `CreateArticleCommand` con `AiProposal(null, false)`: origen IA, «En revisión», sin propuesta de publicación. La firma es la de la sección (`EditorialAuthors`), como en la automatización.
- `articles_update_draft` solo acepta artículos en borrador o en revisión. `Article.MarcarEditadoPorIa` pone origen IA, vuelve a «En revisión» y **anula la aprobación anterior**, porque ya no cubre el texto nuevo. Si el artículo estuvo publicado, no se puede cambiar el slug (exigiría una redirección 301).

## Peticiones salientes

- `media_import_from_url`: solo `https`, sin credenciales en la URL, máximo 10 MB y 3 redirecciones. La IP se comprueba **al conectar** (`SocketsHttpHandler.ConnectCallback`), no antes, para que un cambio de DNS no la esquive; se rechazan las no públicas.
- `seo_audit_url`: solo páginas del propio sitio según `Site:BaseUrl` (nunca la cabecera `Host`), sin `/admin` ni `/mcp` y sin seguir redirecciones.

## Datos personales

`comments_list` no devuelve nombre, correo ni IP. La auditoría guarda clave, herramienta, objetivo (id, slug o URL), resultado y duración; nunca el resto de argumentos.

## Riesgo: instrucciones dentro del contenido

Los comentarios los escriben visitantes y pueden contener texto dirigido al agente. Se avisa en la descripción de la herramienta y en las instrucciones del servidor; la defensa real es que ninguna herramienta publica ni borra.
