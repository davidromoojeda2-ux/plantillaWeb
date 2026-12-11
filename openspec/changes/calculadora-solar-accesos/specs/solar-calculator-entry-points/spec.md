# Spec Delta

## Purpose

Accesos a la calculadora solar desde las demás páginas públicas.

## ADDED Requirements

### Requirement: Accesos solo con la calculadora disponible

Los accesos SHALL mostrarse con la misma condición que la página: si la calculadora no está disponible, no SHALL pintarse ninguno.

#### Scenario: No disponible

- **WHEN** la calculadora está apagada o sus cifras no están firmadas en producción
- **THEN** la portada, las categorías, los artículos y el pie no la mencionan
- **AND** su HTML es el mismo que antes de este cambio

### Requirement: Panel en portada y categorías

La portada y la primera página de una categoría SHALL mostrar un panel de la calculadora junto a «Más leídos». El panel no SHALL prometer datos que la calculadora no da.

#### Scenario: Escritorio

- **WHEN** la portada se abre a 1.440 px
- **THEN** «Más leídos» y el panel ocupan la misma fila

#### Scenario: Móvil

- **WHEN** la portada se abre a 390 px
- **THEN** el panel queda debajo de «Más leídos» y no hay desplazamiento horizontal

### Requirement: Tarjeta en los artículos

Cada artículo SHALL mostrar una sola tarjeta de la calculadora visible: en la columna lateral en escritorio y al final del texto en móvil.

#### Scenario: Lectura en escritorio

- **WHEN** el lector baja por un artículo largo
- **THEN** el índice y la tarjeta quedan fijos sin taparse ni tapar un anuncio

### Requirement: Enlace en el pie

El pie de todas las páginas públicas SHALL enlazar la calculadora en «El proyecto».

#### Scenario: Disponible

- **WHEN** se abre cualquier página pública
- **THEN** el pie contiene «Calculadora solar» con su dirección
