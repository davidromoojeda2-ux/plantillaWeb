# Spec Delta

## Purpose

Dejar que el lector acote y ordene los listados sin duplicar páginas para los buscadores.

## ADDED Requirements

### Requirement: Filtros de la categoría

La página de una categoría SHALL mostrar bajo el hero «Todas» y sus subcategorías, con la actual marcada. Sin subcategorías, SHALL ofrecer las categorías principales con artículos.

#### Scenario: Subcategoría

- **WHEN** se abre una subcategoría
- **THEN** su filtro está marcado y «Todas» lleva a la categoría principal

#### Scenario: Categoría sin subcategorías

- **WHEN** se abre una categoría principal sin subcategorías
- **THEN** los filtros son las categorías principales, con la actual marcada, y «Todas» lleva a Publicaciones

### Requirement: Filtros de Publicaciones

Publicaciones SHALL poder filtrarse por una categoría principal con artículos. La vista filtrada SHALL llevar `noindex, follow`.

#### Scenario: Filtrar

- **WHEN** se elige una categoría
- **THEN** solo aparecen sus artículos y la paginación y el orden conservan el filtro

#### Scenario: Búsqueda

- **WHEN** se busca un texto
- **THEN** no aparecen ni los filtros ni el selector de orden

### Requirement: Orden del listado

Las páginas de categoría y Publicaciones con más de un artículo SHALL ofrecer los órdenes «Más recientes» (por defecto) y «Más leídos». La paginación y los filtros SHALL conservar el orden elegido.

#### Scenario: Más leídos

- **WHEN** se elige «Más leídos»
- **THEN** los artículos aparecen de más a menos lecturas y el selector muestra «Más leídos»

#### Scenario: Valor desconocido

- **WHEN** la dirección lleva un orden o una categoría que no existen
- **THEN** la página los ignora

### Requirement: Canonical sin filtro ni orden

Las vistas filtradas u ordenadas SHALL declarar como canonical la dirección sin esos parámetros.

#### Scenario: Canonical

- **WHEN** se abre `/categoria/{slug}?orden=mas-leidos`
- **THEN** la canonical es `/categoria/{slug}`
