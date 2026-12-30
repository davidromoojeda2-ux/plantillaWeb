# Prueba de anuncios

`prueba_anuncios.py` mide una página en móvil (390 × 844) y escritorio (1366 × 768) y compara dos mediciones, para saber si un cambio de diseño quita espacios de anuncio, mueve más la página o la hace más lenta.

## Uso

Con Python 3.12, desde la raíz del repositorio. La primera vez: `pip install playwright` y `python -m playwright install chromium`.

```bash
python tools/publicidad/prueba_anuncios.py medir https://<entorno-de-pruebas>/articulos/<slug> --salida antes.json
python tools/publicidad/prueba_anuncios.py medir https://<entorno-de-pruebas>/articulos/<slug> --salida despues.json
python tools/publicidad/prueba_anuncios.py comparar antes.json despues.json
```

- Hace tres pasadas por dispositivo, una detrás de otra, y guarda la mediana y cada pasada. No guardes los JSON en el repositorio.
- Mide las dos veces la misma página, en el mismo entorno y desde el mismo equipo.
- `comparar` termina con código 1 si hay menos espacios o menos llenos, si el CLS sube más de 0,01 o pasa de 0,1, o si el LCP empeora más de un 10 % y de 200 ms. Código 2: no se pudo medir o comparar.

## Cuándo pide anuncios

Cargar anuncios de verdad con un programa genera impresiones artificiales, que AdSense prohíbe. Por eso:

- Solo los pide si la página tiene unidades y **todas** llevan `data-adtest="on"`. La web lo pone sola fuera de producción.
- En cualquier otro caso, también en producción, corta esas peticiones. Mide espacios, CLS y LCP, y los llenos salen como «no medidos».
- Nunca hace clic, tampoco en el mensaje de cookies: en España, Google puede dejar espacios sin llenar por falta de consentimiento. Compara los llenos entre sí, no con el total.
- Corta siempre las peticiones de Google Analytics para no sumar visitas.

No hay opción para saltárselo.

## Pruebas

```bash
python -m unittest discover tools/publicidad
```
