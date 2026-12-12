# Proposal

## Why

Sección 5 del plan y pendiente de la fase 6: «rediseño del admin (fase 7)». El panel tiene un menú lateral azul oscuro con una sola lista, un inicio con pocas cifras y una lista de artículos y un editor que no siguen el prototipo de `docs/prototipos/rediseno-vistas/` (`Main`, `Articulos` y `Editor`).

## What Changes

- **Marco del panel** (`_AdminLayout.cshtml`): menú blanco con grupos **General** (Panel, Estadísticas), **Contenido** (Artículos, Páginas, Categorías, Medios, Comentarios, Autores), **Operación** (Automatización con Trabajos, SEO, AdSense y publicidad, Ajustes del sitio, Redirecciones, Claves de API, Usuarios, Auditoría) y **Sitio público** (Ver portada). «Sitio activo» muestra el nombre fijo `unautonomo.com`, sin selector. Cabecera azul con migas («PANEL / ARTÍCULOS») y avatar que lleva a «Mi cuenta»; la cuenta y «Cerrar sesión» quedan al pie del menú. Cada entrada conserva su permiso.
- **Inicio** (`DashboardHome`): cuatro indicadores (publicados, por revisar, URL en el sitemap y pasos de AdSense), «Visitas al sitio» como estado vacío con «Conectar GA4», «Camino a AdSense», «Últimos artículos» y «Salud del sitio». Todo sale de la consulta nueva `GetSiteOverviewQuery`; lo que no se puede medir no aparece.
- **Ajustes del sitio** (`/admin/ajustes`): pantalla nueva con los editores de grupos de WhatsApp, perfiles sociales y redes para compartir, que hasta ahora estaban al final de Inicio.
- **Artículos** (`ArticleList`): pestañas por estado con contadores (Todos, Borradores, En revisión, Programados, Publicados), buscador, filtro de categoría y de origen (a mano o automatización) con `<select>` nativo, y tabla como el prototipo.
- **Editor de artículo**: barra superior azul con «Artículos», estado, «Vista previa», «Guardar borrador» y «Publicar»; columna lateral con Publicación, SEO con vista previa de Google y «Antes de publicar». En el editor de bloques, el «+» abre un menú con filtro y el asa de cada bloque, un menú con «Ancho completo», «Mover arriba», «Mover abajo» y «Eliminar». El JSON de los bloques no cambia.

## Decisiones

- **Estadísticas**: no hay datos de tráfico en el sistema. La entrada lleva a `/admin#visitas`, el estado vacío de «Visitas al sitio» que explica cómo conectar GA4 (`/admin/publicidad`). No se inventan cifras ni gráficas de ejemplo.
- **Camino a AdSense**: los pasos se deducen de la configuración de publicidad vigente (editor, verificación de AdSense, unidades activas, publicidad encendida y medición con GA4 o GTM). No hay fecha de «última comprobación de Google»: el sistema no la conoce.
- **Salud del sitio**: sitemap (cuenta las mismas fuentes que `/sitemap.xml`), pasos de AdSense, `ads.txt`, Consent Mode v2 (en el código) y estado del worker. «100 % responden 200» y «Monitor de disponibilidad» no se muestran: el sistema no los mide.
- **Vista previa**: no existe una ruta de vista previa de borradores. El botón abre la página pública si el artículo está publicado; si no, está desactivado y lo explica. Una vista previa de borradores necesita su propio cambio (ruta privada con permisos).
- **Ancho completo**: el JSON de los bloques no tiene ancho. La opción solo ensancha el bloque en el lienzo del editor para trabajar con tablas o imágenes; no se guarda.
- **Medios**: una sola entrada que lleva a Imágenes; Documentos queda como subentrada.

## Capabilities

### New Capabilities

- `admin-redesign`: marco, inicio, lista de artículos y editor del panel según el prototipo.

### Modified Capabilities

<!-- Ninguna. -->

## Impact

- **HTML público, URL, canonical, JSON-LD, Consent Mode, GTM, AdSense y `ads.txt`**: sin cambios. Las instantáneas públicas no cambian.
- **Base de datos y JSON de los bloques**: sin cambios.
- **Arquitectura**: la consulta nueva vive en `Application/Dashboard`; las vistas no inyectan servicios de infraestructura. Sin entradas nuevas en la línea base.
- **Fuera de alcance**: selector multi-sitio (`docs/plan-futuro-cms-api.md`), datos de GA4 y Search Console, comprobación periódica de respuestas HTTP y monitor de disponibilidad.
