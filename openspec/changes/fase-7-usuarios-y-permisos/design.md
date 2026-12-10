# Design

## Permisos en la aplicación

- `Permission` (enum) y `RolePermissions` (matriz rol → permisos) en `Application/Security`.
- `ICurrentActor` dice quién ejecuta: persona, agente (clave de API), sistema (Hangfire) o anónimo. Sin identificar, **se deniega**: un trabajo nuevo que olvide declararse sistema falla en vez de saltarse el control.
- Casos de uso: `[RequiresPermission(...)]` en el comando o la consulta, comprobado por un decorador.
- Servicios anteriores a ADR-002 (categorías, páginas, comentarios, medios, ajustes, automatización): envoltorios `Guarded*Service` que comprueban el permiso, llaman al servicio y registran la auditoría.
- Reglas que dependen del artículo (autoría, estado) en `ArticleAccess`.
- Los controladores repiten la comprobación con `[HasPermission]` para no mostrar pantallas inútiles; la barrera es la de aplicación.

| Permiso | Administrador | Editor | Autor | Revisor |
|---|---|---|---|---|
| Escribir artículos propios y subir medios | sí | sí | sí | no |
| Editar cualquier artículo | sí | sí | no | solo en revisión |
| Aprobar | sí | sí | no | sí |
| Publicar, programar, despublicar, destacar, borrar | sí | sí | no | solo al aprobar |
| Categorías, páginas, medios, ajustes del sitio, redirecciones | sí | sí | no | no |
| Moderar comentarios | sí | sí | no | sí |
| Ejecutar la automatización | sí | sí | no | no |
| Configurar la automatización, claves de API, usuarios y auditoría | sí | no | no | no |

Un autor solo edita artículos suyos, nunca publicados, en borrador o en revisión. Los artículos anteriores no tienen autoría registrada y los edita quien puede editar cualquiera.

## Sesiones

- `AdminUser.SecurityStamp` viaja en la cookie. Cada petición y cada acción de un circuito Blazor lo comparan con la base: cambiar contraseña, rol o estado cierra las sesiones al momento.
- Con cambio de contraseña pendiente la sesión no tiene permisos y solo puede abrir «Mi cuenta».
- «Mi cuenta» es un formulario MVC: debe emitir la cookie nueva, y un circuito Blazor no puede escribir cookies.

## Contraseñas

- BCrypt detrás de `IPasswordHasher`. De 12 a 72 bytes (límite de BCrypt), distinta del usuario y de la inicial conocida.
- El mensaje de error del acceso es el mismo si el usuario no existe, está bloqueado o la contraseña falla, y se calcula un hash también cuando no existe.
- La contraseña temporal se muestra una vez y no pasa por logs, `TempData` ni auditoría.

## Auditoría

Guarda fecha, actor, acción, tipo, id y un resumen corto (título o nombre). No guarda IP, correos ni contenido. Un fallo al registrar se anota en el log y no deshace la acción.
