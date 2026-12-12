# Spec Delta

## Purpose

Qué enlaza el pie de las páginas públicas.

## ADDED Requirements

### Requirement: Columna «Contacto» en el pie

El pie SHALL enlazar «Quiénes somos» y «Contacto» una sola vez, en una columna «Contacto», y SHALL mostrar bajo la marca una descripción del sitio de una frase. El pie no SHALL tener columna «El proyecto».

#### Scenario: Pie de cualquier página pública

- **WHEN** se abre una página pública
- **THEN** «Quiénes somos» y «Contacto» están en la columna «Contacto» y no bajo la descripción

### Requirement: El pie no repite el menú

El pie no SHALL enlazar «Publicaciones» ni la calculadora solar: el menú principal las enlaza en todas las páginas.

#### Scenario: Calculadora disponible

- **WHEN** la calculadora está disponible y se abre una página pública
- **THEN** el menú la enlaza y el pie no
