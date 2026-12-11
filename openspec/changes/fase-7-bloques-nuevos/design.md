# Diseño: bloques nuevos

## Context

Un bloque pasa por: dominio, contrato JSON, saneado, MongoDB, vista pública, historial, validación, IA y editor. Los tipos del editor se generan del contrato (cambio `fase-7-editor-typescript`).

## Goals / Non-Goals

**Goals:** cinco mejoras que se usan desde el primer artículo, sin código nuevo de terceros antes de que la persona lo pida.

**Non-Goals:** galería, comparativa, calculadora, y que la IA genere estos bloques.

## Decisions

### D1. Vídeo: enlace que se convierte en reproductor

La página pinta un enlace normal a YouTube. Al pulsarlo, `site.js` lo cambia por el reproductor de `youtube-nocookie.com`. Antes no sale ninguna petición a YouTube, ni siquiera por la miniatura, así que no hace falta consentimiento previo. Sin JavaScript, el enlace abre YouTube.

Se guarda solo el identificador de 11 caracteres. Se acepta cualquier dirección habitual de YouTube y se extrae.

### D2. El bloque «Anuncio» marca un sitio, no elige unidad

No guarda nada. Las unidades salen de la ubicación «Bloque Anuncio», que admite una por dispositivo, así que cambiarlas no obliga a tocar artículos. Si el artículo tiene bloques «Anuncio» y hay unidad activa, sustituyen al anuncio automático del cuerpo: manda quien edita.

Límites al pintar, por las políticas de AdSense: tres como máximo, nunca al principio ni al final, ni dos seguidos. En las páginas informativas no se ofrece ni se pinta.

### D3. Preguntas con `<details>`

Accesible y sin JavaScript. El `FAQPage` es uno por página y reúne todos los bloques. Google ya apenas muestra ese resultado enriquecido; se añade porque lo pide el plan y otros buscadores lo leen.

### D4. La IA no toca lo que no entiende

Preguntas, botón, vídeo, anuncio y cita con fuente se tratan como las imágenes: no se envían en la corrección y se reinsertan en su sitio. Reescribir una cita textual con fuente sería falsearla.

### D5. Los enlaces nuevos se comprueban como los demás

El botón y la fuente entran en el comprobador de enlaces caídos. Solo admiten rutas del sitio o `https`.

## Risks / Trade-offs

- **Volver a una versión anterior con bloques nuevos guardados**: esa versión falla al leer esos contenidos y los listados que los incluyan → `SourceUrl` solo se guarda si tiene valor, de modo que las citas actuales no se ven afectadas. Antes de volver atrás hay que quitar los bloques nuevos, o recuperar la versión anterior desde el historial.
- **Cookies de YouTube al reproducir** → el bloque lo avisa. Conviene mencionarlo en la política de cookies al publicar el primer vídeo.

## Migration Plan

Sin migración: los contenidos actuales no cambian.
