# Design

## Dominio

- `Domain/ValueObjects/FocalPoint.cs`: `record FocalPoint(int X, int Y)`, de 0 a 100, con `Create` que valida. `null` es «sin elegir».
- `ImageMetadata`: `List<string> Tags = []`, `FocalPoint? Focal`, `DateTime? UpdatedAt`. `DocumentMetadata`: `List<string> Tags = []`, `DateTime? UpdatedAt`. No se añade nada a los bloques: un campo nuevo ahí rompería la lectura con la versión anterior.
- `Domain/Content/MediaTags.cs`: normaliza (recorta, minúsculas, sin repetidos, sin vacías); 20 etiquetas de 40 caracteres como máximo.
- `Domain/Content/ImageAlt.cs`: regla única del texto alternativo.
  - `IsAutomatic(alt, fileName)`: vacío o igual al nombre del archivo, con o sin extensión y con guiones, guiones bajos o espacios.
  - `Resolve(blockAlt, libraryAlt, fileName)`: el del bloque si lo escribió una persona; si no, el de la biblioteca si lo escribió una persona; si no, el primero que no esté vacío.

## Aplicación (`Application/Media/`)

- `MediaReferences`: función pura que recorre los bloques y devuelve los identificadores de imagen y documento y las URL (bloque de imagen, enlaces del texto enriquecido, fuente de la cita, botón). Una prueba falla si aparece un tipo de bloque sin tratar.
- `MediaUsageIndex`: se construye con artículos, páginas, autores y redirecciones, y responde `ForImage(image)` y `ForDocument(id)`. Compara las URL por la **clave** de la variante, no por el texto, y reconoce cualquier variante. Para documentos reconoce `/documentos/descargar/{id}` con y sin nombre y `/admin/documentos/descargar/{id}`.
- `MediaUse(MediaOwner Owner, string OwnerId, string Title, string? Status, MediaPlace Place)`. `MediaOwner`: `Articulo`, `Pagina`, `Autor`, `Redireccion`. `MediaPlace`: `Portada`, `Cuerpo`, `Adjunto`, `Enlace`, `Foto`.
- Puerto `IMediaUsageSource` (adaptador en Infrastructure, con proyección): da los datos para el índice y `CountVersionsAsync`, que cuenta las versiones del historial que mencionan un medio.
- `Article.ImageIds` **no cuenta como uso**: se deriva del cuerpo en cada guardado y puede quedar atrasado. Al borrar una imagen se retira con `$pull`.
- Casos de uso, con `Result`, permiso y auditoría:
  - `GetImageLibraryQuery(ImageLibraryFilter, Page)` y `GetDocumentLibraryQuery(DocumentLibraryFilter, Page)`: `MediaManage`. Filtran en memoria sobre los metadatos, que son ligeros.
  - `SearchImagesQuery` y `SearchDocumentsQuery` para el selector: basta con sesión; devuelven si están en uso y dónde.
  - `UpdateImageDetailsCommand(Id, FileName, Alt, Tags, Focal)` y `UpdateDocumentDetailsCommand(Id, DisplayName, Description, IsPublic, Tags)`: `MediaManage`.
  - `TagMediaCommand(Kind, Ids, Add, Remove)` y `DeleteMediaCommand(Kind, Ids)`: `MediaManage`. El borrado construye el índice al empezar el lote, lo relee antes de borrar cada cinco elementos y devuelve, por elemento, borrado o en uso y dónde. `GetMediaInHistoryCountQuery(Kind, Ids)` (`MediaManage`) cuenta con una sola lectura del historial cuántos de los que se borrarían aparecen en versiones antiguas.
  - `GetMediaUsageQuery(Kind, Id)` (`MediaManage`): dónde se usa un medio y en cuántas versiones del historial aparece, para avisar antes de confirmar el borrado. `GetMediaUsesQuery(Kind, Ids)`: los usos de varios medios con una sola lectura, para las pantallas actuales.
  - Los caminos antiguos (`eliminar` y `eliminar-ajax` de imágenes y documentos, `renombrar` de documentos) llaman a estos mismos casos de uso. `IImageService.DeleteFilesAsync` e `IDocumentService.DeleteFileAsync` solo borran archivos; quien decide es el caso de uso.
