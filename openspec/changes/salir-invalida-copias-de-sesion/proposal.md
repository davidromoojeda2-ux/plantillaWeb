# Proposal

## Why

«Salir» del panel solo borraba la cookie del navegador. La cookie se valida en cada petición comparando el sello
de la cuenta (`SecurityStamp`), y salir no lo cambiaba: una copia de la cookie (robada, o olvidada en otro
equipo) seguía valiendo hasta caducar.

Hasta ahora cada despliegue invalidaba todas las cookies por accidente, porque las claves de Data Protection no
se conservaban. Con ADR-015 (PR #40) las claves se guardan en MongoDB y la sesión sobrevive al despliegue, así que
ese límite desaparece. La revisión de seguridad de ese PR señaló el hueco.

## What Changes

- **Caso de uso `SignOutCommand`** (`Application/Users/SignIn.cs`): renueva el sello de la cuenta de la sesión
  actual con `AdminUser.CerrarSesiones()`, la guarda y lo anota en la auditoría (`AuditAction.SignedOut`, «Salió
  del panel»). Va con `[NoPermissionRequired]`: cada persona cierra su propia sesión, también con la contraseña
  pendiente de cambiar.
- **`AuthController.Logout`** llama al caso de uso antes de borrar la cookie, aunque el navegador corte la petición.
- **Efecto buscado:** como el sello es uno por cuenta, salir cierra también las demás sesiones de esa persona en
  otros navegadores o dispositivos, igual que cambiar la contraseña.

Fuera de alcance: sesiones independientes por dispositivo (un sello por sesión) y una lista de sesiones abiertas
para cerrarlas una a una.

## Capabilities

### New Capabilities

- Ninguna.

### Modified Capabilities

- `admin-users` (de `fase-7-usuarios-y-permisos`, sin archivar): el requisito «Cierre de sesiones» incluye salir.

## Impact

- **HTML público:** sin cambios.
- **Admin:** quien sale en un equipo tiene que volver a entrar en los demás.
- **Auditoría:** una anotación nueva por cada salida.
- **Datos:** ninguna migración. `AuditAction` se guarda como texto.
