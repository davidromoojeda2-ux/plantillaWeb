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
| `solar:read` | `solar_parameters_get`, `solar_parameters_health` |
| `solar:propose` | `solar_parameters_propose` |

Ninguna herramienta publica, programa, aprueba ni borra. `comments_list` no devuelve datos de quien comenta.

### Experiencia propia

`articles_create_draft` y `articles_update_draft` aceptan `experience`, el caso real de una persona (guía
`editor-de-bloques.md`). Un agente no debe inventarlo ni suponerlo.

| Campo | Qué lleva |
|---|---|
| `situation`, `problem`, `diagnosis`, `solution`, `outcome`, `lesson` | El caso, sin datos personales |
| `origin` | `propia`, `lector`, `instalador`, `documento` o `calculadora` |
| `attribution` | Cómo se puede citar a quien lo cuenta: «Marta, lectora de Getafe» |
| `permissionConfirmed` | Permiso de quien lo cuenta, obligatorio para usar casos de `lector` e `instalador`. Lo confirma una persona en el admin: lo que envíe un agente no cuenta |
| `caseDate` | Fecha del caso (`2025-06-14`) |

Al editar, lo que se envía sustituye el material entero; si no se envía, se conserva el que haya. Un permiso ya
confirmado se mantiene mientras el caso no cambie.

Como es privado, `articles_get` solo lo devuelve a las claves que también tienen `content:write`, en artículos en
borrador o en revisión y si el caso se puede usar. Si le falta algo, devuelve el motivo en `experienceNotice` (también si lleva un teléfono, un correo, un DNI o NIE o un CUPS).

### Cifras de la calculadora

Un agente con `solar:read` y `solar:propose` puede vigilar las cifras de la calculadora y proponer cambios (ADR-013):

1. `solar_parameters_health` dice qué revisar: cifras sin firmar, precios de la luz consultados hace más de 60 días,
   el resto hace más de un año, ayudas que vencen en 60 días o menos y propuestas pendientes.
2. `solar_parameters_get` da cada cifra con su unidad, fuente y fecha de consulta, y las ayudas con su vigencia.
3. `solar_parameters_propose` guarda un dato nuevo (`valor`; o `porcentaje`, `baseMaxima`, `desde` o `hasta` de una ayuda)
   con su fuente `https`, el día de la consulta y el motivo. Queda pendiente, con su efecto en el ejemplo de la página, y
   la calculadora no cambia. Si la fuente confirma el mismo valor, se propone igual con la consulta nueva.

Solo una persona aprueba, rechaza o firma, en `/admin/calculadora`. Ningún ámbito lo permite.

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
