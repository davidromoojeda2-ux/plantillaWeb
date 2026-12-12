# Proposal

## Why

Sección 5.2 del plan, «Medios»: búsqueda, etiquetas, punto focal, `alt` obligatorio, «dónde se usa» y acciones masivas. La biblioteca actual son dos vistas MVC que calculan el uso de forma incompleta: miran como mucho 100 artículos y no ven las imágenes del cuerpo de las páginas, las portadas puestas por URL ni las fotos de autor. Se puede borrar una imagen publicada creyendo que está libre.

## What Changes

- **Imágenes** (`/admin/imagenes`) y **Documentos** (`/admin/documentos`) pasan a Blazor, con las mismas direcciones y todas sus funciones.
- **Dónde se usa**: lista completa y exacta de artículos (en cualquier estado), páginas, autores y redirecciones, con el lugar (portada, cuerpo, adjunto, enlace, foto). El historial de versiones se cuenta aparte.
- **Un medio en uso no se borra**: se explica dónde está. Antes se borraba y quedaban imágenes rotas.
- **Etiquetas** en imágenes y documentos, con filtro.
- **Punto focal** de una imagen, elegido sobre la propia imagen.
- **Texto alternativo obligatorio** al editar los datos de una imagen. El nombre del archivo deja de usarse como texto alternativo. Filtro «Sin texto alternativo».
- **Acciones masivas**: etiquetar y borrar lo que no se usa, con resultado por elemento.
- **Selector de medios** en Blazor, reutilizable: primero en la foto de Autores y después en los formularios.
- **Correcciones**:
  - El filtro por artículo vinculado fallaba siempre.
  - Borrar un medio reescribía artículos enteros y les cambiaba la fecha de actualización pública.
  - Subir desde el editor un nombre repetido daba un error 500 sin explicación, y esa subida no validaba el token antifalsificación.
  - Subir una imagen con un artículo abierto guardaba el artículo sin pedirlo.
  - El nombre del archivo se insertaba en un atributo `onclick` de la biblioteca: un nombre preparado podía ejecutar código.
  - La biblioteca de imágenes no estaba en el menú.

## Capabilities

### New Capabilities

- `media-library`: biblioteca de imágenes y documentos del panel.

### Modified Capabilities

<!-- Ninguna: la descarga pública de documentos no cambia. -->

## Impact

- **HTML público**, dos cambios intencionados:
  1. El texto alternativo de una imagen del cuerpo es el que se escribió en el artículo o la página. Antes ganaba el de la biblioteca, que a menudo era el nombre del archivo. El mapa del sitio ya usaba el del artículo.
  2. Las imágenes con punto focal elegido llevan `style="object-position: X% Y%"` donde se recortan (tarjetas, Hero, cabecera de categoría, cuerpo). Sin punto focal, el HTML es idéntico.
- **URL, canonical, JSON-LD, Consent Mode, GTM, AdSense y `ads.txt`**: sin cambios.
- **Base de datos**: campos opcionales nuevos en `images` (`Tags`, `Focal`, `UpdatedAt`) y `documents` (`Tags`, `UpdatedAt`). Sin migración; la versión anterior los ignora.
- **Fuera de alcance**: recortes generados en el servidor, detección de duplicados y la cola `media` del worker.
