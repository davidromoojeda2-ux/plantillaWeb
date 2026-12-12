# Design

## Editor dentro de Blazor

- `Scripts/editor/mount.ts`: `mount(host, json, config, hooks): EditorHandle`. `start()` pasa a usarlo, así que no hay dos caminos. `EditorHandle`: `json()`, `markSaved()`, `replaceBlocks(json)`, `markIssues`, `clearIssueMarks`, `focusBlock`, `isDirty()` y `dispose()`.
- `dispose()` retira todos los oyentes globales con un `AbortController`, como ya hace `Popover`.
- `Scripts/formulario/main.ts` es el módulo que importa el componente: monta el editor, guarda la copia local y avisa al salir. Se importa con la versión del archivo en la dirección, porque los estáticos se guardan 7 días en el navegador.
- `BlockEditor.razor`: pinta un contenedor vacío y no vuelve a pintarse (`ShouldRender` es `false`). El JSON viaja como flujo (`IJSStreamReference` y `DotNetStreamReference`) con el máximo de `ContentSecurity:MaxJsonBytes`; no se amplía el límite de mensajes del circuito.
- Las ventanas de medios del editor (`window.openMediaLibraryModalForInline` y `window.openDocumentPicker`) las atiende el componente con `MediaPicker`; las firmas no cambian.

## Copia local

- `localStorage`, una por contenido y persona (`articulo:{id|nuevo}:{usuario}`), con los campos, el cuerpo, la fecha y la versión sobre la que se escribió. Se guarda un segundo después de dejar de escribir, se borra al guardar bien y caduca a los 7 días. No sale del navegador.
- Al abrir, si hay copia y es distinta de lo guardado, se ofrece «Recuperar» o «Descartar». Si el contenido cambió en el servidor después de la copia, se dice, y al recuperarla el estado y la fecha siguen siendo los del servidor.
- Se puede escribir mientras se guarda: `readForSave()` anota lo enviado y `markSaved()` compara con eso, no con lo que haya en pantalla al terminar.

## Formularios

- `AdminScreen` gana `Live` (por defecto, `true`); los formularios van con `false` y no llevan `data-live-screen`.
- `AdminScreenBase` gana errores por campo (`FieldErrors`) y una forma de guardar sin volver a cargar el modelo.
- `GetArticleForEditQuery(Id)`: exige poder editarlo y devuelve el artículo, la propuesta de la IA, sus documentos y la marca de versión. `GetPageForEditQuery(Id)`, igual para páginas.
- La marca de versión es `UpdatedAt`. `UpdateArticleCommand` y `SavePageCommand` la aceptan como `ExpectedUpdatedAt`, opcional: sin ella (MCP, worker, restaurar) el comportamiento es el de hoy. Si no coincide, devuelven `Conflict` y la pantalla deja elegir entre ver lo nuevo o guardar encima.
- Guardado en el caso de uso, no en la pantalla: longitudes (`ContentLimits` en el dominio), formato de la dirección (`SlugGenerator.IsValid`) **solo si cambia**, para no bloquear contenido antiguo, `ImageIds` derivado del cuerpo y de la portada, y `CoverImageId` vacío si la URL de portada no es de esa imagen.
- `SavePageCommand` con `PagesManage` sustituye al servicio en la pantalla y conserva sus reglas.
- La persona que aprueba sale de la sesión. Sin decisión elegida no se publica: se pide, y ninguna viene marcada.
- «Guardar encima» toma el estado actual del servidor si quien guarda no lo ha tocado. «Aprobar de todas formas» guarda primero la versión de la pantalla y aprueba esa.
- `ArticleDto.Featured` sin valor conserva el que haya: el formulario no lo enseña y no lo envía.
- Páginas: se añade `CmsModule.Pages`, que vacía la caché pública al guardar.

## Pantallas

- `PageForm` y `ArticleForm`, con piezas por sección: `ArticleCoverField`, `ArticleDocumentsField`, `ArticleStatusField`, `ArticleApprovalPanel`, `ArticleValidationPanel` y `SlugField`. La categoría se elige en el formulario y se gestiona en su pantalla, en otra pestaña: la lista se actualiza con el aviso de cambios.
- Los datos de redes del sitio dejan de editarse desde el artículo: ya están en Inicio.

## Pruebas

- Las que enviaban el formulario MVC pasan a probar el caso de uso y el componente pintado; ninguna se borra sin sustituta.
