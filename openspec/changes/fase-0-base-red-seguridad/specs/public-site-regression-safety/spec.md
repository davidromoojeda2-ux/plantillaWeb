# Spec Delta

## Purpose

Fija el comportamiento y el HTML del sitio público para que las refactorizaciones de las fases siguientes no cambien lo que ven los visitantes, Google y AdSense sin que se note.

## ADDED Requirements

### Requirement: Rutas públicas comprobadas

Las pruebas de integración SHALL arrancar la aplicación completa contra un MongoDB efímero con datos de prueba deterministas y comprobar el código de respuesta y el tipo de contenido de portada, artículo, categoría, publicaciones, páginas informativas, quiénes somos, contacto, búsqueda, `robots.txt`, `ads.txt`, sitemaps y *health checks*.

#### Scenario: Página existente

- **WHEN** se pide una ruta pública con datos sembrados
- **THEN** la respuesta es `200` con el tipo de contenido esperado

#### Scenario: Página inexistente

- **WHEN** se pide un artículo o una categoría que no existe
- **THEN** la respuesta es `404`

### Requirement: SEO comprobado

Las pruebas SHALL verificar en las páginas públicas la etiqueta canonical, el JSON-LD válido y la presencia del script de AdSense y de Google Tag Manager.

#### Scenario: Artículo publicado

- **WHEN** se pide un artículo publicado
- **THEN** el HTML contiene una canonical absoluta y al menos un bloque JSON-LD que se puede analizar

### Requirement: Instantáneas del HTML

Las pruebas SHALL guardar una instantánea normalizada del HTML de las páginas públicas principales y fallar si el HTML cambia sin aceptar la nueva instantánea.

#### Scenario: Refactorización sin cambios visibles

- **WHEN** se refactoriza una vista sin cambiar su resultado
- **THEN** las instantáneas siguen coincidiendo

#### Scenario: Cambio intencionado

- **WHEN** una fase cambia el HTML a propósito
- **THEN** la prueba falla hasta que se revisa y se acepta la nueva instantánea
