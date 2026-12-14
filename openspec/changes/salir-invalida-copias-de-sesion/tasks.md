## 1. Caso de uso

- [x] 1.1 `AdminUser.CerrarSesiones()` pasa a ser público.
- [x] 1.2 `SignOutCommand` con `[NoPermissionRequired]` y su handler, con `AuditAction.SignedOut` y su texto en la auditoría.
- [x] 1.3 Pruebas unitarias en `CasosDeUso.Tests/Usuarios/UserManagementTests.cs`: renueva el sello, sirve con la
  contraseña pendiente y no cambia nada sin una cuenta del panel.

## 2. Entrada

- [x] 2.1 `AuthController.Logout` llama a `SignOutCommand` antes de borrar la cookie.
- [x] 2.2 Prueba de integración en `AdminAccessTests`: la copia de la cookie y otra sesión de la cuenta vuelven a
  `/admin/login` tras salir, y se puede volver a entrar.

## 3. Documentación y verificación

- [x] 3.1 `docs/operacion/usuarios-admin.md`: apartado «Salir del panel».
- [x] 3.2 `dotnet build paginaWeb.slnx -c Release -p:SkipTailwind=true` y `dotnet test paginaWeb.slnx -c Release` en verde
  (1946 pruebas; las instantáneas HTML no cambian).
