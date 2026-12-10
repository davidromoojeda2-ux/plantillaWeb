# Spec Delta

## Purpose

Registro de las acciones sensibles del panel.

## ADDED Requirements

### Requirement: Acciones registradas

El sistema SHALL registrar quién y cuándo crea, aprueba, publica, programa, despublica o borra contenido, modera comentarios, cambia ajustes, gestiona usuarios y claves, ejecuta la automatización y cambia redirecciones.

#### Scenario: Borrado

- **WHEN** alguien borra un artículo
- **THEN** el registro muestra la persona, la fecha y el título

### Requirement: Datos mínimos

El registro no SHALL guardar IP, correos, contraseñas ni contenido, y SHALL caducar al año.

#### Scenario: Cambio de contraseña

- **WHEN** alguien cambia su contraseña
- **THEN** se registra el hecho sin ningún dato de la contraseña
