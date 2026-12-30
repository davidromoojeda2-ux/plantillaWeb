# Usuarios, roles y auditoría del panel

Cada persona entra en `/admin` con su propia cuenta. Las cuentas se gestionan en `/admin/usuarios` y solo las ve
quien tiene el rol Administrador.

## Roles

| Rol | Puede |
|---|---|
| Administrador | Todo |
| Editor | Escribir, aprobar, publicar y borrar contenido; comentarios, medios, páginas, categorías, autores, redirecciones y ejecutar la automatización. No configura la automatización ni ve usuarios, claves de API o auditoría |
| Autor | Escribir sus artículos, subir imágenes y enviarlos a revisión. No publica, ni edita los artículos de otras personas, ni los suyos cuando ya están publicados |
| Revisor | Aprobar los artículos en revisión y moderar comentarios |

Los permisos se comprueban en la capa de aplicación (`Application/Security`): ocultar un botón es solo comodidad.

## Alta de una persona

1. En `/admin/usuarios`, crea la cuenta con su rol. Se muestra una contraseña temporal **una sola vez**.
2. Entrégala por un canal seguro. Al entrar, tendrá que cambiarla antes de usar el panel.

«Nueva contraseña» genera otra temporal. «Desactivar» corta el acceso sin borrar la cuenta, para conservar la
autoría y la auditoría. No puedes desactivar tu propia cuenta, ni dejar el panel sin nadie con el rol Administrador.

Cambiar el rol, la contraseña o el estado cierra las sesiones de esa cuenta: en la petición siguiente, o en un
minuto como máximo en las pantallas en vivo que ya estén abiertas.

## Salir del panel

«Salir» no se limita a borrar la cookie del navegador: renueva el sello de la cuenta (`SecurityStamp`). Así deja de
valer cualquier copia de la cookie, que sin esto serviría hasta caducar aunque la persona hubiera salido.

Como el sello es uno por cuenta, salir **cierra también las demás sesiones de esa persona** en otros navegadores o
dispositivos, igual que cambiar la contraseña. Las pantallas en vivo que tenga abiertas allí se cierran en un minuto
como máximo. Se puede salir también con la contraseña pendiente de cambiar. La auditoría lo anota como «Salió del
panel».

## Contraseñas y bloqueo

- Al menos 12 caracteres, sin el nombre de usuario.
- Cinco fallos seguidos bloquean la cuenta 15 minutos. Además, cada dirección IP tiene 10 intentos por minuto
  (`Admin:LoginAttemptsPerMinute`), contados en cada réplica de la web.

## Primer administrador

Una base sin cuentas crea `admin`:

- **Desarrollo**: con la contraseña conocida de `PasswordRules.KnownInitialPassword`.
- **Producción**: solo si está definida `Admin:InitialPassword` (en Dokploy, la variable `ADMIN_INITIAL_PASSWORD`).
  Sin ella no se crea ninguna cuenta y queda un error crítico en el log. Bórrala después del primer acceso.

En los dos casos hay que cambiarla al entrar. También se obliga a cambiarla a quien entre con la contraseña
conocida en una base antigua.

## Al desplegar esta versión

- Las cuentas que ya existen pasan a Administrador. Revisa después quién debe tener un rol menor.
- **Todas las sesiones abiertas se cierran una vez**: hay que volver a entrar.
- Antes de desplegar, comprueba que conoces la contraseña de alguna cuenta activa.

## Si alguien pierde el acceso

Otra persona con rol Administrador le genera una contraseña nueva. Si no queda ninguna que pueda entrar, hay que
intervenir en la colección `users` de la base: no hay recuperación por correo.

## Auditoría

`/admin/auditoria` muestra quién hizo qué: accesos y salidas, bloqueos, cuentas, artículos, borrados, ajustes, automatización,
claves de API, autores y redirecciones. Se conserva un año (índice TTL de `audit_log`). No guarda contenido, correos ni
direcciones IP. Las llamadas de los agentes al servidor MCP tienen su propio registro en `/admin/claves-api`.
