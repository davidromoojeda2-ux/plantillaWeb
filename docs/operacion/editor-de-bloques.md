# Editor de bloques

Es el editor del cuerpo de los artículos y las páginas informativas. Está en `paginaWeb/Scripts/editor`, escrito en TypeScript, y lo monta `BlockEditor.razor`, que usan los formularios de artículo y de página en Blazor. El formulario lee los bloques como JSON al guardar.

## Ponerlo en marcha

El resultado compilado (`wwwroot/js/dist/formulario/main.js`, que arrastra el editor) no va al repositorio. `dotnet build` y `dotnet run` lo generan. Si compilas con `SkipTailwind=true`, genéralo aparte:

```powershell
cd paginaWeb
pnpm install
pnpm run build:js
```

Si al abrir un artículo el cuerpo no aparece, falta ese archivo. El texto guardado no corre peligro: está en la base de datos.

La imagen de Docker lo compila siempre, y la compilación falla si no encuentra ningún script.

## Cómo está repartido

| Archivo | Qué hace |
|---|---|
| `editor.ts` | Bloques, orden y lo que usa el formulario (`toJson`, `markSaved`, `focusBlock`, `markIssues`, `clearIssueMarks`, `replaceBlocks`) |
| `blocks/` | Un módulo por tipo de bloque, con la misma forma (`definition.ts`) |
| `blocks.generated.ts` | Tipos de los bloques, generados desde el servidor. No se edita a mano |
| `toolbar.ts`, `menus.ts`, `popover.ts`, `inline-toolbar.ts` | Barra del editor, menús y barra de formato |
| `history.ts`, `drag.ts`, `notices.ts`, `issues.ts` | Deshacer, arrastrar, avisos y marcas de validación |
| `richtext.ts`, `caret.ts` | Limpieza del texto con formato y posición del cursor |
| `libraries.ts` | Tipos de la imagen y el documento elegidos, y el catálogo de documentos |
| `mount.ts` | `mount(host, json, config, hooks)`: monta el editor dentro de un contenedor vacío y devuelve un `EditorHandle` (`json`, `markSaved`, `isDirty`, `replaceBlocks`, `markIssues`, `clearIssueMarks`, `focusBlock`, `dispose`) |
| `../formulario/main.ts` | Lo que importa `BlockEditor.razor`: monta el editor, avisa a .NET de «hay cambios», guarda la copia local (`copia-local.ts`) y avisa al salir |

## Montarlo desde Blazor

`BlockEditor.razor` (`Components/Admin`) pinta un contenedor vacío que no se vuelve a pintar e importa `js/dist/formulario/main.js` con la versión del archivo en la dirección. Detalles que conviene saber:

- `dispose()` cancela un `AbortController` con todos los oyentes de `window` y `document`, y quita lo que cuelga de `body` (aviso flotante, menús). Un oyente global nuevo debe usar `{ signal }`; la prueba `mount.test.ts` falla si no lo hace.
- El cuerpo viaja como flujo (`DotNetStreamReference` hacia el navegador, `IJSStreamReference` de vuelta), con el máximo de `ContentSecurity:MaxJsonBytes`. Un mensaje normal del circuito se corta a los 32 KB.
- El aviso de «hay cambios» llega a .NET solo al pasar de un estado al otro, no en cada tecla. Cuenta también los controles con `data-draft-field` del formulario.
- La copia local está en `localStorage` (`borrador:{clave}`), se guarda un segundo después de dejar de escribir, caduca a los 7 días y se borra al guardar. Una copia que se ofrece recuperar no se pisa hasta el primer guardado; después, lo nuevo se copia encima y ella sigue en memoria hasta que se recupera o se descarta. Lee los campos del documento, no de .NET, así que recoge lo escrito aunque el circuito esté caído.
- Guardar son dos pasos: `ReadForSaveAsync` anota lo que se envía y `MarkSavedAsync` da por guardado solo eso. Devuelve `false` si se siguió escribiendo, y entonces el aviso y la copia local siguen. `SettleAsync` lo repite cuando Blazor ya ha pintado lo que cambió el servidor.
- Para el formulario: `OnMounted` (ya se puede leer el cuerpo), `OnSaveRequested` (Ctrl+S), `WatchEditAsync` con `OnEdited` (avisa una sola vez de la siguiente edición, para decir que una validación se quedó vieja) y `FocusFieldAsync(id)` (lleva el foco a un control o al aviso que se acaba de pintar).
- Las ventanas de imágenes y documentos son el `MediaPicker` de Blazor. El formulario las registra en `window.openMediaLibraryModalForInline` y `window.openDocumentPicker`; sin ellas, el bloque avisa de que el selector no está disponible.

