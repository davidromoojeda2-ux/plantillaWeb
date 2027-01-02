# Cabeceras de seguridad

Las pone la aplicación (`paginaWeb/Security/SecurityHeaders.cs`), no Traefik: viajan con la imagen y se prueban en
local. Van en todas las respuestas, también en archivos, errores y redirecciones.

| Cabecera | Valor | Para qué |
|---|---|---|
| `X-Content-Type-Options` | `nosniff` | El navegador no ejecuta como script un archivo que no lo es |
| `Referrer-Policy` | `strict-origin-when-cross-origin` | Otros sitios reciben el dominio de origen, no la dirección completa |
| `Content-Security-Policy` | `frame-ancestors 'self'` | Otros sitios no pueden incrustar las páginas |
| `X-Frame-Options` | `SAMEORIGIN` | Lo mismo, para navegadores antiguos |
| `Permissions-Policy` | Ubicación solo para el sitio; cámara, micrófono, pantalla, pagos, USB, serie, HID y MIDI, cerrados | Ni el sitio ni los anuncios pueden pedirlos |
| `Strict-Transport-Security` | `max-age=300` | Solo en producción: el navegador entra siempre por HTTPS |

Si una función nueva necesita la cámara u otro permiso cerrado, hay que abrirlo en `SecurityHeaders.Permissions`.

## Subir HSTS por fases

Mientras dura el plazo, quien ya entró no puede volver a usar HTTP, aunque se quite la cabecera. Por eso empieza en cinco
minutos. Se cambia con la variable `HSTS_MAX_AGE_SECONDS` (`Hsts__MaxAgeSeconds` en el contenedor) y un reinicio:

1. `300` (cinco minutos): valor inicial.
2. `604800` (una semana), si todo va bien unos días.
3. `31536000` (un año), tras otra semana sin problemas con el certificado.

Para retirarla, pon `0`: cada navegador la olvida en su siguiente visita. No lleva `includeSubDomains` ni `preload`,
que afectarían a otros servicios del dominio. Las redirecciones de `http://` y `www` las da Traefik y no llevan estas
cabeceras.

## Políticas de contenido (CSP)

| Dónde | Estado | Cómo se aplica |
|---|---|---|
| Sitio público | La de scripts, con nonce, depende de `/admin/publicidad` | [Publicidad y scripts](publicidad.md#activar-la-política-de-seguridad-csp) |
| Panel (`/admin`) | Solo informe | Cambio de código |

Ninguna envía informes al servidor: los avisos salen en la consola del navegador (F12).

### Qué carga cada parte

| Recurso | Sitio público | Panel |
|---|---|---|
| Scripts propios | `/js`, `/js/dist` | `/js`, `/js/dist`, `/lib`, Blazor y Hangfire |
| Scripts en línea | Consent Mode, GTM y GA4, con nonce | Varios en el marco del panel y en el acceso, sin nonce |
| Scripts de terceros | Google: AdSense, GTM, GA4 y lo que estos carguen | Ninguno |
| Estilos y fuentes | Propios, en línea y Google Fonts | Igual |
| Imágenes | Propias, `/uploads`, R2 y las de Google | Propias, `/uploads`, R2, `data:` y `blob:` (vista previa al subir) |
| Marcos | Anuncios de Google y YouTube (`youtube-nocookie.com`) al pulsar el vídeo | Ninguno |
| Conexiones | Propias y las de Google | Propias, con WebSocket de Blazor |

### Qué falta para aplicar la del panel

1. Usar el panel en producción unos días y mirar la consola, sobre todo con imágenes de R2, que en local no se probaron.
2. Sin avisos, cambiar en `SecurityHeaders` la cabecera de solo informe por la aplicada, junto a `frame-ancestors`.
3. Después, poner nonce a los scripts en línea y quitar `'unsafe-inline'` de `script-src`: mientras siga, la política
   no frena un script inyectado en la página, solo los de otros dominios.

## Comprobar

```bash
curl -s -o /dev/null -D - https://unautonomo.com/
curl -s -o /dev/null -D - https://unautonomo.com/favicon.ico
curl -s -o /dev/null -D - https://unautonomo.com/no-existe
```

Las pruebas están en `tests/Web.IntegrationTests/CabecerasDeSeguridadTests.cs`.
