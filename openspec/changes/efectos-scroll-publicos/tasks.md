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