## Los formularios de artículo y de página

`ArticleForm` y `PageForm` heredan de `ContentFormBase`, que pone lo común: leer y guardar el cuerpo, copia local, cambios sin guardar, edición simultánea y errores junto a cada campo.

- Guardar no sale del formulario. Al crear, pasa a la dirección de edición.
- Se puede seguir escribiendo mientras guarda: solo se da por guardado lo que se envió.
- **Copia local.** Si se corta la conexión o se cierra la pestaña, al volver se ofrece recuperar lo escrito. Es por persona y por contenido, y solo está en ese navegador. Guardar sin decidir no la borra, y lo que se escribe después vuelve a tener copia. Si el artículo se guardó después, recuperarla no cambia su estado.
- **Edición simultánea.** Si otra persona guardó después de abrir, no se pisa: se puede ver lo nuevo o guardar encima. Guardar encima cambia el texto, no el estado que haya puesto la otra persona. Aprobar comprueba lo mismo, y «Aprobar de todas formas» aprueba el texto que se ve en pantalla. La comprobación se hace al leer, justo antes de guardar, así que dos guardados en el mismo instante no se detectan.
- **Validar** revisa dirección, autor, estructura, párrafos y enlaces. **SEO** revisa título, resumen, categoría, portada, imágenes y enlaces internos (guía `panel-seo.md`). Ninguno guarda.
- **Corregir con IA** deja el resultado en pantalla, sin guardar, y se puede deshacer. **Reescribir con IA** parte de lo guardado y crea otro artículo en revisión.
- Un artículo en revisión no se publica al guardar: alguien con permiso elige publicar, programar o dejar como borrador al aprobarlo. Ninguna opción viene marcada.
- Un documento que solo estaba en el cuerpo deja de estar adjunto al quitar su bloque, y se dice al guardar. Los adjuntados a mano se quedan, también si se ponen en el cuerpo, mientras el formulario siga abierto. Al volver a abrirlo, uno que esté en los dos sitios cuenta como del cuerpo: el servidor guarda una sola lista. Para conservarlo, márcalo en «Elegir documentos».
- Las páginas Quiénes somos, Contacto, privacidad y cookies no cambian de dirección ni se eliminan: el sitio las enlaza siempre.
- Un campo nuevo necesita `data-draft-field` (cuenta como cambio y entra en la copia local; si puede llevar datos de otra persona, también `data-draft-private`, que lo deja en `sessionStorage`), su caso en `ApplyDraftFields` y, si el servidor puede rechazarlo, en `FocusFirstErrorAsync`.

### Experiencia propia

El panel «Experiencia propia» del artículo guarda un caso real para que la IA lo redacte: situación, problema, diagnóstico, solución, resultado, lección, origen, atribución, permiso y fecha.

- **Es privado.** No sale en la web, en la búsqueda ni en los datos estructurados. Solo se publica lo que quede escrito en el cuerpo. No pongas datos personales: la IA recibe los textos del caso. Lo único personal que puede citar es la atribución («Marta, lectora de Getafe»).
- **La IA solo lo usa si está completo:** la situación y, además, la solución o el resultado. Si el caso es de un lector o de un instalador, hace falta marcar «Tengo permiso para publicar este caso». El panel dice qué falta.
- **Añadir hueco de experiencia**, en la barra del editor, pone `[EXPERIENCIA PENDIENTE: …]` después del bloque seleccionado. Con el material listo, «Corregir con IA» cambia la marca por una sección con el caso; sin material, la deja como está.
- «Reescribir con IA» usa el material guardado y lo copia al artículo nuevo.
- **Con un correo, un teléfono, un DNI o NIE o un CUPS, la IA no lo usa** hasta que lo quites. No se detectan nombres ni direcciones: revísalos tú. «Validar» también avisa si están en el texto del artículo, y el detalle de la corrida si lo escribió la automatización.
- **Enlace nuevo de la IA, sin comprobar.** Al corregir con un caso, el servidor no visita los enlaces que añade la IA: la dirección podría llevar datos del caso. Míralos y pulsa «Validar».
- **Guárdalo antes de cerrar la pestaña.** Sin guardar, solo está en esa pestaña y se borra al salir del panel. El resto del artículo sí tiene copia local.
- «Corregir con IA» no escribe en preguntas frecuentes, botones, pies de imagen, documentos ni vídeos: ahí, la marca la sustituyes tú.
- **No está en el historial de versiones.** Si alguien retira su permiso, vacía el panel y guarda: no queda copia en ese artículo. Mira también los que se crearon a partir de él con «Reescribir con IA», y el cuerpo si ya se había contado.

