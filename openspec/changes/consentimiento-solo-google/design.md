# Design

## Context

Ver `proposal.md` (Why).

Estado actual que condiciona el diseño:

- `_Layout.cshtml` pinta `_CookieConsent` (aviso y panel de preferencias) y carga `site-preferences.js`, que
  guarda la elección en `localStorage` (`unautonomo_cookie_consent_v1`), actualiza `analytics_storage`,
  activa los scripts de analítica en `text/plain` y reabre el mensaje de Google con el botón «Publicidad de
  Google».
- `_ConsentTags.cshtml` fija Consent Mode: todo denegado en las regiones con consentimiento previo y, fuera,
  publicidad permitida y analítica denegada. Lee la elección del aviso propio para conceder la analítica.
- GTM y el GA4 sin GTM se cargan siempre; sus cookies dependen de Consent Mode.
- `ad-slots.js` ya espera al mensaje de Google (`__tcfapi`) para cargar los scripts de publicidad.
- `site.js` guarda la preferencia del botón de WhatsApp si `UnacConsent` no existe o lo permite.
- El mensaje de Google llega con `adsbygoogle.js`: con la publicidad apagada no hay mensaje.
- En producción aún no hay mensaje de Google publicado (14/12/2026).

## Goals / Non-Goals

**Goals:**
- Un solo aviso de consentimiento, el de Google.
- Poder recuperar el aviso propio quitando comentarios.
- Que retirar el consentimiento siga a un clic desde el pie.

**Non-Goals:**
- Mensajes de Google para EE. UU. u otras regiones.
- Mostrar el mensaje de Google con la publicidad apagada.
- Borrar el código del aviso propio.

## Decisions

### D1. Comentar con comentarios que no salen en el HTML

En Razor se usa `@* … *@` y en CSS `/* … */`, con una línea que remite a este cambio. Así el HTML público no
lleva restos y basta con quitar los comentarios para volver. `site-preferences.js` y
`site-preferences.css` no se tocan.

### D2. Analítica permitida por defecto fuera de las regiones con consentimiento previo

El segundo `gtag('consent', 'default', …)` pasa a `analytics_storage: 'granted'`. Sin aviso propio, fuera de
Europa nadie podría conceder la analítica, porque el mensaje de Google no sale ahí. La publicidad ya estaba
permitida fuera de esas regiones. Dentro de ellas no cambia nada: todo denegado hasta que el mensaje de Google
lo actualice, para lo que hay que activar en AdSense el modo de consentimiento para publicidad y analítica.

Alternativa descartada: dejarla denegada. Analytics solo recibiría datos sin cookies de todo el tráfico
latinoamericano.

### D3. Los scripts de analítica del admin se cargan directamente

Los dominios admitidos son todos de Google y respetan Consent Mode, igual que GTM y el GA4 sin GTM, que ya se
cargan siempre. La categoría «Analítica» se pinta como «Necesaria». La de «Publicidad» no cambia: sigue
esperando al mensaje de Google en `ad-slots.js`.

Alternativa descartada: que esperen a `__tcfapi`. Fuera de Europa, si no hay mensaje publicado, Google no
carga y no habría ninguna señal: los scripts no se cargarían nunca.

### D4. «Configurar cookies» abre el mensaje de Google y sale oculto hasta que aplica

Los tres enlaces llevan `hidden` y `data-google-consent`. El script `Scripts/consentimiento/main.ts`:
- encola `CONSENT_DATA_READY` en `googlefc.callbackQueue` y, con `__tcfapi('addEventListener', 2, …)`,
  muestra los enlaces si `gdprApplies` es `true`;
- al pulsar `[data-google-consent-open]`, encola `CONSENT_API_READY` y llama a
  `googlefc.showRevocationMessage()`. Si Google no ha cargado, deja que el enlace lleve a la política.

El bloque «Gestionar tus preferencias» de la política de cookies se queda siempre visible con un texto que
vale dentro y fuera de Europa. Solo su botón depende de Google.

### D5. La prueba del aviso propio usa una copia congelada de la portada

`site-preferences.test.ts` leía la instantánea de la portada, que ya no lleva el aviso. Pasa a leer
`Scripts/sitio/fixtures/portada-con-aviso-cookies.html`, la instantánea anterior a este cambio. El código
comentado sigue probado y se puede recuperar sin sorpresas.

### D6. La preferencia del botón de WhatsApp no pide consentimiento

Es una personalización de la interfaz que elige quien visita al cerrar el botón, exenta según la guía de
cookies de la AEPD. `site.js` no cambia: sin `UnacConsent`, la guarda.

## Risks / Trade-offs

- **Hasta que el mensaje de Google esté publicado y con la analítica activada**, en Europa no hay forma de
  conceder la analítica. → No se despliega antes. La guía de operación lo dice.
- **Con la publicidad apagada** desde el admin, no se carga `adsbygoogle.js` ni el mensaje de Google: en
  Europa la analítica queda denegada y «Configurar cookies» no sale. → Aceptado; queda documentado.
- **Quien ya eligió en el aviso propio** conserva la clave `unautonomo_cookie_consent_v1` en su navegador. Ya
  no se lee. → Sin efecto; no se borra para poder volver atrás.
- **Las instantáneas HTML cambian** en todas las páginas públicas. → Se aceptan y se explican en el PR.
