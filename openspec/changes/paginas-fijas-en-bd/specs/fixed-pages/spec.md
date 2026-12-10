# Spec Delta

## Purpose

«Quiénes somos» y «Contacto» se editan desde el admin sin perder sus direcciones públicas.

## ADDED Requirements

### Requirement: Contenido desde la base de datos

El sitio SHALL pintar `/quienes-somos` y `/contacto` con el título, el subtítulo y los bloques guardados en la base de datos.

#### Scenario: Edición desde el admin

- **WHEN** se edita el contenido de «Contacto» en Secciones
- **THEN** `/contacto` muestra el contenido nuevo cuando caduca la caché de la página

### Requirement: Creación inicial

Al arrancar, el sistema SHALL crear las páginas fijas que falten y no SHALL modificar las existentes.

#### Scenario: Página ya editada

- **WHEN** la aplicación arranca y «Contacto» ya existe con texto editado
- **THEN** el texto editado se conserva

### Requirement: Dirección única

Cada página fija SHALL tener una sola dirección pública.

#### Scenario: Ruta de páginas informativas

- **WHEN** se pide `/info/contacto`
- **THEN** se redirige de forma permanente a `/contacto`

#### Scenario: Sitemap

- **WHEN** se pide el sitemap de páginas
- **THEN** contiene `/contacto` una vez y no contiene `/info/contacto`

### Requirement: Páginas protegidas

El sistema SHALL rechazar eliminar una página fija o cambiar su slug.

#### Scenario: Eliminar

- **WHEN** se intenta eliminar «Quiénes somos»
- **THEN** la operación falla con un mensaje y la página se conserva