Un artículo con una marca pendiente se puede guardar, pero no aprobar, publicar ni programar. Hay tres, siempre en mayúsculas y con dos puntos:

| Marca | Qué falta |
|---|---|
| `[EXPERIENCIA PENDIENTE: …]` | Un caso real |
| `[DATO PENDIENTE: …]` | Una cifra o un dato comprobado |
| `[FUENTE PENDIENTE: …]` | El enlace a la fuente |

Las redes de la barra «Compartir» se eligen en Inicio, porque valen para todo el sitio.

## Bloques con reglas propias

| Bloque | Qué conviene saber |
|---|---|
| Preguntas frecuentes | Cada respuesta se despliega al pulsarla. Todas las preguntas de la página van en un solo `FAQPage`. Google ya casi nunca lo muestra en sus resultados |
| Llamada a la acción | El enlace es una ruta del sitio (`/calculadora-solar`) o una dirección `https`. Si apunta fuera, se abre en otra pestaña |
| Vídeo de YouTube | Se pega la dirección y se guarda solo el identificador. La web no contacta con YouTube hasta que se pulsa |
| Anuncio | Solo en artículos. Marca el sitio; la unidad se elige en `/admin/publicidad` (guía `publicidad.md`) |
| Cita | Con enlace a la fuente, la atribución enlaza a ella |

- La corrección con IA no ve ni cambia las preguntas, los botones, los vídeos, los anuncios ni las citas con fuente: revísalos a mano.
- **Antes de publicar el primer vídeo**, añade YouTube a la política de cookies: puede usarlas al reproducir.
- **Antes de volver a una versión anterior de la aplicación**, quita estos bloques, las fuentes de las citas y la unidad de la ubicación «Bloque Anuncio». Esa versión no sabe leerlos: fallarían el contenido y los listados donde salga, también en la web pública, y la publicidad volvería a los valores iniciales.

## Añadir un tipo de bloque

1. En el servidor: el bloque en `Domain/ContentBlocks`, su DTO en `Application/DTOs/ContentBlocks`, la conversión, la limpieza del texto y la vista pública. El compilador no avisa de todos los sitios: busca `ContentVideoBlock` para ver los que hacen falta (búsqueda, historial, validación, corrección con IA, MongoDB y vista).
2. Regenera los tipos del editor:

   ```powershell
   $env:ACTUALIZAR_TIPOS_EDITOR = '1'; dotnet test tests/ContenidoBloques.Tests -c Release --filter EditorContractTests; Remove-Item Env:ACTUALIZAR_TIPOS_EDITOR
   ```

3. `pnpm run check:js` falla hasta que el tipo nuevo tenga módulo. Créalo en `blocks/` (el más corto es `divider.ts`) y añádelo a `blocks/index.ts`. Con eso ya sale en «Añadir bloque», en «Convertir en» y en el buscador. Si solo tiene sentido en artículos, añádelo también a `ARTICLE_ONLY`.
4. Añade su caso a `editor.test.ts` y ejecuta `pnpm run test:js`.

Si alguien cambia un bloque en el servidor y olvida el paso 2, `EditorContractTests` falla.

## Qué comprobar a mano

Las pruebas usan un navegador simulado, que no reproduce la selección de texto ni el arrastre. Si tocas `inline-toolbar.ts`, `caret.ts`, `popover.ts` o `drag.ts`, pruébalo en el panel: negrita, resaltado y enlace sobre texto seleccionado, «/» en un párrafo vacío, flechas en el menú, mover un bloque con el teclado y arrastrarlo.
