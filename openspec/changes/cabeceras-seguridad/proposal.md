# Proposal

## Why

Las respuestas del sitio publicado no llevaban cabeceras de seguridad (comprobado el 02/01/2027 en una página, un
archivo, un 404 y una redirección). Solo las descargas de documentos enviaban `nosniff`, y las páginas con formulario,
`X-Frame-Options`. La CSP con nonce de `fase-4-publicidad` existe, pero en producción está desactivada.

## What Changes

- **Todas las respuestas** (páginas, archivos, errores y redirecciones): `X-Content-Type-Options`, `Referrer-Policy`,
  `Permissions-Policy`, `X-Frame-Options` y `Content-Security-Policy: frame-ancestors 'self'`.
- **HSTS solo en producción y por HTTPS**, sin `includeSubDomains` ni `preload`. Empieza en 300 segundos y se sube con
  `Hsts:MaxAgeSeconds`.
- **Panel**: CSP completa en modo solo informe.
- **CSP del sitio público**: sin cambios. Se sigue activando en `/admin/publicidad`; `frame-ancestors` se le añade.

Fuera de alcance: activar la CSP pública en producción, recoger informes de la CSP en el servidor y las respuestas que
da Traefik sin llegar a la aplicación (`http://` y `www`).

## Capabilities

### New Capabilities

- `security-headers`: cabeceras de seguridad de las respuestas HTTP.

### Modified Capabilities

- `advertising-settings` (de `fase-4-publicidad`, sin archivar): con la CSP desactivada queda `frame-ancestors`.

## Impact

- **HTML público:** sin cambios.
- **Otros sitios** dejan de poder incrustar páginas de unautonomo.com.
- **Configuración:** `Hsts:MaxAgeSeconds`, opcional (`HSTS_MAX_AGE_SECONDS` en `docker-compose.yml`).
- **Datos:** ninguna migración.
