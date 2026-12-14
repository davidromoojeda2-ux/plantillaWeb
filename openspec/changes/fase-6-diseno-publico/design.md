# Design

## Context

- La maqueta está en `docs/prototipos/rediseno-vistas/` (HTML y capturas). Copia la cabecera y el hero actuales, así que esos dos bloques solo cambian de color.
- Las vistas ya están divididas en componentes (fase 3), con instantáneas HTML que obligan a revisar cada cambio.

Decisiones de la persona (10 de diciembre de 2026):

| Tema | Decisión |
|---|---|
| Colores | Los de la maqueta |
| Calculadora solar | Aparte, cuando alguien revise las cifras |
| Pantallas del admin | Fase 7 |
| Orden con la fase 4 | Primero la 6, con el hueco de los anuncios reservado |

## Goals / Non-Goals

**Goals**: una sola fuente de color; portada, listados, artículo y pie según la maqueta; huecos de anuncio sin saltos; accesibilidad AA.

**Non-Goals**: calculadora, gestor de anuncios, rediseño del admin, cambios de URL o de datos estructurados.

## Decisions

### D1. Tokens y sustitución mecánica
| Token | Antes | Ahora |
|---|---|---|
| `brand-ink` | — | `#000E24` |
| `brand-950` | `#001D4A` suelto | `#001933` |
| `brand-900` | `#00296B` | `#003566` |
| `brand-700` | `#003F88` | `#00427F` (punto medio; la maqueta no lo define) |
| `brand-500` | `#00509D` | `#004F99` |
| `brand-100`, `brand-50` | — | `#CCE6FF`, `#E5F3FF` |
| `accent` | `#FDC500` | `#FFC300` |
| `accent-light` | `#FFD500` | `#FFD500` |
| `accent-ink` | — | `#664E00` (texto atenuado sobre amarillo) |

La sustitución va en su propio commit: `[#00296B]` pasa a `brand-900`, y las transparencias escritas a mano (`rgb(0 41 107 / x)`) a `color-mix` sobre el token. Se mantienen los nombres `accent` y `accent-light` que ya usaba el proyecto en vez de los `accent-500/400` del plan: renombrarlos no aporta nada. Una prueba de arquitectura impide que vuelvan los códigos de marca.

### D2. El admin hereda el color, no el diseño
El admin comparte `tailwind.css` y los componentes con el sitio público. Dejar sus códigos antiguos mezclaría dos azules en la misma pantalla, así que entra en la sustitución mecánica. No cambia su estructura.

### D3. Estilos nuevos en `public-pages.css`
Las secciones nuevas van en un archivo propio con prefijos por componente. Se borra de `home.css` lo que deja de usarse (paneles de entradas, texto persuasivo, mosaico). `tokens-compat.css` sigue mientras `navbar.css`, `home.css` y `energy-theme.css` usen sus alias.

### D4. «Guías esenciales» son los artículos destacados
No existe un tipo «guía». El equipo editorial ya marca artículos como destacados; se muestran hasta tres, primero los que no aparecen en «Lo último». Sin destacados, la sección no se pinta.

### D5. Recuentos y más leídos por categoría
- `ICategoryService.GetPublishedArticleCountsAsync` cuenta con `GetPublishedCategorySignalsAsync`, que ya usa el pie. La portada carga como mucho 50 artículos y contar sobre ellos daría cifras falsas.
- `IArticleRepository.GetMostReadByCategoryAsync` para la categoría. Solo se pinta en la primera página y si hay al menos dos artículos.

### D6. Huecos de anuncio
View Component `AdSlot` con formatos cerrados (`Leaderboard` 970×90, en móvil 300×250; `Sidebar` 300×600; `InArticle`, alto mínimo 250). El alto sale del CSS. `AdSlots:ShowReserved` decide si se pinta: `true` en desarrollo, `false` por defecto. Una caja vacía con la palabra «Publicidad» en producción empeora la página y puede confundir en la revisión de AdSense. La fase 4 rellenará el mismo componente con la unidad real. Alternativa descartada: pintar siempre la caja.

Los anuncios automáticos que tenga activos la cuenta de AdSense no pasan por estos huecos.

### D7. Anuncio dentro del artículo
Los bloques del cuerpo se pintan con un solo parcial. El hueco va a mitad del cuerpo: antes del `h2` que queda más cerca de la mitad, si hay al menos tres `h2`. Los artículos cortos no llevan anuncio interior.

### D8. Elementos de la maqueta que no se hacen
- Calculadora (enlace, paneles y tarjeta): decisión de la persona.
- Recuadro «En resumen»: pide viñetas que el artículo no tiene; el resumen ya está bajo el título.
- Selector «Ordenar» de la categoría: crearía URL nuevas. (Se hizo después, con la canonical sin el orden: cambio `filtros-listados-y-pie`.)
- Aviso «consulta a un profesional» del pie: sí se incluye; es texto de la maqueta.

## Risks / Trade-offs

- **Conflicto con `paginas-fijas-en-bd`** en `HomeController`, `ContentServiceTests` e instantáneas de contacto y quiénes somos → zonas distintas y aviso en el cierre.
- **Se pierden textos de la portada** («Explora nuestros artículos por categoría») → los sustituyen enlaces a todas las categorías con su recuento.
- **El admin cambia de tono** sin revisión pantalla a pantalla → solo color, contraste igual o mejor (`#003566` sobre blanco, 12:1).

## Ajustes durante la implementación

- En la columna del artículo el anuncio va antes del índice: el índice queda fijo al bajar y, en el orden de la maqueta, taparía el anuncio (contrario a las políticas de AdSense).
- Las tarjetas ya no aparecen con animación al hacer scroll: el contenido se ve aunque el script no cargue. Se retira `reveal.js`. (Revisado en `efectos-scroll-publicos`: el movimiento vuelve solo con CSS, sin script y sin ocultar contenido.)
- Al integrar `paginas-fijas-en-bd`, `PaginaFija.cshtml` usa `div` en lugar de un segundo `main` y las pantallas de «Secciones» pasan a los tokens.
