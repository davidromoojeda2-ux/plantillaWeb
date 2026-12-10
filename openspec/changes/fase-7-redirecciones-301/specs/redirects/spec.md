# Spec Delta

## Purpose

Conservar las visitas y el posicionamiento cuando cambia una dirección pública.

## ADDED Requirements

### Requirement: Alta automática

Cambiar el slug de un artículo que estuvo publicado, de una categoría o de una página informativa SHALL crear una redirección 301 de la dirección anterior a la nueva.

#### Scenario: Artículo publicado

- **WHEN** se cambia el slug de un artículo publicado
- **THEN** la dirección anterior responde 301 hacia la nueva

#### Scenario: Borrador que nunca se publicó

- **WHEN** se cambia el slug de un borrador que nunca fue público
- **THEN** no se crea ninguna redirección

### Requirement: Sin cadenas ni bucles

Las redirecciones SHALL llevar en un solo salto a la dirección final.

#### Scenario: Dos cambios seguidos

- **WHEN** un slug pasa de A a B y después a C
- **THEN** A y B responden 301 directamente hacia C

#### Scenario: Volver al slug original

- **WHEN** un slug pasa de A a B y vuelve a A
- **THEN** A muestra el contenido y B responde 301 hacia A

### Requirement: El contenido tiene prioridad

Una redirección SHALL aplicarse solo si la dirección no tiene contenido.

#### Scenario: Dirección reutilizada

- **WHEN** se publica un artículo nuevo con una dirección que tenía redirección
- **THEN** se muestra el artículo

### Requirement: Solo rutas propias

El gestor SHALL rechazar destinos de otros dominios y orígenes reservados del sistema.

#### Scenario: Destino externo

- **WHEN** se intenta crear una redirección hacia otro dominio
- **THEN** se rechaza con un mensaje claro
