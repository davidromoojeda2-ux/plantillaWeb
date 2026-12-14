# Proposal

## Why

El sitio público se quedó sin movimiento al bajar por la página. El rediseño (`fase-6-diseno-publico`, ajuste
de implementación) retiró `reveal.js`: las tarjetas empezaban invisibles y solo aparecían cuando el script se
ejecutaba, así que si el script fallaba la portada se quedaba vacía. La decisión era correcta, pero dejó la
portada y los listados planos.

La persona pide el 14/12/2026 recuperar el dinamismo con un nivel «equilibrado»: movimiento visible en la
portada y los listados, y casi nada en el artículo, que es donde se lee.

## What Changes

- **Animaciones disparadas por el scroll solo con CSS** (`timeline-trigger`), en una hoja nueva,
  `paginaWeb/Styles/components/scroll-effects.css`: cuando un bloque asoma, aparece en 0,7 s, una sola vez.
  Donde no hay disparadores pero sí animaciones ligadas al scroll (`animation-timeline`), el bloque se anima
  al ritmo del scroll. Sin script: un navegador sin soporte, la impresión o quien pide movimiento reducido ven
  la página como hoy.
- **Portada y listados**:
  - Las cabeceras de sección aparecen subiendo y su raya amarilla se dibuja de izquierda a derecha.
  - Las tarjetas de «Lo último», los listados, «Sigue leyendo» y «Más leídos» aparecen en cascada por columna.
    Su imagen pasa de un ligero zoom a su tamaño.
  - En «Guías esenciales», los números 01, 02… entran desde la izquierda.
  - Los temas de «Explora por temas» aparecen en cascada.
  - El panel de la calculadora aparece subiendo.
  - En el hero de la portada, el fondo baja más despacio que la página (parallax) y el texto se desvanece
    al salir.
- **Artículo**: solo se animan las imágenes, las tablas y la ficha del autor. El texto no se anima.
- **No se mueve nunca**: los huecos de anuncio y lo que los contiene, la barra de navegación, el índice fijo
  y el texto que se lee.

Fuera de alcance: el admin, el pie, la barra de progreso del artículo y la entrada animada del hero, que ya
existen y no cambian.

## Capabilities

### New Capabilities

- `public-scroll-motion`: movimiento del sitio público al hacer scroll, sin script, sin ocultar contenido y
  sin tocar los anuncios.

### Modified Capabilities

- Ninguna especificación vigente cambia. Revisa el ajuste de `fase-6-diseno-publico` que retiró `reveal.js`:
  vuelve el movimiento y se mantiene la condición de que el contenido se vea sin script.

## Impact

- **HTML público:** no cambia. Los efectos usan las clases que ya existen y las instantáneas no cambian.
- **Estilos:** `scroll-effects.css` nuevo, importado en `paginaWeb/Styles/tailwind.css` tras
  `public-pages.css`, y la hoja compilada `wwwroot/css/tailwind.css`.
- **Scripts:** ninguno.
- **Publicidad:** ningún hueco de anuncio ni contenedor suyo lleva animación, ni opacidad, ni transformación.
- **Rendimiento:** solo se animan `opacity`, `translate` y `scale`, que no mueven la maquetación (sin CLS) y el
  navegador puede animar fuera del hilo principal.
