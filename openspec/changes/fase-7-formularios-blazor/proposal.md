# Proposal

## Why

Sección 5.1 del plan y ADR-006: los formularios de artículo y de página son las dos últimas pantallas de contenido en MVC, con unas 1.600 líneas de JavaScript entre vistas y archivos sueltos. Dependían del editor de bloques, que solo sabía montarse al cargar la página, y de las ventanas de medios, que ahora están en Blazor.

## What Changes

- **Formulario de página informativa** y **formulario de artículo** en Blazor, con las mismas direcciones y los mismos permisos por botón.
- **El editor de bloques se puede montar y desmontar** desde un componente. El editor en sí no cambia.
- **Guardar sin salir**: el formulario se queda abierto con el resultado a la vista. Antes volvía a la lista.
- **Copia local de lo escrito** en el navegador: si se corta la conexión o se reinicia el servidor, al volver se ofrece recuperarlo.
- **Aviso de cambios sin guardar** para todo el formulario, no solo para el cuerpo.
- **Aviso de edición simultánea**: si otra persona guardó mientras tanto, no se pisa su trabajo sin decirlo.
- **Errores junto a su campo**, también los del cuerpo, que llevan al bloque.
- **Revisión SEO** del cambio `fase-7-panel-seo` y **selector de medios** del cambio `fase-7-biblioteca-medios` dentro del formulario.
- **Correcciones**:
  - Cambiar el título de un artículo ya publicado cambiaba su dirección sin pedirlo. Ahora la dirección solo sigue al título mientras el artículo no se ha publicado y nadie la ha escrito a mano.
  - Guardar borraba la lista de imágenes del artículo, de la que sale el mapa del sitio.
  - Abrir y guardar fijaba como portada una dirección calculada.
  - Una dirección con mayúsculas, espacios o barras se aceptaba al guardar.
  - Los límites de título, resumen y subtítulo solo se comprobaban en el formulario web.
  - Una página sin subtítulo se rechazaba aunque es opcional.
  - «Reescribir con IA» no comprobaba si quien lo pide puede abrir ese artículo.

## Capabilities

### New Capabilities

- `content-forms`: formularios de artículo y de página del panel.

### Modified Capabilities

<!-- Ninguna. -->

## Impact

- **HTML público, URL, canonical, JSON-LD, Consent Mode, GTM, AdSense y `ads.txt`**: sin cambios.
- **Base de datos**: sin cambios.
- **Se retiran** las vistas, los scripts y los endpoints JSON que solo usaban estos formularios. Siguen `upload-inline`, la descarga de documentos del panel y la subida, que van por HTTP.
- **Fuera de alcance**: autoguardado en el servidor, vista previa con enlace, programación desde un calendario, edición de etiquetas, y acceso y «Mi cuenta», que siguen en MVC porque emiten la cookie de sesión.
