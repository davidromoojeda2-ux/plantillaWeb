# Bloques nuevos del editor (fase 7, entrega 6)

## Why

Para una sección de preguntas, un botón o un vídeo, hoy hay que apañarse con encabezados, avisos y enlaces sueltos. Las citas no enlazan su fuente, y el anuncio del cuerpo va siempre donde decide el sistema. El plan (sección 5.2) pide bloques propios para esto.

## What Changes

- **Preguntas frecuentes**: preguntas con respuesta desplegable y datos estructurados `FAQPage`.
- **Llamada a la acción**: título, texto y botón con enlace.
- **Vídeo de YouTube**: no se conecta con YouTube hasta que la persona pulsa reproducir.
- **Anuncio**: marca dónde va la publicidad en un artículo. Usa las unidades de la ubicación nueva «Bloque Anuncio» de `/admin/publicidad`.
- **Cita**: dirección de la fuente, opcional.
- La corrección con IA conserva estos bloques tal como están.

Fuera de esta entrega: índice de contenidos (el artículo ya lo genera solo), galería, comparativa y calculadora.

## Capabilities

### New Capabilities
- `content-blocks`: bloques de preguntas, llamada a la acción, vídeo, anuncio y fuente de las citas.

### Modified Capabilities

## Impact

- `Domain/ContentBlocks`, `Application` (contrato, saneado, validación, historial), `Infrastructure` (MongoDB, IA), vistas de bloques, `site.js`, estilos y editor.
- **HTML público**: solo cambia en los contenidos que usen un bloque nuevo. Las instantáneas no cambian.
- **Vuelta atrás**: una versión anterior no sabe leer los bloques nuevos. Ver el diseño.
