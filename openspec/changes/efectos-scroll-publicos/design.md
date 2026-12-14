# Design

## Context

Ver `proposal.md` (Why).

Estado actual que condiciona el diseño:

- `fase-6-diseno-publico` retiró `reveal.js`, los atributos `data-reveal` y su CSS (commit `1639c14`). La
  regla que dejó: **el contenido se ve aunque el script no cargue.**
- Queda movimiento en la entrada del hero (`home.css`, `heroFadeUp`), el pase de portadas
  (`hero-slides.js`), el zoom de la imagen al pasar el ratón (`public-pages.css`, `transform: scale(1.03)`),
  la sombra de la barra al bajar y la barra de progreso del artículo (`article.js`).
- `.post-card`, `.post-card__media`, `.latest__lead-media`, `.latest__thumb` y `.hero` llevan
  `overflow: hidden`, así que son contenedores de scroll para lo que tienen dentro. `body` y `main` no tienen
  `overflow`.
- Las vistas públicas son las únicas que usan estas clases: el admin no las pinta.
- Hay huecos de anuncio dentro del cuerpo del artículo (`aside.ad-slot`), entre los dos bloques de
  `.post-grid` de los listados y tras «Lo último» en la portada.

## Goals / Non-Goals

**Goals:**
- Que la portada y los listados vuelvan a tener movimiento al bajar.
- Que nada dependa de un script para verse.
- Que el artículo siga siendo cómodo de leer.

**Non-Goals:**
- Animar el admin, el pie o la cabecera.
- Cambiar el HTML público, las URL o cualquier etiqueta de publicidad.

## Approaches

| Opción | A favor | En contra |
|---|---|---|
| **A. CSS ligado al scroll (`animation-timeline: view()`)** (elegida) | Sin script. Sin soporte, la página queda como hoy. Sin cambios de HTML. El navegador lo anima fuera del hilo principal. | Va con la posición del scroll: al subir, los bloques se desvanecen otra vez. Firefox puede no tenerlo todavía y allí se ve estático. |
| B. Volver a `reveal.js` con protecciones (clase en `<html>`, tiempo máximo) | Funciona en todos los navegadores y se anima una sola vez. | Repite el riesgo que retiró la fase 6. Exige `data-reveal` en el HTML, que cambia las instantáneas, y un `nonce` más. |
| C. Animaciones disparadas por scroll (`animation-trigger`) | Animación por tiempo, una sola vez, sin script. | Soporte todavía escaso; casi nadie la vería. |

## Decisions

### D1. Todo dentro de tres condiciones

```css
@media screen and (prefers-reduced-motion: no-preference) {
    @supports (animation-timeline: view()) { … }
}
```

Fuera de ellas, la hoja no aplica nada. El estado inicial de cada bloque es el de siempre: visible. La
animación usa `animation-fill-mode: both`. Antes de su tramo, un bloque está transparente, pero en ese momento
está por debajo de la pantalla. Después del tramo queda como sin animación.

### D2. El tramo de cada bloque: el primer 20 % de su paso por la pantalla

`animation-range: cover 0% cover 20%`. Para una tarjeta de 400 px en una pantalla de 900 px el tramo dura
260 px de scroll. Lo que está en la mitad superior de la pantalla al cargar ya ha pasado su tramo y se ve
entero. Solo lo que asoma por el borde inferior se ve a medias hasta que se baja un poco.

La cascada por columna suma un escalón de 4 %: `--se-step` vale 0, 1, 2 o 3 según la columna, y el tramo es
`cover calc(var(--se-step) * 4%) cover calc(20% + var(--se-step) * 4%)`. Las columnas salen de los mismos
puntos de corte que las rejillas (`.post-grid`: 2 desde 640 px y 3 desde 1024 px; `.topics`: 2 y 4; `.guides`:
una fila desde 768 px; `.most-read__list`: 2 desde 768 px).

### D3. Las tarjetas declaran su propia línea de tiempo

`overflow: hidden` convierte a la tarjeta y a su marco de imagen en contenedores de scroll. Una imagen con
`view()` buscaría el scroll en su marco, que no se mueve, y no se animaría. Por eso cada tarjeta declara
`view-timeline: --se-card block`, y la tarjeta y su imagen usan esa línea. Así van sincronizadas. Igual con
`--se-head` (cabecera y raya), `--se-guide` (guía y número) y `--se-hero` (hero, fondo y texto).

### D4. Propiedades de transformación sueltas

Las animaciones usan `translate` y `scale`, no `transform`. Así no pisan el zoom al pasar el ratón
(`transform: scale(1.03)`) ni ninguna otra transformación existente: el navegador las compone.

### D5. Hero: tramo de salida

El fondo (`.hero__slides`) se desplaza hasta un 30 % de su alto y el texto (`.hero__intro`) se desvanece y
sube 48 px, ambos en el tramo `exit` del hero. El fondo se mueve más despacio que la página (30 %), así que el
hueco que deja arriba siempre queda fuera de la pantalla. La entrada animada del texto sigue en sus hijos; la
salida va en el contenedor, así que no chocan.

### D6. Duración

`animation-duration: 1ms`. Con una línea de tiempo de scroll, el navegador estira la duración al tramo entero.
No vale `0s`, que no anima. Tampoco `auto`: Firefox pide una duración positiva para animar con el scroll.

### D7. Anuncios

Ningún selector toca `.ad-slot` ni un antecesor suyo. Se animan tarjetas y piezas sueltas, nunca secciones
enteras. Si un anuncio se moviera o se transparentara, podría contar como contenido que llama la atención
sobre la publicidad y alteraría la medición de su visibilidad.

## Risks / Trade-offs

- **Al subir, los bloques vuelven a desvanecerse** → es lo propio de una animación ligada al scroll y solo
  ocurre en el borde inferior de la pantalla.
- **Firefox** → si no tiene `animation-timeline`, ve la página como hoy (D1).
- **LCP** → el hero no cambia al cargar: su salida empieza al bajar. La primera tarjeta de los listados empieza su
  tramo en 0 (sin escalón), así que, si asoma al cargar, ya es visible en parte.
- **Rastreadores** → Googlebot pinta con una ventana tan alta como la página, así que todo queda dentro y
  visible. Sin soporte, igual que hoy.
