# Design

## Context

- `ArticleAutomationService.GenerateWithValidationAsync` genera, filtra secciones, quita enlaces inventados y
  valida. Si hay errores, reintenta con `ToCorrectionHint()`. Al agotar los intentos, crea una decisión
  pendiente. Todo artículo guardado queda «En revisión».
- `ITopicCountryValidator` comprueba el país del **tema** antes de redactar. Nada revisa el texto final.
- `SeoRules.Check` es puro y mira un `SeoContent`. Lo usan el panel, el formulario y `content_health`, a través
  de `SeoAnalysis`, que carga una vez todos los publicados.
- La posición de los anuncios del cuerpo la calculaba `ContentBlockViewHelpers`, en la web. `IAdvertisingReader`
  da la configuración vigente en la capa de aplicación.
- `docs/plan-flujo-editorial-ia.md` sigue pendiente de validación. Este cambio adelanta una versión mínima de
  la etapa 5 y de parte de E5, sin el expediente.

## Goals / Non-Goals

**Goals:** que quien revisa reciba un texto sin restos de la IA y con los datos dudosos señalados; que los
avisos salgan donde ya se miran; que un cambio de diseño se pueda medir sin riesgo para la cuenta de AdSense.

**Non-Goals:** verificar datos contra fuentes externas, publicar o corregir solo, y crear pantallas nuevas.

## Decisions

### D1. Restos de la IA: lista cerrada, como error

`AiResidueDetector` busca una lista cerrada de frases y los marcadores entre corchetes con alguna letra, en el
título, el resumen, la metadescripción y los bloques. No mira los bloques de código. Es un error, no un aviso de
estilo: un resto nunca es aceptable y el reintento lo corrige barato.

Las frases son más estrictas que las de la skill. «Como inteligencia artificial», «aquí tienes la» y «no tengo
acceso a» aparecen en frases normales («si no tengo acceso a la cubierta»), así que se exige el resto de la
fórmula. No cuentan como marcador las notas (`[1]`), `[sic]`, `[…]` ni las marcas pendientes de
`redaccion-con-experiencia`.

### D2. Resúmenes repetidos: se comparan con todos los publicados

`SummaryIndex` se construye en `SeoAnalysis` con los publicados. Compara palabras sin tildes, mayúsculas ni
signos. Un artículo recibe **un** aviso, el más concreto:

| Motivo | Cuándo |
|---|---|
| Idéntico | Otro publicado tiene el mismo resumen |
| Frase común | Un tramo de 6 palabras está en 5 resúmenes o más |
| Mismo arranque | Las 3 primeras palabras están en más de `max(4, publicados / 25)` resúmenes |

Los recuentos incluyen el propio artículo. Los umbrales son los de la skill: con 70 artículos, cinco arranques
iguales ya avisan.

### D3. Revisor de datos: una llamada nueva, sin contexto de la redacción

`IAiArticleDataReviewer` recibe título, resumen, bloques y país. **No** recibe el tema, el fragmento de Serper,
el prompt ni los intentos: si los viera, repetiría los mismos supuestos. Temperatura 0 y JSON.

- Cada observación tiene tipo (`lugar`, `organismo`, `norma`, `cifra`), cita y motivo. La aplicación descarta las
  que citan algo que no está en el texto, para que el revisor no invente. Máximo 10.
- Solo señala. No reintenta la redacción: sin dossier no hay con qué decidir quién tiene razón.
- Si falla, el artículo se guarda igual y la corrida dice que la revisión no se pudo hacer. Es lo contrario que
  la comprobación del tema, que descarta: aquí ya hay un texto pagado y una persona lo revisa siempre.
- Se ejecuta **antes** de crear el artículo. Vale para las corridas y para «Generar igualmente» y «Guardar».

*Alternativa descartada:* pedir la autorrevisión en la misma llamada. El modelo defiende lo que acaba de
escribir, que es lo que se quiere evitar.

### D4. Qué es un «bloque de enlace»

Un botón (`cta`) hacia un artículo, o un párrafo, un destacado o una lista que son casi solo el enlace: como
mucho 5 palabras fuera de él («Lee también: …»). Un enlace dentro de una frase no interrumpe la lectura, así
que solo se le pide que no repita destino.

Reglas de `InternalLinkPlacement`, en orden: no junto a un anuncio, destino no repetido, tres como máximo, uno
por sección (`h2`) y al menos cuatro bloques de contenido desde el anterior. El destino se resuelve con
`InternalLinkGraph`, así que una dirección antigua con redirección cuenta como la nueva.

- **Automatización:** quita el bloque que incumple y, si se queda sin contenido, también su encabezado. De un
  destino repetido deja el primer enlace y conserva el texto del resto. Lo anota en la corrida. El prompt pide
  de 2 a 3 enlaces, en secciones distintas.
- **Escrito a mano:** solo avisa. `link-blocks` es un aviso y `link-repeated`, información.

### D5. La posición de los anuncios pasa a `Application/Advertising`

`ArticleAdPositions` recoge la lógica que estaba en `ContentBlockViewHelpers`; la vista del artículo la llama. Así, la regla mira los
anuncios que salen de verdad (párrafo fijo, mitad o bloque «Anuncio») y no una copia. Con la publicidad apagada
o sin unidades, no hay nada que evitar.

### D6. Prueba de anuncios: sin clics y sin impresiones falsas

`tools/publicidad/prueba_anuncios.py`, con Playwright. Carga la página en móvil (390 × 844) y escritorio
(1366 × 768), tres veces cada una y una detrás de otra, baja poco a poco y guarda la mediana.

Cargar páginas con un programa genera impresiones artificiales, algo que AdSense prohíbe. Por eso la
herramienta lee antes el HTML: solo deja pasar las peticiones de anuncios si **todas** las unidades llevan
`data-adtest="on"`, lo normal fuera de producción. En cualquier otro caso las corta y mide solo los huecos, el
CLS y la velocidad. No hay opción para saltárselo.

`comparar` falla (código 1) si hay menos espacios o menos llenos, si el CLS sube más de 0,01 o pasa de 0,1, o si
el LCP empeora más de un 10 % y de 200 ms.

Cuando corta los anuncios, contesta a `adsbygoogle.js` con un sustituto local vacío: sin él, `ad-slots.js` quita los
huecos y no habría nada que contar. Si los permite y AdSense no carga, da error en lugar de guardar cero espacios.
Las peticiones de analítica se cortan siempre.

*Alternativa descartada:* meterla en la CI. El relleno depende de Google y haría fallar los despliegues.

## Risks / Trade-offs

- **[Falso positivo de un resto]** → Tras los intentos queda como decisión pendiente y una persona puede guardarlo.
- **[El revisor de datos se equivoca]** → Sus notas se presentan como dudas, con la cita, y no cambian nada.
- **[Las notas están en la corrida y no en el editor]** → Igual que los enlaces quitados hoy. Verlas junto al
  artículo es la fase E3 del plan editorial.
- **[Muchos artículos actuales con aviso de resumen repetido]** → Es real (auditoría §3.10) y no bloquea.
- **[En local Google puede no servir anuncios]** → La comparación de huecos, CLS y velocidad sigue valiendo. Para
  medir el relleno hace falta un dominio aprobado con anuncios en modo de prueba.

## Migration Plan

Sin migración. Vuelta atrás: revertir los commits; los campos nuevos de las corridas se ignoran al leer.

## Open Questions

- Ninguna que bloquee. Al implementar `redaccion-con-experiencia`, su tarea 4.2 (frases que anuncian el tono) se
  suma a este validador y su `PendingMarkers` sustituye al patrón de marcas de `AiResidueDetector`.
