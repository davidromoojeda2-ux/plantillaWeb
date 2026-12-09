# Spec Delta

## Purpose

Comprueba en CI las reglas de dependencia de la arquitectura limpia, empezando en modo informe para no bloquear el trabajo mientras se corrigen las violaciones existentes.

## ADDED Requirements

### Requirement: Reglas de dependencia

Las pruebas de arquitectura SHALL comprobar que el dominio no depende de MongoDB ni de ASP.NET, que la capa de aplicación no depende de MongoDB ni de la infraestructura, y que los controladores, vistas compiladas y componentes de la web no usan tipos de infraestructura fuera de la raíz de composición.

#### Scenario: Violación nueva

- **WHEN** un cambio añade una dependencia prohibida en un tipo que no está en la línea base
- **THEN** la prueba falla indicando el tipo y la regla

### Requirement: Línea base en modo informe

Las violaciones existentes SHALL listarse en una línea base versionada; la prueba SHALL informar de ellas sin fallar y SHALL fallar si un tipo de la línea base deja de violar la regla, para que se elimine de la lista.

#### Scenario: Violación corregida

- **WHEN** una fase corrige una violación de la línea base
- **THEN** la prueba pide quitar ese tipo de la línea base