- Orden del borrado: comprobar el uso, retirar `ImageIds` con `$pull` sin tocar `UpdatedAt`, borrar los metadatos y, al final, los archivos. Un fallo al borrar un archivo se anota y no deja un registro roto.
- Auditoría nueva: datos de imagen y de documento editados (incluido el cambio de visibilidad) y etiquetado masivo.
- `CmsModule.Media`: se publica al subir, editar o borrar. La caché pública se vacía con él, porque el texto alternativo y el punto focal se ven en el sitio.

## Subida

- Sigue siendo HTTP (`subir-ajax`), no por el circuito: conserva los límites del servidor y el token, y una caída del circuito no corta el archivo. El módulo `Scripts/medios/main.ts` sube uno a uno, informa del progreso y del error de cada archivo y avisa al componente.
- La cola no espera a .NET: los avisos de cada archivo (progreso, subido, error) se mandan sin esperar respuesta, porque con el circuito cortado la llamada no se resuelve nunca. Al terminar, el módulo manda un resumen con el resultado de cada archivo y lo repite cada pocos segundos hasta que el componente lo confirma o se desmonta. El componente concilia su lista con ese resumen y lo tolera repetido: un archivo se cuenta una sola vez. El aviso de archivos elegidos se repite igual, para que no desaparezcan si se eligieron con el circuito cortado.
- Solo suben los archivos de la tanda que se pidió. Lo que se añade mientras sube espera a su propio «Subir», con sus campos; los campos de la tanda en curso y la casilla «Público» se bloquean.
- Cerrar la ventana de selección con una subida en curso no cierra a la primera: avisa dentro de la ventana («Hay archivos subiéndose. Si cierras, los que faltan no se subirán.») con «Seguir» y «Cerrar igualmente».
- Una sesión caducada (401) se explica aparte del permiso (403): «Tu sesión ha caducado. Inicia sesión en otra pestaña y vuelve a pulsar Subir: aquí no se pierde nada.»
- Límite propio para imágenes: `Images:MaxSizeBytes`, 20 MB, aplicado en `ImageService` para que valga desde cualquier acción.
- El servidor ya no rellena el texto alternativo con el nombre del archivo: queda vacío y la imagen aparece en «Sin texto alternativo». El editor recibe `alt` vacío y la persona lo escribe; guardar el artículo ya lo exige.
- Subir con un artículo abierto solo anota `ImageMetadata.ArticleId`, sin guardar el artículo.

## Pantallas

- `ImageLibrary` y `DocumentLibrary`, servidas por `PantallasController`. Filtros y página en la URL.
- Piezas: `MediaUploader`, `ImageDetails`, `DocumentDetails`, `FocalPointPicker` (ratón, toque y flechas del teclado, con vista previa de los recortes 16:9, 4:3 y 1:1), `TagEditor`, `MediaUseList`, `ImageQualityForm`, `AdminDialog`.
- `MediaPicker`: ventana reutilizable. `Task<ImageMetadataResponseDto?> PickImageAsync(string? selectedId, string? articleId)` y `Task<IReadOnlyList<DocumentResponseDto>?> PickDocumentsAsync(IReadOnlyCollection<string> selectedIds, bool multiple, string? articleId)`; `null` es «cancelado». Cancelar no cambia nada. Sin `MediaUpload` no ofrece subir.
- Las ventanas MVC de los formularios siguen hasta el cambio `fase-7-formularios-blazor`, con las mismas respuestas JSON y el uso ya bien calculado.

## Sitio público

- `_ImageBlock` usa `ImageAlt.Resolve`.
- El punto focal viaja en los modelos de tarjeta (`string? ObjectPosition`, `null` si no se ha elegido o si la portada es una URL que no pertenece a esa imagen). No se aplica en la portada del artículo, que se ve entera, ni en las fotos de autor, que solo guardan una URL.
