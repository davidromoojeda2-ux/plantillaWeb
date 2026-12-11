## ADDED Requirements

### Requirement: Preguntas frecuentes
El sistema SHALL ofrecer un bloque con una o más preguntas, cada una con su respuesta, y publicar sus datos estructurados.

#### Scenario: Página con preguntas
- **WHEN** se abre un contenido con uno o más bloques de preguntas
- **THEN** cada pregunta despliega su respuesta sin JavaScript
- **AND** la página incluye un único `FAQPage` con todas las preguntas y respuestas

#### Scenario: Pregunta incompleta
- **WHEN** se guarda una pregunta sin respuesta o una respuesta sin pregunta
- **THEN** el sistema lo rechaza e indica el bloque

#### Scenario: Página sin preguntas
- **WHEN** el contenido no tiene bloques de preguntas
- **THEN** la página no incluye `FAQPage`

### Requirement: Llamada a la acción
El sistema SHALL ofrecer un bloque con botón y enlace, y título y texto opcionales.

#### Scenario: Enlace no permitido
- **WHEN** el enlace no es una ruta del sitio ni una dirección `https`
- **THEN** el sistema lo rechaza

#### Scenario: Enlace externo
- **WHEN** el enlace apunta a otro sitio
- **THEN** se abre en otra pestaña con `rel="noopener"`

### Requirement: Vídeo de YouTube sin conexión previa
El sistema SHALL mostrar vídeos de YouTube sin contactar con YouTube hasta que la persona pulse reproducir.

#### Scenario: Antes de reproducir
- **WHEN** se abre una página con un vídeo
- **THEN** el HTML no contiene marcos ni imágenes de YouTube

#### Scenario: Reproducir
- **WHEN** la persona pulsa el vídeo
- **THEN** se carga el reproductor de `youtube-nocookie.com` en su lugar

#### Scenario: Direcciones de YouTube
- **WHEN** se pega una dirección de YouTube en cualquiera de sus formas habituales
- **THEN** se guarda solo el identificador del vídeo

### Requirement: Bloque «Anuncio»
El sistema SHALL colocar las unidades de la ubicación «Bloque Anuncio» donde el artículo tenga ese bloque, en lugar del anuncio automático del cuerpo.

#### Scenario: Artículo con bloque y unidad activa
- **WHEN** hay una unidad activa en «Bloque Anuncio»
- **THEN** el anuncio sale donde está el bloque y no sale el automático del cuerpo

#### Scenario: Sin unidad o publicidad apagada
- **WHEN** no hay unidad activa en esa ubicación
- **THEN** el bloque no pinta nada y el anuncio automático sigue su regla

#### Scenario: Límites
- **WHEN** hay más de tres bloques, dos seguidos, o uno al principio o al final
- **THEN** los que sobran no se pintan

### Requirement: Cita con fuente
El sistema SHALL permitir enlazar la fuente de una cita.

#### Scenario: Con fuente
- **WHEN** la cita tiene dirección de la fuente
- **THEN** la atribución enlaza a ella

#### Scenario: Sin fuente
- **WHEN** la cita no la tiene
- **THEN** su HTML es el mismo que antes

### Requirement: La corrección con IA conserva los bloques nuevos
El sistema SHALL mantener sin cambios, y en su posición relativa, los bloques de preguntas, llamada a la acción, vídeo, anuncio y cita con fuente al corregir con IA.

#### Scenario: Corregir un artículo
- **WHEN** se corrige un artículo que los contiene
- **THEN** siguen en el artículo con el mismo contenido
