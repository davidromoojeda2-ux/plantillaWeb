# Spec Delta

## Purpose

Cuentas, contraseñas y sesiones del panel de administración.

## ADDED Requirements

### Requirement: Alta con contraseña temporal

El alta y el restablecimiento SHALL generar una contraseña temporal que se muestra una sola vez y que la persona SHALL cambiar antes de usar el panel.

#### Scenario: Primer acceso

- **WHEN** una persona entra con su contraseña temporal
- **THEN** solo puede abrir «Mi cuenta» hasta elegir una contraseña nueva

### Requirement: Bloqueo por intentos fallidos

El acceso SHALL bloquearse 15 minutos tras 5 intentos fallidos seguidos, con el mismo mensaje que una contraseña incorrecta.

#### Scenario: Cuenta bloqueada

- **WHEN** se usa la contraseña correcta durante el bloqueo
- **THEN** el acceso se rechaza

### Requirement: Cierre de sesiones

Cambiar la contraseña, el rol o el estado de una cuenta SHALL invalidar sus sesiones abiertas.

#### Scenario: Usuario desactivado

- **WHEN** un administrador desactiva una cuenta con una sesión abierta
- **THEN** la siguiente petición de esa sesión exige volver a entrar

### Requirement: Siempre queda un administrador

El sistema SHALL impedir que una persona se quite a sí misma el rol o el acceso, y que desaparezca el último administrador activo.

#### Scenario: Último administrador

- **WHEN** se intenta desactivar o cambiar de rol al único administrador activo
- **THEN** la operación se rechaza

### Requirement: Primer administrador en producción

En producción el primer administrador SHALL crearse solo con una contraseña indicada en la configuración.

#### Scenario: Sin contraseña configurada

- **WHEN** la base no tiene usuarios y falta `Admin:InitialPassword` en producción
- **THEN** no se crea ninguna cuenta y el log explica cómo hacerlo
