# Autores

Un autor es la firma que ve quien lee, no una cuenta del panel. Se gestionan en `/admin/autores` (roles Administrador
y Editor) y cada artículo elige el suyo en el formulario.

## Qué se guarda

Nombre, dirección (`/autores/{slug}`), tipo (persona o equipo), cargo, biografía, formación y experiencia, perfiles
públicos (solo `https`) y foto de la biblioteca de imágenes.

**Escribe solo datos reales y comprobables.** La página y los datos estructurados se los declaran a Google: una
formación inventada perjudica al sitio y engaña a quien lee.

## Cuándo hay página pública

- Solo si el autor tiene biografía. Sin ella, la dirección responde 404 y el nombre aparece en el artículo sin enlace.
- Entra en el sitemap cuando firma algún artículo publicado. Mientras no tenga ninguno lleva `noindex`.
- El artículo enlaza a la página y toma de ella cargo, biografía y foto: un cambio en el autor se ve en todos sus
  artículos sin tocarlos.

## Cambios

- **Nombre**: se actualiza en todos sus artículos sin cambiar su fecha de actualización.
- **Dirección**: la antigua redirige a la nueva con un 301 (ver `redirecciones.md`). También cambia el `@id` del autor en el JSON-LD (ver `panel-seo.md`).
- **Desactivar**: deja de ofrecerse para artículos nuevos. Los que ya firmó y su página se mantienen.
- **Borrar**: solo si no firma ningún artículo.
- La imagen que usa como foto no se puede borrar de la biblioteca: cambia antes la foto del autor.

## Firmas de la automatización

«Kely Pantoja» y «Grupo de Redactores de unautonomo» firman los borradores de la IA según la sección. Puedes editarlas,
pero no borrarlas. Si desactivas a la persona, firma el equipo; el equipo no se puede desactivar.

## Primer arranque con esta versión

Al arrancar se crean los autores que faltan a partir de las firmas copiadas en los artículos, con los datos del
artículo más reciente de cada una, y se enlazan. El registro lo resume: «Autores creados: N. Artículos enlazados…».

- Los campos antiguos de los artículos no se borran, así que se puede volver a la versión anterior.
- Los enlaces o fotos que no sean válidos se descartan.
- Los artículos sin firma no se enlazan: elige su autor al editarlos.

Después de desplegar, entra en `/admin/autores` y revisa nombres, biografías y firmas repetidas con otro nombre.
