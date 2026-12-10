# Spec Delta

## Purpose

Claves de API con ámbitos para el acceso de agentes (ADR-008).

## ADDED Requirements

### Requirement: Creación de claves

Una persona con sesión del admin SHALL poder crear una clave con nombre, al menos un ámbito y caducidad opcional. El sistema SHALL mostrar la clave completa una sola vez y SHALL guardar solo su hash.

#### Scenario: Clave creada

- **WHEN** la persona crea una clave con el ámbito `content:read`
- **THEN** la respuesta muestra la clave completa
- **AND** la base de datos no contiene la clave en claro

#### Scenario: Sin ámbitos

- **WHEN** la persona intenta crear una clave sin ámbitos
- **THEN** el sistema la rechaza con un mensaje

### Requirement: Revocación y caducidad

Una clave revocada o caducada SHALL dejar de funcionar en la petición siguiente.

#### Scenario: Clave revocada

- **WHEN** se revoca una clave y después se usa
- **THEN** `/mcp` responde 401

### Requirement: Auditoría

El sistema SHALL registrar cada llamada a una herramienta, también las rechazadas, con clave, herramienta, objetivo, resultado y duración. No SHALL registrar datos personales ni el contenido enviado. Los registros SHALL borrarse a los 180 días.

#### Scenario: Llamada registrada

- **WHEN** una clave llama a `articles_get`
- **THEN** el admin muestra la llamada con el nombre de la clave y el artículo pedido
