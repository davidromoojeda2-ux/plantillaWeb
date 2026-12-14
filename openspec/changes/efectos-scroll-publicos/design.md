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
- Que la portada y los listados vuelvan a tener movimiento al bajar, y que se note.
- Que nada dependa de un script para verse.
- Que el artículo siga siendo cómodo de leer.

**Non-Goals:**
- Animar el admin, el pie o la cabecera.
- Cambiar el HTML público, las URL o cualquier etiqueta de publicidad.

## Approaches

| Opción | A favor | En contra |
|---|---|---|
| **A. Animaciones disparadas por el scroll (`timeline-trigger` + `animation-trigger`)** (elegida, con B de respaldo) | Sin script ni cambios de HTML. Animación por tiempo (0,7 s), una sola vez, como `reveal.js`: se ve aunque se baje deprisa. | Solo en Chromium por ahora (Chrome, Edge, Brave). Lo que está por debajo de la pantalla espera oculto hasta entrar. |
| B. CSS ligado al scroll (`animation-timeline: view()`) | Sin script. Más soporte (también Safari). | Va al ritmo de la rueda y termina en el cuarto inferior de la pantalla: en la primera versión apenas se percibía. Al subir se deshace. |
| C. Volver a `reveal.js` con protecciones | Funciona en todos los navegadores. | Repite el riesgo que retiró la fase 6. Exige `data-reveal` en el HTML, que cambia las instantáneas, y un `nonce` más. |

**Revisión (14/12/2026).** La primera versión usaba solo B. En `localhost:5034` los efectos estaban activos (37
animaciones en la portada) pero no se notaban: cada bloque terminaba su animación tras subir entre un 20 y un
43 % de la pantalla, junto al borde inferior y a la velocidad de la rueda. La persona eligió A. B queda para
los navegadores con líneas de tiempo de scroll pero sin disparadores.

## Decisions

### D1. Todo dentro de las condiciones de soporte

```css
@media screen and (prefers-reduced-motion: no-preference) {
    @supports (timeline-trigger: --se view() entry 15%) { /* A */ }
    @supports (animation-timeline: view()) and (not (timeline-trigger: --se view() entry 15%)) { /* B */ }
    @supports (animation-timeline: view()) { /* hero */ }
}
```

Fuera de ellas, la hoja no aplica nada y cada bloque está visible, como siempre. A y B son excluyentes: un
navegador aplica una de las dos o ninguna.

### D2. Disparo: al asomar un 15 %, 0,7 s, una vez

`timeline-trigger: --se view() entry 15% exit 100%` y `animation-trigger: --se play-forwards`. El disparador
se activa cuando el bloque ha entrado un 15 % y se reproduce hacia delante una sola vez: al subir no se
deshace. Hasta entonces la animación está en pausa en su primer fotograma (`animation-fill-mode: both`), así
que el bloque espera oculto. Lo que está en pantalla al cargar se dispara al abrir la página.

Subida de 32 px con `cubic-bezier(0.16, 1, 0.3, 1)`, en 700 ms. La imagen de la tarjeta baja de `scale: 1.1`
en 1,1 s; la raya de la cabecera se dibuja en 600 ms con 200 ms de retraso; el número de la guía entra 28 px
desde la izquierda con 150 ms de retraso.

La cascada por columna es un retraso: `animation-delay: calc(var(--se-step, 0) * 90ms)`. `--se-step` vale 0,
1, 2 o 3 según la columna, con los mismos puntos de corte que las rejillas (`.post-grid`: 2 desde 640 px y 3
desde 1024 px; `.topics`: 2 y 4; `.guides`: una fila desde 768 px; `.most-read__list`: 2 desde 768 px).

### D3. Un solo nombre de disparador, `--se`

Cada bloque declara `timeline-trigger: --se …`. La imagen, la raya y el número usan `animation-trigger: --se`
y encuentran el del bloque que los contiene, que es el más cercano. Dos bloques con el mismo nombre no se
interfieren: comprobado en el navegador, un bloque que entra no dispara a otro de más abajo. Así la imagen no
depende de su marco con `overflow: hidden`.

En B pasa lo mismo con las líneas de tiempo: la tarjeta declara `view-timeline: --se block` y su imagen usa
`animation-timeline: --se`, porque con `view()` buscaría el scroll en su marco, que no se mueve.

### D4. Propiedades de transformación sueltas

Las animaciones usan `translate` y `scale`, no `transform`. Así no pisan el zoom al pasar el ratón
(`transform: scale(1.03)`) ni ninguna otra transformación existente: el navegador las compone.

### D5. Hero: tramo de salida, siempre ligado al scroll

El fondo (`.hero__slides`) se desplaza hasta un 30 % de su alto y el texto (`.hero__intro`) se desvanece y
sube 48 px, ambos en el tramo `exit` del hero (`view-timeline: --se-hero`). Aquí el efecto debe seguir al
scroll, así que no usa disparador. El fondo se mueve más despacio que la página, así que el hueco que deja
arriba siempre queda fuera de la pantalla. La entrada animada del texto sigue en sus hijos; la salida va en el
contenedor, así que no chocan.

### D6. Duración en B

`animation-duration: 1ms`. Con una línea de tiempo de scroll, el navegador estira la duración al tramo entero.
No vale `0s`, que no anima. Tampoco `auto`: Firefox pide una duración positiva para animar con el scroll. El
tramo es `cover calc(var(--se-step, 0) * 4%) cover calc(20% + var(--se-step, 0) * 4%)`.

### D7. Anuncios

Ningún selector toca `.ad-slot` ni un antecesor suyo. Se animan tarjetas y piezas sueltas, nunca secciones
enteras. Si un anuncio se moviera o se transparentara, podría contar como contenido que llama la atención
sobre la publicidad y alteraría la medición de su visibilidad.

## Risks / Trade-offs

- **Bloques ocultos hasta entrar (A)** → solo con soporte y sin depender de un script: el disparador es del
  propio navegador. Si se carga la página a media altura, lo que queda por encima se anima al volver a subir.
- **Soporte** → Chromium tiene A; un navegador con líneas de tiempo de scroll y sin disparadores usa B; sin
  ninguna de las dos, la página se ve como antes.
- **LCP** → el hero no cambia al cargar: su salida empieza al bajar. Lo que está en pantalla al cargar se
  dispara de inmediato.
- **Rastreadores** → el texto sigue en el HTML y la opacidad no impide indexarlo. Googlebot pinta con una
  ventana tan alta como la página, así que todo entra en pantalla y se dispara.
