# Spec Delta

## Purpose

Que salir del panel invalide la sesión en el servidor y no solo en el navegador.

## MODIFIED Requirements

### Requirement: Cierre de sesiones

Cambiar la contraseña, el rol o el estado de una cuenta, o salir del panel, SHALL invalidar todas sus sesiones
abiertas, incluidas las copias de su cookie.

#### Scenario: Usuario desactivado

- **WHEN** un administrador desactiva una cuenta con una sesión abierta
- **THEN** la siguiente petición de esa sesión exige volver a entrar

#### Scenario: Cookie copiada tras salir

- **WHEN** alguien copia la cookie de una sesión abierta y la persona pulsa «Salir»
- **THEN** la siguiente petición con la copia redirige a `/admin/login`

#### Scenario: Otras sesiones de la misma cuenta

- **WHEN** una persona con sesiones abiertas en dos navegadores sale en uno de ellos
- **THEN** la siguiente petición del otro navegador exige volver a entrar
