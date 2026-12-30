# Worker de trabajos en segundo plano

La automatización con IA y la publicación de artículos programados se ejecutan con Hangfire sobre el mismo
MongoDB que la web (ADR-004). El interruptor `Worker:Mode` decide dónde:

| `Worker:Mode` (en la web) | Quién ejecuta los trabajos | Cuándo usarlo |
|---|---|---|
| `InProcess` (defecto) | La propia web | Hasta tener el worker desplegado, y como vuelta atrás |
| `External` | El contenedor `worker` | Producción con el worker en marcha: un despliegue de la web ya no corta las corridas |

Trabajos:

- `publicar-programados` (cada minuto, cola `publishing`): publica los artículos programados vencidos, esté o no habilitada la automatización.
- `comprobar-automatizacion` (cada minuto, cola `publishing`): si toca una corrida programada, la encola en `automation`.
- Corrida de automatización (cola `automation`, de una en una, sin reintentos automáticos). «Ejecutar ahora» la encola desde el admin.

El panel de Hangfire está en `/admin/trabajos` (solo con la sesión del admin).

## Qué se comprueba en cada artículo generado

Antes de dejarlo «En revisión», en este orden:

1. **Enlaces internos.** Se quitan los que no llevan a ningún artículo y los que incumplen el reparto (`panel-seo.md`).
2. **Validación.** Longitud, secciones, restos del asistente («espero que te sirva», «como modelo de lenguaje»,
   «[nombre de la empresa]», en `AiResidueDetector.cs`) y las normas de redacción de la tabla de abajo. Si falla, la IA lo
   reintenta con la corrección; si sigue mal, queda como decisión pendiente.
3. **Revisión de datos.** Otra llamada a la IA que solo ve el texto terminado y el país, no el tema ni cómo se redactó.
   Señala lugares, organismos y normas de otro país y cifras que se contradicen. Usa el mismo proveedor y modelo que la
   redacción y sus tokens se suman a los de la corrida: es **una llamada más por artículo**.

Lo que se quitó y lo que señaló el revisor sale en el detalle de la corrida, en `/admin/automatizacion`. El revisor
solo da pistas: no cambia el texto, no consulta fuentes y puede equivocarse. Si la llamada falla, el artículo se guarda igual
y el detalle dice que los datos están sin revisar.

### Normas de redacción

| Se rechaza | Regla (en `Application/Services`) |
|---|---|
| Un título de menos de 20 o más de 65 caracteres, o que no cabe en Google con « - unautonomo» | `GeneratedTextRules`, con los límites de `SeoRules` |
| Un resumen de menos de 70 o más de 160 caracteres, o que empieza por «Descubre», «Analizamos», «Aprende» o «Te explicamos» | `GeneratedTextRules` y `ToneLeakDetector` |
| Un texto que anuncia su tono («con un tono cercano») | `ToneLeakDetector` |
| La frase exacta del tema repetida más de 4 veces, o de una cada 300 palabras en textos largos. Un tema de una o dos palabras («placas solares») no se cuenta | `GeneratedTextRules` |
| Experiencia contada como real sin nadie detrás («instalamos», «según datos de la instalación») | `FabricatedExperienceDetector` |
| Que falte la marca de experiencia, o que sobre | `GeneratedTextRules` |

«Reescribir con IA» y «Corregir con IA» siguen las mismas normas. Allí nada se bloquea: lo que la IA no consigue cumplir se
dice al terminar. Las cifras sin un enlace a su fuente son solo un aviso, en las decisiones pendientes y al validar en el editor.

## Ajustes de redacción

En `/admin/automatizacion`, dentro de «Generación avanzada»:

- **Exigir experiencia propia** (activado): cada artículo llega «En revisión» con una sección `[EXPERIENCIA PENDIENTE: …]` que
  dice qué caso real haría falta. No se puede aprobar hasta sustituirla; cómo hacerlo está en `editor-de-bloques.md`. Desactivado,
  el artículo no lleva la marca, pero sigue sin poder inventarse experiencia.
- **Plantilla «Caso práctico»**: respuesta corta, situación, problema, diagnóstico, solución, resultado, lección y para quién
  sirve. Lleva la marca aunque «Exigir experiencia propia» esté desactivado.
- **Tono «Amigable»**: tuteo, frases cortas y la respuesta primero.

Una configuración nueva sale con el tono «Amigable» y el país España. La que ya estaba guardada **conserva los suyos**: tras
desplegar este cambio, elige «Amigable» en «Tono» y comprueba que «Exigir experiencia propia» está activado antes de volver a
encender la automatización.

## Desarrollo local

1. MongoDB de desarrollo en marcha (`docs/operacion/base-de-datos-desarrollo.md`).
2. Con el modo por defecto no hace falta nada más: `dotnet run --project paginaWeb`.
3. Para probar el worker externo, en dos terminales:

```powershell
$env:Worker__Mode = "External"; dotnet run --project paginaWeb
```

```powershell
dotnet run --project Worker
```

El worker comparte los secretos de usuario y el `appsettings.json` de la web, así que usa la misma base de
desarrollo. Pasa el guardián de entorno antes de arrancar: nunca se conecta a la base de producción fuera
de producción.

## Producción en Dokploy

La CI publica dos imágenes en GHCR en cada push a `main`: `ghcr.io/<repo>:latest` (web) y
`ghcr.io/<repo>-worker:latest` (worker).

Para pasar al worker externo:

1. En Dokploy, crea una aplicación nueva de tipo *Docker image* con `ghcr.io/<repo>-worker:latest`, en la
   misma red que la web, sin dominio ni puertos.
2. Dale las mismas variables que a la web para MongoDB y almacenamiento (`MongoDB__ConnectionString`,
   `MongoDB__DatabaseName`, `Storage__Provider`, `CloudflareR2__*`) y `DOTNET_ENVIRONMENT=Production`.
   No necesita `Site__*` ni puertos.
3. Despliégala y comprueba en `/admin/trabajos` → *Servidores* que aparecen los servidores
   `…-automation` y `…-publishing` del worker.
4. En la web, añade `Worker__Mode=External` y vuelve a desplegarla. En *Servidores* deben quedar solo los
   del worker.
5. Copia el webhook de despliegue de la aplicación worker en Dokploy al secreto de GitHub
   `DOKPLOY_WORKER_WEBHOOK_URL`. Con él, la CI despliega el worker después de la web en cada push a `main`;
   sin él, el paso se omite.

El contenedor del worker tiene comprobación de salud: un archivo `/tmp/worker-alive` que se renueva cada
30 s. Si deja de renovarse durante 2 minutos, el orquestador lo reinicia.

### Volver atrás

Quita `Worker__Mode` de la web (o ponlo a `InProcess`), vuelve a desplegarla y para el worker. No hay
datos que migrar: las colas, el bloqueo y el historial están en MongoDB y los usan los dos procesos.

### Qué ocurre durante un despliegue

- **Web** con `External`: la corrida sigue en el worker; el admin recupera el progreso al volver.
- **Worker**: la corrida en curso se corta (queda `Fallido` con el motivo «cierre de la aplicación») y el
  bloqueo caduca en menos de un minuto. La siguiente comprobación vuelve a programar según la frecuencia.

## Colecciones en MongoDB

- `hangfire.*`: trabajos, colas, recurrentes y servidores de Hangfire. Se crean y migran solas.
- `locks`: bloqueo de la corrida de automatización (`_id: "automation"`).
- `outbox`: eventos de dominio; el worker los escribe y la web los despacha.
