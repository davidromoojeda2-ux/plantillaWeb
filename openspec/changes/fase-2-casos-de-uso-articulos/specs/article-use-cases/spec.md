# Spec Delta

## Purpose

Lleva la lógica del módulo de artículos a casos de uso con resultado tipado, de modo que los controladores del admin solo traduzcan HTTP.

## ADDED Requirements

### Requirement: Casos de uso con Result

Cada operación de escritura de artículos SHALL ser un caso de uso que devuelve `Result` con un error tipado (`Validation`, `NotFound`, `Conflict`, `Failure`) en lugar de lanzar excepciones de negocio hacia el controlador.

#### Scenario: Slug duplicado

- **WHEN** se crea un artículo con un slug que ya existe
- **THEN** el caso de uso devuelve un error `Conflict` asociado al campo `Slug` y no guarda nada

#### Scenario: Artículo inexistente

- **WHEN** se actualiza o elimina un artículo que no existe
- **THEN** el caso de uso devuelve un error `NotFound`

### Requirement: Controladores de artículos divididos sin cambiar las URL

Las acciones del admin de artículos SHALL repartirse en controladores por responsabilidad (CRUD, IA, enlaces, medios) que conservan exactamente las rutas `admin/articulos/...` anteriores.

#### Scenario: Rutas conservadas

- **WHEN** el editor llama a `admin/articulos/validar`, `corregir`, `quitar-enlaces`, `aplicar-cambios-enlaces`, `upload-inline`, `imagenes-disponibles` o `reescribir/{id}`
- **THEN** la petición llega al caso de uso correspondiente como antes

### Requirement: Transiciones de estado en el dominio

El estado, las fechas de publicación y la revisión de un artículo SHALL cambiar solo mediante métodos de `Article` que validan la transición.

#### Scenario: Programar en el pasado

- **WHEN** se programa un artículo para una fecha que ya pasó
- **THEN** la transición falla con un error de validación
