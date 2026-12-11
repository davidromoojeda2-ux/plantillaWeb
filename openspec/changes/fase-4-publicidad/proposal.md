# Proposal

## Why

Fase 4 del plan, sección 7, y problema P13. El contenedor de GTM, el editor de AdSense y `ads.txt` están escritos en el código: cambiar un identificador, poner una unidad de anuncio o apagar la publicidad exige un despliegue. Los huecos de anuncio de la fase 6 reservan espacio, pero no tienen unidades reales, así que el sitio depende solo de los anuncios automáticos.

## What Changes

- **Pantalla `/admin/publicidad`**, solo para administradores: AdSense, unidades de anuncio, GTM y GA4, regiones con consentimiento previo, verificaciones, líneas de `ads.txt`, scripts de Google y modo de la CSP. Con vista previa antes de guardar.
- **Unidades de anuncio reales** en portada, listados, cuerpo, lateral y final del artículo, por dispositivo y con el espacio reservado.
- **`ads.txt` generado** desde la configuración; sustituye al archivo estático.
- **Interruptor de emergencia**: apaga toda la publicidad con un botón.
- **Historial**: cada guardado deja una versión que se puede volver a cargar. Quién y cuándo quedan en la auditoría.
- **Scripts adicionales** solo por URL `https` de dominios de Google permitidos, con categoría de consentimiento.
- **Content-Security-Policy con nonce** en el sitio público, con tres modos: desactivada (inicial), solo informe y activa.
- **Sin cambios al desplegar**: los valores iniciales son los de hoy, así que el `<head>` y `ads.txt` salen idénticos.
- **HTML público**: la portada del artículo deja de usar `onerror` en línea, que la CSP bloquearía. Lo hace `article.js`.

## Capabilities

### New Capabilities

- `advertising-settings`: configuración de publicidad y etiquetas, unidades de anuncio, `ads.txt`, scripts permitidos y CSP.

### Modified Capabilities

## Impact

- Colección nueva `ad_settings` con índice único por número. Sin migración: sin documentos se usan los valores de hoy.
- Permiso nuevo `AdvertisingManage`, solo del rol Administrador.
- Desaparecen `wwwroot/ads.txt` y los identificadores de las vistas.
- Guía `docs/operacion/publicidad.md`.
