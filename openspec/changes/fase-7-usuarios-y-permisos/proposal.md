# Proposal

## Why

Fase 7 del plan (`docs/plan-refactorizacion-proyecto-actual.md`, secciones 5.2 y 14), primera entrega elegida por la persona el 10 de diciembre de 2026. Hoy cualquier sesión del admin puede hacerlo todo, no hay forma de cambiar una contraseña ni límite de intentos, y una base sin usuarios recibe un administrador con una contraseña escrita en el código, también en producción.

## What Changes

- **Cuatro roles** (administrador, editor, autor, revisor) con permisos comprobados en la capa de aplicación, no en la vista.
- **Gestión de usuarios** en `/admin/usuarios`: alta con contraseña temporal de un solo uso, cambio de rol, desactivación y restablecimiento de contraseña.
- **Mi cuenta** en `/admin/mi-cuenta`: cambio de la contraseña propia.
- **Acceso protegido**: bloqueo de 15 minutos tras 5 fallos, límite de peticiones por IP y cierre de las sesiones abiertas al cambiar contraseña, rol o estado.
- **Contraseña inicial**: en producción el primer administrador solo se crea con `Admin:InitialPassword`. Quien entre con la contraseña inicial conocida debe cambiarla antes de seguir.
- **Registro de auditoría** en `/admin/auditoria`: quién hizo qué y cuándo, conservado un año.
- **Enviar a revisión** para artículos escritos por personas, que es como un autor entrega su trabajo.
- **Claves de API** pasa de MVC a Blazor (ADR-006).

## Capabilities

### New Capabilities

- `admin-users`: cuentas, contraseñas y sesiones del admin.
- `admin-permissions`: roles y permisos.
- `audit-log`: registro de acciones sensibles.

### Modified Capabilities

<!-- Ninguna especificación vigente cubre estos comportamientos. -->

## Impact

- **HTML público, URL, SEO y AdSense**: sin cambios.
- **MongoDB**: campos nuevos en `users` y `articles` (`CreatedById`), colección `audit_log` con caducidad de un año. Los usuarios que ya existen pasan a administrador, que es lo que eran de hecho.
- **Despliegue**: las sesiones abiertas se cierran una vez y hay que volver a entrar.
- **Fuera de alcance**: recuperación por correo (no hay envío de correo), doble factor, comentarios internos del revisor.
