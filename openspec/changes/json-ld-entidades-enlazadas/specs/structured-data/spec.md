# Spec Delta

## Purpose

JSON-LD de las páginas públicas: qué entidades describe cada página y cómo se enlazan entre sí y entre páginas mediante identificadores estables.

## ADDED Requirements

### Requirement: Identificadores de la organización y del sitio

El bloque `Organization` de todas las páginas públicas SHALL llevar `@id` igual a la dirección base seguida de `/#organization`. El bloque `WebSite` SHALL llevar `@id` igual a la dirección base seguida de `/#website` y SHALL declarar `publisher` con el `@id` de la organización.

#### Scenario: Portada

- **WHEN** se pide la portada con la dirección base `https://unautonomo.com`
- **THEN** el bloque `Organization` tiene `@id` `https://unautonomo.com/#organization`
- **AND** el bloque `WebSite` tiene `@id` `https://unautonomo.com/#website` y `publisher` `{"@id": "https://unautonomo.com/#organization"}`

### Requirement: Editor del artículo enlazado

El `publisher` de un `NewsArticle` SHALL llevar el `@id` de la organización y SHALL conservar su nombre, su URL y su logotipo. Cuando el artículo no tiene autor con nombre, el `author` SHALL ser la organización con ese mismo `@id`.

#### Scenario: Artículo con autor

- **WHEN** se pide un artículo publicado
- **THEN** su `publisher` tiene `@id` `{base}/#organization`, `name`, `url` y `logo`

#### Scenario: Artículo sin autor con nombre

- **WHEN** se pide un artículo cuyo autor no tiene nombre
- **THEN** su `author` es una `Organization` con `@id` `{base}/#organization`

### Requirement: Autor con identidad única

Un autor con página pública SHALL llevar `@id` igual a la URL absoluta de esa página seguida de `#autor`, tanto en el `author` de sus artículos como en la `mainEntity` de su `ProfilePage`. Un autor sin página pública SHALL quedar sin `@id`.

#### Scenario: Mismo autor en dos páginas

- **WHEN** se piden un artículo de un autor con página `/autores/ana-lopez` y la página de ese autor
- **THEN** el `author` del artículo y la `mainEntity` del perfil tienen el mismo `@id`, `https://unautonomo.com/autores/ana-lopez#autor`

#### Scenario: Autor sin página

- **WHEN** el autor de un artículo tiene nombre pero no página pública
- **THEN** su `author` lleva `@type` y `name`, sin `@id`

### Requirement: Páginas que pertenecen al sitio

Los bloques `NewsArticle`, `ProfilePage`, `CollectionPage`, `WebPage`, `AboutPage` y `ContactPage` SHALL declarar `isPartOf` con el `@id` del sitio.

#### Scenario: Categoría

- **WHEN** se pide una página de categoría
- **THEN** su `CollectionPage` tiene `isPartOf` `{"@id": "{base}/#website"}`

### Requirement: Solo se añaden propiedades

El cambio SHALL conservar en cada página los mismos bloques JSON-LD, en el mismo orden y con los mismos `@type`, y todas sus propiedades y valores anteriores. Las URL, la etiqueta canonical, Consent Mode, GTM y AdSense SHALL quedar igual.

#### Scenario: Instantáneas

- **WHEN** se comparan las instantáneas HTML anteriores y nuevas de cada página
- **THEN** las diferencias están solo dentro de los bloques `application/ld+json`
- **AND** consisten solo en propiedades `@id`, `isPartOf` y `publisher` añadidas
