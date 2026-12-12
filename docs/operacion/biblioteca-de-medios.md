# Biblioteca de medios

Imágenes en `/admin/imagenes` y documentos en `/admin/documentos` (roles Administrador y Editor). Desde el formulario de
un artículo o de una página, quien escribe elige o sube sin salir de él.

## Subir

- Hasta 10 archivos a la vez, arrastrando o eligiéndolos. Cada uno muestra su avance y, si falla, su motivo.
- Las imágenes se guardan en WebP, en tres anchos y sin datos EXIF. Máximo 20 MB (`Images:MaxSizeBytes`).
- Los documentos quedan **privados** salvo que marques «Público». Privado no es secreto: si un artículo publicado lo
  adjunta, cualquiera puede descargarlo desde ahí.

## Texto alternativo

Es lo que leen los lectores de pantalla y los buscadores. El nombre del archivo no cuenta: una imagen sin describir
aparece como «Sin texto alternativo» y tiene su propio filtro.

En el cuerpo de un artículo manda el texto que escribes en el bloque; si no lo hay, se usa el de la biblioteca.

## Punto focal

Marca lo más importante de la imagen en su ficha, con el ratón, el dedo o las flechas del teclado. Cuando el sitio la
recorta (portada, listados, tarjetas y relacionados), ese punto se queda a la vista. Sin punto focal, el recorte va
centrado, como siempre.

No se aplica en la portada del artículo, que se ve entera, ni en la foto de un autor.

## Etiquetas

Sirven para encontrar medios, no se ven en el sitio. Se guardan en minúsculas, hasta 20 por medio. Con varios
seleccionados puedes añadir o quitar etiquetas a todos a la vez.

## Borrar

- Un medio que se usa **no se borra**, ni solo ni en lote. La ficha dice en qué artículo, página, autor o redirección
  está; quítalo antes de ahí.
- Al borrar varios, se quedan los que se usan y se borra el resto.
- Si aparece en versiones antiguas del historial, la ficha avisa: al restaurar una de ellas se vería rota.
- El borrado quita también los archivos del almacenamiento y no se puede deshacer.
- No se puede saber si otra web, una red social o un correo enlaza el archivo.

Las ediciones, el cambio de visibilidad, el etiquetado en lote y los borrados quedan en la auditoría.

## Al desplegar esta versión

No hay migración. Los medios antiguos siguen igual, sin etiquetas ni punto focal, y se puede volver a la versión
anterior. Entra en `/admin/imagenes`, filtra por «Sin texto alternativo» y empieza por las que estén en uso.
