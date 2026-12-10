# Design

## Decisiones

1. **Una sola fuente de datos.** El artículo guarda `AuthorId` y `Author` (el nombre, para listados y agentes). Cargo, biografía, foto y perfiles se leen del autor al pintar el artículo: es una lectura más por identificador. Al cambiar el nombre, el caso de uso lo actualiza en sus artículos.
2. **Página solo con biografía.** Una página de autor sin biografía es contenido pobre y perjudica la valoración del sitio. Sin biografía responde 404 y el artículo muestra el nombre sin enlace.
3. **Firmas de la automatización con identificador fijo.** Qué secciones firma cada una sigue en `EditorialAuthors`; los datos viven en la base. Se localizan por identificador, así que se pueden renombrar. No se pueden borrar. Si la persona está desactivada, firma el equipo.
4. **Migración aditiva.** Agrupa por nombre, toma los datos del artículo más reciente y solo toca artículos sin `AuthorId`. Conserva los campos antiguos para poder volver a la versión anterior durante el despliegue. Un artículo creado por la versión anterior se enlaza en el siguiente arranque.
5. **Desactivar en vez de borrar.** Un autor con artículos no se borra. Desactivado, conserva su página y sus artículos, pero no se ofrece para artículos nuevos.
6. **Dirección.** `/autores/{slug}`, en plural como `/articulos/{slug}`. Cambiar el slug crea la redirección 301 con el registro existente.

## Riesgos

- Dos artículos con la misma firma y biografías distintas pasan a compartir la más reciente.
- La foto es una dirección de la biblioteca: borrar esa imagen deja al autor sin foto.
