# ADR-014 El consentimiento de cookies lo pide solo el mensaje RGPD de Google

| Estado | Propuesta |
|---|---|
| Fecha | 2026-12-14 |
| Referencias | Cambio `consentimiento-solo-google`; [ADR-007](ADR-007-gestor-publicidad-allowlist-csp.md); `docs/operacion/publicidad.md` |

## Contexto
En el EEE, el Reino Unido y Suiza el sitio mostraba dos avisos: el propio, para las preferencias de interfaz y
la analítica, y el mensaje RGPD certificado de Google (AdSense → Privacidad y mensajes), para la publicidad.
La persona responsable pide el 14/12/2026 dejar uno solo, el de Google, y conservar el propio comentado.

El mensaje de Google puede decidir también la analítica si en AdSense se activa el modo de consentimiento
para publicidad y para analítica, que viene apagado. Solo se muestra donde se aplica el RGPD, y llega con
`adsbygoogle.js`.

## Opciones
| Opción | A favor | En contra | Costo / riesgo |
|---|---|---|---|
| Solo el mensaje de Google, con analítica permitida fuera de Europa | Un aviso; Google certificado por IAB TCF; sin código propio que mantener | Depende de la configuración de AdSense; sin publicidad no hay mensaje | Bajo, si se configura antes de desplegar |
| Solo el mensaje de Google, con analítica denegada en todas partes | Lo más prudente | Analytics solo recibe datos sin cookies de todo el tráfico de fuera de Europa | Bajo, pero se pierde medición |
| Mantener los dos avisos | Ya funciona | Dos avisos en Europa: peor experiencia y más rechazos | Ninguno técnico |

## Decisión
Solo el mensaje de Google. En las regiones con consentimiento previo todo está denegado por defecto y lo
actualiza el mensaje. Fuera de ellas se permiten la publicidad y la analítica. Los scripts de analítica del
admin se cargan como GTM y dependen de Consent Mode. «Configurar cookies» reabre el mensaje de Google y solo se
muestra donde se aplica el RGPD. El aviso propio queda comentado, con su prueba sobre una copia de la portada.

## Consecuencias
- Antes de desplegar hay que publicar el mensaje europeo en AdSense y activar el modo de consentimiento para
  publicidad y analítica. Si no, en Europa nadie puede conceder la analítica.
- Con la publicidad apagada no se carga el mensaje de Google: en Europa la analítica queda denegada y
  «Configurar cookies» no sale.
- La política de cookies de producción se cambia en el admin al desplegar.
- Pasa a «Aceptada» cuando el mensaje esté publicado y la persona responsable confirme los textos legales.
- Volver al aviso propio: quitar los comentarios que remiten a `consentimiento-solo-google`.
