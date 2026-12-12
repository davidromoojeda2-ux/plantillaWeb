# Spec Delta

## Purpose

Servir desde memoria las páginas públicas que no dependen del visitante, sin mostrar contenido viejo cuando cambian artículos o categorías.

## ADDED Requirements

### Requirement: Caché de salida de páginas públicas

La portada, las páginas de categoría, las publicaciones y las páginas institucionales SHALL guardarse en la caché de salida hasta 60 segundos, distinguiendo la consulta de búsqueda y la página.

#### Scenario: Segunda visita

- **WHEN** se visita dos veces la portada sin cambios entre medias
- **THEN** la segunda respuesta sale de la caché con el mismo HTML

#### Scenario: Búsqueda distinta

- **WHEN** se visita `/publicaciones?q=paneles` y luego `/publicaciones?q=baterias`
- **THEN** cada búsqueda tiene su propia respuesta

### Requirement: Páginas que no se cachean

El artículo, el formulario de comentarios y cualquier respuesta de error SHALL quedar fuera de la caché de salida.

#### Scenario: Lecturas del artículo

- **WHEN** se visita un artículo dos veces
- **THEN** el contador de lecturas sube en cada visita

### Requirement: Invalidación por cambios del CMS

Un cambio publicado en el bus de cambios del CMS SHALL vaciar las entradas afectadas: los cambios de artículos vacían las páginas con listados de artículos y los de categorías vacían todas las páginas públicas.

#### Scenario: Artículo publicado

- **WHEN** el CMS publica un cambio del módulo de artículos
- **THEN** la siguiente visita a la portada se genera de nuevo
