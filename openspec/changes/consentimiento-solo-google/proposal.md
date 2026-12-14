# Proposal

## Why

El sitio público muestra dos avisos de consentimiento en Europa. El aviso propio («Tu privacidad, bajo
control», `_CookieConsent` + `site-preferences.js`) gestiona las preferencias de interfaz y la analítica. El
mensaje RGPD certificado de Google (AdSense → Privacidad y mensajes) gestiona la publicidad. La persona pide
el 14/12/2026 desactivar el aviso propio, comentándolo para poder recuperarlo, y dejar solo el de Google.

El mensaje de Google puede decidir también la analítica (`analytics_storage`) si se activa en AdSense
«modo de consentimiento» para publicidad y para analítica, que viene apagado. Solo se muestra en el EEE,
Reino Unido y Suiza.

## What Changes

- **El aviso propio se comenta, no se borra**: el parcial `_CookieConsent`, `site-preferences.js` y su hoja de
  estilos dejan de cargarse. Los archivos se quedan en el repositorio y su prueba sigue pasando sobre una copia
  de la portada con el aviso.
- **Consent Mode**:
  - En el EEE, Reino Unido y Suiza todo sigue denegado por defecto y lo actualiza solo el mensaje de Google.
  - Fuera de esas regiones, `analytics_storage` pasa a `granted` por defecto, igual que la publicidad.
  - Deja de leerse la elección guardada por el aviso propio (`unautonomo_cookie_consent_v1`).
- **Scripts de analítica del admin**: se cargan directamente, como GTM y GA4, y sus cookies dependen de
  Consent Mode. Antes esperaban al aviso propio, que ya no existe.
- **«Configurar cookies»** (pie, política de cookies y aviso de publicidad): reabre el mensaje de Google con
  `googlefc.showRevocationMessage()`. Sale oculto y solo aparece cuando Google informa de que el RGPD se
  aplica a quien visita. Lo gestiona un script nuevo, `Scripts/consentimiento/main.ts`.
- **Política de cookies de la semilla**: describe el mensaje de Google como único aviso. La página de
  producción vive en MongoDB y se cambia en el admin al desplegar.

Fuera de alcance: los mensajes de Google para estados de EE. UU., cargar el mensaje de Google con la
publicidad apagada y borrar el código comentado.

## Capabilities

### New Capabilities

- `public-consent`: consentimiento de cookies del sitio público delegado en el mensaje RGPD de Google.

### Modified Capabilities

- Ninguna especificación vigente. Cambia lo que `fase-4-publicidad` (requisito «Scripts y consentimiento»)
  decía de los scripts de analítica: ya no esperan a un aviso propio.

## Impact

- **HTML público:** cambia en todas las páginas. Desaparecen el aviso y el panel de preferencias, cambia el
  segundo `consent default`, desaparece la lectura de `localStorage` y cambian los enlaces «Configurar
  cookies». Las instantáneas se aceptan y se explican en el PR.
- **Scripts:** `site-preferences.js` deja de cargarse. Se añade `js/dist/consentimiento/main.js`.
- **Estilos:** `site-preferences.css` sale de `tailwind.css`. La hoja compilada se regenera.
- **Analítica:** en Europa depende de que el mensaje de Google esté publicado y con la analítica activada.
  Hasta entonces, Analytics solo recibe datos sin cookies de quien visita desde allí. **No se despliega hasta
  que el mensaje esté configurado.**
- **Publicidad:** sin cambios. El mensaje de Google ya la gestionaba.
- **Contenido:** la página «Política de cookies» de producción se actualiza en el admin tras desplegar.
