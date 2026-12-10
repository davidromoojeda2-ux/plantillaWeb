# Spec Delta

## Purpose

Presentar el contenido con la estructura validada en el prototipo, accesible y sin alterar el SEO ni la publicidad.

## ADDED Requirements

### Requirement: Portada por secciones

La portada SHALL mostrar, tras el hero, «Lo último», «Más leídos», «Guías esenciales» y «Explora por temas». Una sección sin contenido no se pinta.

#### Scenario: Lo último

- **WHEN** hay cinco o más artículos publicados
- **THEN** el más reciente aparece como destacado y los cuatro siguientes en la rejilla

#### Scenario: Explora por temas

- **WHEN** una categoría principal activa tiene artículos publicados
- **THEN** aparece con su enlace y el número de artículos publicados en ella y en sus subcategorías, sin contar dos veces un artículo

#### Scenario: Sin destacados

- **WHEN** no hay artículos marcados como destacados
- **THEN** la sección «Guías esenciales» no aparece

### Requirement: Listados con salida útil

Las páginas de categoría SHALL mostrar los artículos más leídos de la categoría en su primera página. Una búsqueda sin resultados SHALL proponer los artículos más leídos del sitio.

#### Scenario: Búsqueda sin resultados

- **WHEN** se busca un texto que no coincide con ningún artículo
- **THEN** la página lo dice y enlaza artículos más leídos

### Requirement: Artículo legible

La página de artículo SHALL mostrar la fecha de publicación y, si se actualizó otro día, la de actualización; un índice del contenido; y enlaces a los artículos anterior, siguiente y relacionados.

#### Scenario: Artículo actualizado

- **WHEN** la fecha de actualización es de un día posterior a la de publicación
- **THEN** se muestran las dos fechas

### Requirement: Navegación accesible

Cada página pública SHALL tener un enlace para saltar al contenido y un único elemento `main`.

#### Scenario: Teclado

- **WHEN** se pulsa el tabulador al cargar una página pública
- **THEN** el primer elemento enfocado es el enlace que lleva al contenido principal

### Requirement: SEO y medición intactos

El rediseño SHALL conservar las URL, la etiqueta canonical, los metadatos, el JSON-LD, Consent Mode, GTM y el script de AdSense.

#### Scenario: Comparación de instantáneas

- **WHEN** se comparan las instantáneas anteriores y nuevas de una página
- **THEN** el contenido de `head` solo cambia en la hoja de fuentes
