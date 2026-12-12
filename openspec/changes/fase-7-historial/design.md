# Design

## Decisiones

1. **Una versión es el contenido completo después de guardar**, no una lista de diferencias. Así la última versión es siempre lo que hay en el artículo, restaurar es copiar y la comparación se calcula al mostrarla. Con 50 versiones por contenido el tamaño es asumible.
2. **Nada se sobrescribe sin copia.** Antes de guardar se comprueba que la última versión coincide con lo que hay en la base; si no (contenido anterior al historial, o un registro que falló), se guarda como «Estado anterior». Si esa copia falla, el guardado se cancela. Si lo que falla es registrar la versión nueva, el guardado ya está hecho: se anota en el registro y el siguiente guardado la recupera.
3. **Solo cuenta el contenido**: título, dirección, resumen, bloques, autor, categoría, etiquetas, portada y documentos. Publicar, programar, destacar o contar visitas no crea versiones. Se detecta con una huella SHA-256 del contenido.
4. **Restaurar usa el caso de uso de edición.** No hay un segundo camino de escritura que se salte el saneado, los permisos, la portada obligatoria del Hero o los eventos.
5. **La dirección no se restaura**: cambiarla exige una redirección y es una decisión aparte. La comparación sí la muestra.
6. **Referencias que ya no existen**: si el autor (o está desactivado), la categoría o la portada de la versión ya no están, se mantienen los actuales. Los documentos borrados se quitan de los adjuntos. Se avisa de todo, también de las imágenes del texto que falten.
7. **IA sin aprobar**: cada versión guarda si en ese momento faltaba la aprobación humana; aprobar el artículo marca como revisada su última versión. Restaurar una sin aprobar en algo publicado o programado se rechaza, y en un borrador aplica `MarcarEditadoPorIa`.
8. **Comparación por bloques** (subsecuencia común más larga) y, dentro de un bloque modificado, por palabras. Si el texto es igual y cambia el formato o un enlace, se indica. Se calcula en la capa de aplicación; la pantalla solo pinta texto, nunca HTML guardado.

## Permisos

Ver y restaurar exigen poder editar ese contenido: `ArticleAccess.CanEdit` en artículos y `PagesManage` en páginas. Lo comprueban los handlers.

## Riesgos

- Dos guardados a la vez piden el mismo número: índice único y reintento.
- Las versiones guardan el nombre visible de quien editó, igual que la auditoría; ni correos ni IP.
