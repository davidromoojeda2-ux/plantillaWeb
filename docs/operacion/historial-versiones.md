# Historial de versiones

Cada vez que se guarda un cambio en un artículo o en una página informativa queda una copia completa de su contenido.
Se abre con el botón «Historial» del formulario de edición.

## Quién puede verlo

Quien puede editar ese contenido: en los artículos según su rol y el estado del artículo, y en las páginas los roles con
permiso para gestionarlas (ver `usuarios-admin.md`).

## Qué se guarda

- Título, dirección, resumen o subtítulo, texto, autor, categoría, etiquetas, portada y documentos, con la fecha y el
  nombre de quien guardó. También lo que cambia un agente por MCP.
- El material de «Experiencia propia» no se guarda en las versiones, y restaurar una no lo cambia: puede llevar datos de otra
  persona, y vaciar el panel tiene que bastar para borrarlos.
- No crean versión el estado, la programación, «destacado» ni las visitas. Guardar sin cambios tampoco.
- Se conservan las 50 últimas de cada contenido. Al borrar un artículo o una página se borran sus versiones: el
  historial no sirve para recuperar contenido borrado.
- El contenido anterior a esta función no tiene historial. La primera vez que se edita se guarda también lo que había,
  como «Estado anterior al cambio».

Antes de sobrescribir se comprueba que lo actual tiene copia. Si no se puede guardar esa copia, el cambio no se guarda y
sale un error. Si lo que falla es registrar el contenido nuevo, el cambio sí queda guardado y el registro lo anota con
«No se pudo guardar la versión»; la siguiente edición lo recupera.

## Comparar

- **Con la versión anterior**: qué cambió en ese guardado.
- **Con lo que hay ahora**: qué cambiaría si la restauras.

## Restaurar

- Sustituye el contenido actual y crea una versión nueva, así que se puede deshacer restaurando la anterior.
- No cambia la dirección ni el estado. Si el artículo está publicado, el cambio se ve al momento.
- Si el autor (borrado o desactivado), la categoría o la portada ya no están, se mantienen los actuales y se avisa. Los
  documentos borrados se quitan y las imágenes del texto que falten se señalan para revisarlas.
- Una versión de la IA que nadie aprobó no se puede restaurar sobre un artículo publicado o programado. Pásalo antes a
  borrador: al restaurarla vuelve a revisión.
- Queda en la auditoría como «Restauró una versión».

## Base de datos

Colección `content_versions`, con un índice único por contenido y número que se crea al arrancar. No hay que migrar
nada, y la versión anterior de la aplicación la ignora.
