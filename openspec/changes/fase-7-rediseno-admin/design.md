# Design

## Consulta del inicio (`Application/Dashboard/SiteOverviewQuery.cs`)

- `GetSiteOverviewQuery` → `SiteOverview(ArticleCounts Articles, int? SitemapUrls, AdSenseReadiness? AdSense, string? Automation)`. Exige sesión; cada parte solo llega con su permiso:
  - `ArticleCounts` (todos, publicados, borradores, en revisión, programados): cualquier sesión.
  - `SitemapUrls`: `ArticlesEditAll`. Cuenta lo mismo que `SeoController`: portada, `/publicaciones`, páginas fijas, autores indexables, calculadora si está disponible y revisada, artículos publicados y categorías activas con artículos.
  - `AdSenseReadiness(IReadOnlyList<AdSenseStep> Steps, bool AdsTxtReady)`: `AdvertisingManage`. Pasos deducidos de `AdvertisingVersion`.
  - `Automation`: `AutomationRun`. «Desactivada», «En pausa», «En marcha» o «En reposo».
- Usa puertos y servicios de `Application`; ninguna vista inyecta infraestructura.

## Marco (`_AdminLayout.cshtml`)

- Lista de grupos y entradas declarada arriba de la vista, cada una con su `Permission?` (nulo = cualquier sesión). Un grupo sin entradas visibles no se pinta.
- Entrada activa por prefijo de la ruta (`/admin` exacto para Panel). La miga sale del título de la vista y del grupo de la entrada activa.
- La cabecera es una franja azul (`bg-brand-900`) de 280 px tras el contenido, como el prototipo; las tarjetas suben sobre ella.
- En móvil el menú sigue plegado bajo la barra (`admin-menu.js`).
- El avatar enlaza a «Mi cuenta»; la cuenta y «Cerrar sesión» van al pie del menú (en móvil, dentro del panel plegado).
- Con `ViewData["Focus"]` (editor de artículo) no hay menú ni franja: el formulario pinta su barra. El layout sigue emitiendo el token antiforgery, que usa la subida de imágenes del editor.

## Inicio

- Indicadores, medidores y filas de salud como `RenderFragment` dentro de `DashboardHome`.
- Los avisos de comentarios pendientes y la salud SEO se conservan debajo.

## Artículos

- Pestañas con `role="tablist"`; filtros con `<select>` nativo (`select.css`); origen desde `ArticleResponseDto.Origin`.
- La tabla conserva destacar, ver, editar y eliminar según permisos.

## Editor

- `ArticleForm.razor` pinta la barra superior (sticky) y la rejilla `1fr 340px`. «Guardar cambios» (`#saveTop`) guarda con el estado elegido en Publicación; «Publicar», «Programar» o «Enviar a revisión» fijan ese estado y guardan.
- El editor de bloques (TypeScript) cambia solo la interfaz: menú de inserción con filtro (`menus.ts`) y menú de bloque con ancho completo, mover y eliminar. Las pruebas de Vitest cubren el filtro y el menú.
