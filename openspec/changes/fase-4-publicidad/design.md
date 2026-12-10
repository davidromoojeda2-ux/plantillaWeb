# Design

## Context

Todas las páginas públicas usan `_Layout`. La portada, los listados y las páginas fijas salen de la caché de salida (60 s); el artículo, no. El cuerpo de la vista se ejecuta antes que el marco, así que el marco sabe si la página lleva anuncios.

## Goals / Non-Goals

**Goals:** cambiar la publicidad sin desplegar, sin abrir la puerta a scripts arbitrarios y sin que cambie nada al desplegar esta versión.

**Non-Goals:**
- Bloque «Anuncio» del editor: va con los bloques nuevos de la fase 7, porque el editor se está pasando a TypeScript.
- Código en línea: ver D3.
- Recoger los informes de la CSP en el servidor.
- Herramienta MCP `ads_settings_get`.

## Decisions

### D1. Documento por versión
Cada guardado añade un documento a `ad_settings` con el número siguiente; la configuración vigente es la de número más alto. El historial sale gratis y el índice único detecta dos guardados a la vez: el segundo recibe un conflicto en lugar de pisar al primero. Se conservan 50.

Para recuperar una versión se carga en el formulario, se revisa y se guarda. No hace falta un comando de restauración y la vista previa es la misma.

### D2. El interruptor va aparte del formulario
Encender y apagar es su propio comando. Guardar el formulario nunca cambia el interruptor, así que cargar una versión antigua no vuelve a encender la publicidad por accidente. Apagado, no salen el script de AdSense, las unidades ni los scripts de publicidad. Siguen GTM, la analítica, el consentimiento y `ads.txt`, que no muestran anuncios por sí solos.

### D3. Más estricto que el plan en dos puntos
- **Dominios**: la lista es fija en el dominio, con los siete del plan. `CLAUDE.md` solo admite dominios de Google; una lista editable permitiría saltarse la regla con una sesión robada. Ampliarla es un cambio de código revisado.
- **Código en línea**: no se admite. Nada de lo que se usa hoy lo necesita (GTM cubre ese caso) y sería la vía directa para inyectar código.

### D4. Regiones con consentimiento previo
EEE, Reino Unido y Suiza van siempre; desde el panel solo se añaden más. Quitar una incumpliría la normativa y la política de Google.

### D5. Lectura
`IAdvertisingReader` es único por proceso y guarda la configuración 30 s. Al guardar se aplica al momento en ese proceso. La caché de salida varía por número de versión: no hay que vaciarla, y una página nunca mezcla dos configuraciones. Si MongoDB falla usa el último valor leído o, si no hay, el inicial: `ads.txt` debe responder siempre.

### D6. Unidades
- Cada unidad tiene ubicación, dispositivos y, en el artículo, el párrafo tras el que va. Sin párrafo se usa la posición de la fase 6 (la sección más cercana a la mitad).
- No pueden coincidir dos unidades activas en el mismo sitio y dispositivo.
- Portada y listados usan 300 × 250 en móvil y 970 × 90 en escritorio; el lateral, 300 × 600. El alto se reserva en el CSS.
- `ad-slots.js` pide cada anuncio solo si el hueco es visible: pedirlo oculto da error. AdSense atiende cada petición con el primer `.adsbygoogle` libre de la página, así que la clase la pone el script en las unidades visibles y no el HTML. Si Google no tiene anuncio, el hueco se pliega.
- Sin ubicación de cabecera ni en páginas legales: un anuncio sobre el contenido empeora el LCP, y AdSense no admite anuncios en páginas sin contenido propio.

### D7. Consentimiento de los scripts adicionales
- **Necesaria**: se carga siempre.
- **Analítica**: con el mecanismo que ya existe (`type="text/plain"` hasta que se acepta).
- **Publicidad**: `ad-slots.js` la carga cuando el mensaje de Google informa de que el RGPD no aplica o hay permiso para guardar datos. Si el mensaje no aparece, no se carga.

### D8. CSP con nonce y caché de salida
AdSense y GTM cambian de dominios, y Google solo da soporte a la CSP estricta: `script-src` con nonce y `strict-dynamic`, `object-src 'none'` y `base-uri 'none'`.

Una página en caché repetiría su nonce. Por eso las vistas escriben una marca aleatoria por proceso y un middleware, por fuera de la caché, la cambia por un nonce nuevo en cada respuesta. La marca no es predecible, así que no se puede colar en un comentario.

Las vistas ponen el nonce solo donde se pide (`nonce="…"`, que Razor omite si la CSP está desactivada). Añadirlo a todo `<script` del HTML daría permiso también a uno inyectado.

Empieza desactivada: activa podría romper una etiqueta que GTM cargue y que no está en el repositorio. El orden es solo informe, revisar la consola, y activar. El panel queda fuera: usa manejadores en línea.

## Risks / Trade-offs

- **Un identificador mal escrito deja el sitio sin anuncios** → formato validado, vista previa e historial.
- **GA4 directo y GTM a la vez pueden contar doble** → la pantalla lo avisa.
- **Otro proceso web tarda hasta 30 s en ver un cambio** → aceptable; hoy hay uno.
- **Los anuncios automáticos no se apagan por sitio desde aquí** → se configuran en AdSense. Aquí se decide si el script va en todas las páginas o solo en las que llevan unidades, y el interruptor lo quita del todo.
