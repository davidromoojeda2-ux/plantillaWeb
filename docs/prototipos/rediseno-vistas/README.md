# Prototipos del rediseño de vistas

Maqueta del rediseño de unautonomo.com: panel de administración, sitio público en escritorio, sitio público en celular y la calculadora solar. Son prototipos para decidir el diseño. **No son código de producción** y no cambian nada del sitio: llevarlos a las vistas Razor o Blazor exige su propio cambio de OpenSpec, porque las instantáneas HTML vigilan el HTML público, las URL y los bloques de AdSense.

## Cómo verlos

En local, desde esta carpeta:

```powershell
python -m http.server 8000
```

Abre `http://localhost:8000/visor.html` y elige una vista. Los enlaces entre vistas funcionan dentro del visor.

También están en el lienzo de diseño de Claude (privado; pide acceso a quien lo creó): https://claude.ai/artifact/WAuALoKNLJLXWwmGX5nt3N. Tiene tres páginas: Admin, Sitio público y Celular.

Las capturas de `capturas/` sirven para revisarlas sin abrir nada.

## Qué hay

| Grupo | Archivos | Ancho |
|---|---|---|
| Admin | `Main`, `Articulos`, `Editor` | 1440 px |
| Sitio público | `Portada`, `Categoria`, `Articulo`, `Calculadora` | 1440 px |
| Sitio público en celular | `MovilPortada`, `MovilCategoria`, `MovilArticulo`, `MovilCalculadora`, `MovilMenu` | 390 px |
| Componentes | `SiteHeader`, `SiteFooter`, `SiteHeaderMovil`, `SiteFooterMovil` | según la vista |

- `*.dc.html`: cada vista o componente, en el formato del lienzo (plantilla con `{{…}}`, `sc-if`, `sc-for` y una clase con el estado).
- `canvas.json`: posición de cada tablero en el lienzo.
- `assets/`: logotipos.
- `visor.html`: visor mínimo para abrir los `.dc.html` fuera del lienzo. No es el motor del lienzo: solo interpreta lo que usan estas vistas.
- `verificar.py`: comprobaciones y capturas (ver abajo).

## Decisiones de diseño

- **Paleta**: azul `#003566` (con `#004F99`, `#001933` y `#000E24`), amarillo `#FFC300` y oro `#FFD500`. Tintes `#E5F3FF` y `#CCE6FF`. El texto oscuro sobre amarillo usa `#664E00`.
- **Navbar**: se mantiene el actual (68 px, logo, enlaces y botón «Únete»). Se añade el enlace **Calculadora**.
- **Calculadora solar**: página propia con un flujo de cinco pasos (inmueble, consumo, tejado, batería y resultado). Puedes volver a cualquier paso ya visto, pero no saltar a uno sin ver. El panel «Tu recorrido» resume tus respuestas.
- **Celular**:
  - El menú es el panel amarillo del navbar actual, con Categorías como acordeón. El botón de WhatsApp aparece abajo como propuesta; hoy se oculta por debajo de 900 px.
  - Una sola columna y áreas táctiles de 44 px o más.
  - Las rejillas se convierten en filas con miniatura, y las guías esenciales en un carrusel horizontal.
  - En el artículo, el índice se pliega y la tabla comparativa pasa a una lista por aspecto para no desbordar.
  - En la calculadora, las acciones van en una barra fija abajo junto al ahorro estimado, y «Tu recorrido» se puede plegar.
- **Publicidad**: bloques de 300 × 250 en celular, siempre separados de botones y controles interactivos.

## Cifras de la calculadora

Las cifras son **supuestos de ejemplo** y la vista los muestra como tales:

- precio de la luz: 0,20 €/kWh;
- excedentes: 0,06 €/kWh;
- instalación: 1,30 €/W;
- batería de 5 kWh: 4.000,00 €.

Todos los precios llevan IVA. Antes de publicar una calculadora real, el equipo editorial debe revisar estos valores y las producciones por zona (contenido YMYL), y el texto debe seguir pidiendo el estudio de un instalador.

## Verificación

```powershell
pip install playwright
python docs/prototipos/rediseno-vistas/verificar.py
```

El script abre cada vista con Playwright, sin servidor, y comprueba:

- que no haya errores de JavaScript;
- que ninguna vista de celular desborde a lo ancho (390 px);
- que el menú y el índice del artículo se abran y se cierren;
- que la calculadora dé los resultados esperados con las respuestas por defecto y con otras respuestas.

También regenera las capturas. Usa Microsoft Edge si está instalado; si no, el Chromium de Playwright. Con `--sin-capturas` solo verifica.
