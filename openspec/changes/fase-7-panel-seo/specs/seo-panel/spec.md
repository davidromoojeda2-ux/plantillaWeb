# Spec Delta

## Purpose

Ver qué frena a un artículo en el buscador y corregirlo desde el propio panel.

## ADDED Requirements

### Requirement: Revisión de lo publicado

El panel SHALL enseñar los artículos publicados con sus avisos y SHALL permitir filtrarlos por tipo de aviso.

#### Scenario: Artículo desactualizado

- **WHEN** un artículo lleva más de 12 meses sin editarse
- **THEN** aparece con ese aviso

#### Scenario: Destacar no es actualizar

- **WHEN** se destaca o se quita de destacados un artículo desactualizado
- **THEN** sigue desactualizado y su fecha pública no cambia

#### Scenario: Enlace interno a un artículo borrado

- **WHEN** un artículo enlaza a otro que ya no existe ni tiene redirección
- **THEN** aparece con un error que dice qué enlace es

#### Scenario: Enlace con redirección

- **WHEN** el artículo enlazado cambió de dirección y tiene redirección
- **THEN** no se marca como roto

#### Scenario: Enlace que en público da 404

- **WHEN** un enlace propio lleva a `/articulos/` con mayúsculas en el slug, con más de un segmento tras `/articulos/` o con una ruta relativa que desde la página del artículo no llega a un artículo, y la dirección no tiene redirección
- **THEN** se marca como roto

#### Scenario: Enlace propio con http

- **WHEN** un enlace a una dirección del propio dominio usa `http://` y el sitio usa `https://`
- **THEN** cuenta como enlace interno

#### Scenario: Enlace de un artículo a sí mismo

- **WHEN** un borrador, o un artículo con el slug recién cambiado, enlaza a su propia dirección
- **THEN** no se marca como roto

#### Scenario: Misma lectura en cualquier sistema

- **WHEN** el contenido enlaza con una ruta que empieza por «/»
- **THEN** se reconoce como enlace del sitio igual en Windows y en Linux

### Requirement: Vista previa de Google

La vista previa SHALL enseñar el título y la descripción que saldrán en la página pública.

#### Scenario: Título largo

- **WHEN** el título con el nombre del sitio no cabe
- **THEN** se ve recortado y se explica

#### Scenario: Sin descripción

- **WHEN** no hay resumen
- **THEN** se enseña lo que publicará el sitio y se avisa: hoy una descripción vacía, y Google elige un fragmento del texto

#### Scenario: Título que no cabe

- **WHEN** el título con el nombre del sitio no cabe en 600 píxeles
- **THEN** el aviso de la revisión y la vista previa lo dicen los dos, con la misma medida

### Requirement: Sugerencias de enlaces internos

Las sugerencias SHALL ser artículos publicados y relacionados, con su motivo.

#### Scenario: Ya enlazado

- **WHEN** el texto ya enlaza un artículo
- **THEN** no se sugiere

#### Scenario: El propio artículo

- **WHEN** se revisa un artículo publicado
- **THEN** no se sugiere a sí mismo, tampoco a la IA

#### Scenario: Nada relacionado

- **WHEN** ningún artículo coincide
- **THEN** se dice que no hay sugerencias

### Requirement: Permisos

La vista global SHALL exigir permiso para editar todos los artículos; la revisión de un artículo, poder editarlo.

#### Scenario: Autor

- **WHEN** una persona con rol Autor abre el inicio o `/admin/seo`
- **THEN** no recibe el resumen y no puede abrir el panel

### Requirement: Un solo criterio

El panel, el formulario y `content_health` SHALL dar los mismos avisos para el mismo artículo.

#### Scenario: Palabras

- **WHEN** se cuentan las palabras de un artículo con negritas o enlaces seguidos de puntuación
- **THEN** el formulario y el panel dan la misma cifra

#### Scenario: Recorte de content_health

- **WHEN** hay más artículos con avisos que `take`
- **THEN** salen primero los que tienen errores y luego los de más avisos

#### Scenario: Herramienta MCP

- **WHEN** un agente pide `content_health`
- **THEN** recibe la misma estructura que antes
