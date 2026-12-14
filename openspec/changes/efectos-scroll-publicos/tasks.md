## 1. Estilos

- [x] 1.1 `paginaWeb/Styles/components/scroll-effects.css` con las tres condiciones (D1), los fotogramas y el
  tramo común (D2, D6), importado en `tailwind.css` tras `public-pages.css`.
- [x] 1.2 Cabeceras de sección y raya (`--se-head`).
- [x] 1.3 Tarjetas e imágenes (`--se-card`) de `.post-card`, `.latest__lead` y `.latest__item`; cascada de
  `.post-grid` por columnas.
- [x] 1.4 «Más leídos», panel de la calculadora, guías con su número (`--se-guide`) y temas en cascada.
- [x] 1.5 Hero: parallax del fondo y salida del texto (`--se-hero`).
- [x] 1.6 Artículo: `.article-figure`, `.table-responsive-wrapper` y `.author-card`.

## 2. Verificación

- [x] 2.1 `pnpm run build:css` en `paginaWeb/`.
- [x] 2.2 En Chrome, sobre páginas con el marcado de las instantáneas: bloques en la mitad superior visibles al
  cargar, cascada por columna, parallax del hero, ningún `.ad-slot` ni antecesor suyo con animación y anchos
  de 375, 768 y 1280 px. Movimiento reducido: las 16 reglas están dentro de
  `@media screen and (prefers-reduced-motion: no-preference)` (comprobado en el CSSOM; el navegador de prueba
  no emula esa preferencia).
- [x] 2.3 `dotnet build paginaWeb.slnx -c Release -p:SkipTailwind=true` y `dotnet test paginaWeb.slnx -c Release`
  en verde (1941 pruebas), con las instantáneas sin cambios.

## 3. Cierre

- [x] 3.1 Nota en el ajuste de `fase-6-diseno-publico` que retiró `reveal.js`, enlazando este cambio.

## 4. Revisión: que se note (14/12/2026)

- [x] 4.1 Diagnóstico en `localhost:5034`: 37 animaciones activas en la portada, pero cada una terminaba tras
  subir entre un 20 y un 43 % de la pantalla, a la velocidad de la rueda.
- [x] 4.2 Disparadores (`timeline-trigger` + `animation-trigger: --se play-forwards`) con 0,7 s y cascada por
  retraso de 90 ms (D2, D3); la versión ligada al scroll queda de respaldo (D1, D6). El hero no cambia (D5).
- [x] 4.3 `pnpm run build:css` y verificación en Chrome sobre páginas con el marcado de las instantáneas: lo que
  está en pantalla se anima al cargar, lo de abajo espera en pausa y se anima al entrar, al subir no se
  deshace, cascada de 90 ms a 768 y 1280 px, artículo a 375 px sin texto animado, ningún `.ad-slot` ni
  antecesor suyo con animación, y el bloque de respaldo inactivo donde hay disparadores.
- [x] 4.4 `dotnet build` y `dotnet test` en verde (1941 pruebas), instantáneas sin cambios.
