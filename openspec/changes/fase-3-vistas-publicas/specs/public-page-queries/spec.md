# Spec Delta

## Purpose

Que cada página pública se obtenga con una sola consulta de solo lectura sobre un lector público, y que los controladores públicos se limiten a traducir el resultado a HTTP.

## ADDED Requirements

### Requirement: Una consulta por página

Cada acción pública que pinta una página (portada, artículo, categoría, publicaciones y página informativa) SHALL obtener todos sus datos con una sola consulta de página que devuelve `Result`, y el controlador SHALL limitarse a elegir entre vista, 404 o redirección.

#### Scenario: Artículo publicado

- **WHEN** se visita `/articulos/{slug}` de un artículo publicado
- **THEN** la consulta devuelve el artículo con su categoría, subcategoría, portada, comentarios aprobados, recomendados, anterior y siguiente, documentos y redes para compartir, y la página se pinta como antes

#### Scenario: Artículo inexistente o no publicado

- **WHEN** se visita `/articulos/{slug}` de un artículo que no existe o está en borrador, programado o en revisión
- **THEN** la consulta devuelve `NotFound` y la respuesta es 404

#### Scenario: Categoría inexistente

- **WHEN** se visita `/categoria/{slug}` de una categoría que no existe
- **THEN** la respuesta es 404

### Requirement: Lector público como única fuente de las consultas

Las consultas de página SHALL leer el contenido solo a través del lector público, que expone únicamente lecturas de contenido publicado más el registro de una lectura de artículo.

#### Scenario: Sustituir la fuente

- **WHEN** las consultas se ejecutan con un lector público de prueba
- **THEN** devuelven las páginas sin tocar servicios de administración ni repositorios

### Requirement: Contador de lecturas del artículo

Visitar un artículo publicado SHALL sumar una lectura después de leerlo, de modo que la página muestra el número anterior a la visita.

#### Scenario: Primera visita

- **WHEN** se visita un artículo con 10 lecturas
- **THEN** la página muestra «10 lecturas» y el artículo queda con 11

### Requirement: Envío de comentarios como comando

El formulario de comentarios SHALL enviarse con un comando que devuelve `Result`; el controlador solo traduce el resultado en el mensaje y la redirección al artículo.

#### Scenario: Comentario válido

- **WHEN** un visitante envía un comentario válido
- **THEN** queda pendiente de moderación y el visitante vuelve al artículo con el aviso de éxito

#### Scenario: Comentario inválido

- **WHEN** faltan campos obligatorios
- **THEN** no se guarda nada y el visitante vuelve al artículo con el aviso de error
