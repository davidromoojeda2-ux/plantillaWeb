# Publicidad y scripts

Se gestionan en `/admin/publicidad`, solo con el rol Administrador. Los cambios se ven al guardar, sin desplegar.
Mientras nadie guarde nada, el sitio usa los valores que antes estaban en el código.

## Apagar la publicidad

El botón **Apagar la publicidad** quita de todo el sitio AdSense, las unidades y los scripts de publicidad. Siguen
`ads.txt` y la analítica. El mensaje de consentimiento de Google llega con AdSense, así que también deja de salir (ver
[Consentimiento de cookies](#consentimiento-de-cookies)). Guardar el formulario o cargar una versión antigua no la
vuelve a encender.

Los anuncios automáticos se encienden en la cuenta de AdSense. Si los usas, deja marcado «Cargar AdSense en todas las
páginas».

## Añadir una unidad

1. Créala en AdSense. Para el cuerpo, el final y el bloque «Anuncio», con el formato «In-article»; para el resto, «Display».
2. Copia su `data-ad-slot` en **Número de unidad** y elige ubicación y dispositivos.
3. Pulsa **Revisar cambios** y después **Guardar y publicar**.

| Ubicación | Espacio reservado |
|---|---|
| Portada y listados (tras la sexta tarjeta) | 300 × 250 en móvil y tableta, 970 × 90 en escritorio |
| Cuerpo y final del artículo, y bloque «Anuncio» | Ancho del texto, 250 de alto como mínimo |
| Lateral del artículo | 300 × 600 |
| Calculadora solar, bajo el método | Como la portada |

- «Tras el párrafo» vacío coloca la unidad ante la sección más cercana a la mitad. Si el artículo no llega a ese
  párrafo, o acaba en él, la unidad no sale.
- **Bloque «Anuncio»**: la unidad sale donde quien edita puso ese bloque, y ese artículo deja de llevar las del cuerpo.
  Se pintan tres como máximo, nunca al principio, al final ni dos seguidos. Sin unidad activa en esa ubicación, el
  bloque no pinta nada y el artículo lleva las del cuerpo, como siempre.
- Una ubicación sin unidad activa no pinta nada: ni caja ni etiqueta «Publicidad».
- Si Google no tiene anuncio, o AdSense no carga (bloqueador, red), el hueco desaparece.
- En desarrollo (`appsettings.Development.json`, `AdSlots:ShowReserved`) las ubicaciones vacías muestran una caja
  «Hueco reservado» para ver dónde caerá cada anuncio. En producción ese ajuste no existe y vale `false`.
- Fuera de producción los anuncios se piden en modo de prueba y no cuentan como impresiones.

## Scripts de Google

Solo por dirección `https` y de los dominios de la pantalla; no se admite código. Los de publicidad esperan al mensaje de
Google. Los de analítica se cargan directamente, como GTM, y sus cookies dependen de Consent Mode. «Siempre» es para lo
técnicamente necesario. Para añadir un dominio hay que cambiar `AdvertisingConfig.ScriptHosts` (ADR-007).

## Consentimiento de cookies

Solo lo pide el mensaje RGPD de Google (ADR-014). El aviso propio del sitio está comentado: cambio de OpenSpec
`consentimiento-solo-google`.

- **En el EEE, el Reino Unido, Suiza y las regiones añadidas aquí**, la publicidad y la analítica están denegadas hasta
  que el visitante acepta en el mensaje de Google.
- **Fuera de esas regiones** están permitidas por defecto y no sale ningún aviso.
- **«Configurar cookies»**, en el pie y en la política de cookies, vuelve a abrir el mensaje de Google. Solo se ve donde
  se aplica el RGPD.

En AdSense hay que tener:

1. **Privacidad y mensajes → Normativa europea**: un mensaje publicado para unautonomo.com.
2. **Privacidad y mensajes → Ajustes**: el modo de consentimiento activado para publicidad y, dentro, la casilla de
   analítica. Sin ella, en Europa nadie puede aceptar la analítica.

Con la publicidad apagada no se carga AdSense ni, con él, el mensaje de Google: en Europa la analítica queda denegada y
«Configurar cookies» no sale.

## Recuperar una versión

En **Versiones guardadas** se conservan las 50 últimas, con quién, cuándo y qué cambió. **Cargar esta versión** la pone
en el formulario; falta revisarla y guardarla.

## Activar la política de seguridad (CSP)

Empieza desactivada. Solo permite los scripts que pone el sitio y los que estos cargan; no se aplica al panel. Las demás
cabeceras, y la protección contra marcos de otros sitios, van siempre: ver [Cabeceras de seguridad](cabeceras-seguridad.md).

1. Guarda **Solo informe** y déjalo unos días.
2. Abre la portada y un artículo con la consola del navegador (F12) y acepta las cookies. Busca avisos de
   «Content Security Policy».
3. Si sale alguno, el aviso dice qué script es. Lo más probable es una etiqueta de HTML personalizado de GTM: cámbiala
   por una plantilla de etiqueta o quítala.
4. Sin avisos, guarda **Activa**. Si algo falla, vuelve a **Solo informe**: se aplica al momento.

## Comparar los anuncios antes y después de un cambio de diseño

Mide la página antes del cambio, vuelve a medirla después y compara. Desde la raíz, con Python 3.12 y Playwright:

```bash
python tools/publicidad/prueba_anuncios.py medir https://<entorno-de-pruebas>/articulos/<slug> --salida antes.json
python tools/publicidad/prueba_anuncios.py medir https://<entorno-de-pruebas>/articulos/<slug> --salida despues.json
python tools/publicidad/prueba_anuncios.py comparar antes.json despues.json
```

Avisa si hay menos espacios o menos llenos, si la página se mueve más (CLS) o si el contenido principal tarda más (LCP).
Nunca hace clic. Solo pide anuncios si todas las unidades llevan `data-adtest="on"`, lo normal fuera de producción; en
producción corta esas peticiones y mide lo demás. Detalle en `tools/publicidad/README.md`.

## Si algo no cuadra

- **`ads.txt` o las páginas con valores antiguos tras un fallo de MongoDB**: el sitio usa la última configuración leída
  y reintenta cada 5 segundos. Si el proceso arrancó sin base de datos, usa los valores iniciales.
- **Otro proceso web** ve un cambio en 30 segundos como mucho.
- Cada guardado, encendido y apagado queda en `/admin/auditoria`.
