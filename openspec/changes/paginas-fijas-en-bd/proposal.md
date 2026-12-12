## Why

Los textos de «Quiénes somos» y «Contacto» están escritos en las vistas Razor: cambiarlos exige programar y desplegar. Las políticas, en cambio, se guardan en MongoDB y se editan en el admin (Secciones).

## What Changes

- «Quiénes somos» y «Contacto» pasan a ser páginas informativas de la colección `pages`, editables en el admin con el editor de bloques, incluidos el correo y el equipo editorial.
- Al arrancar, si no existen, se crean con el texto actual. Nunca se modifica una página que ya existe.
- Conservan sus URL (`/quienes-somos` y `/contacto`), título, canonical y tipo de JSON-LD (`AboutPage`, `ContactPage`). `/info/quienes-somos` y `/info/contacto` redirigen (301) a ellas.
- Son páginas fijas: no se pueden eliminar ni cambiar de dirección, porque el pie del sitio las enlaza.
- El sitemap las lista una sola vez y con su fecha de modificación.

### Cambios intencionados en el HTML público

Solo en estas dos páginas: el cuerpo lo pintan los bloques de contenido. El correo de contacto deja de ser un botón y pasa a un aviso con enlace; las tarjetas del equipo editorial pasan a subtítulos con texto; los `h2` tienen `id`. La metadescripción pasa a ser el subtítulo de la página, para que también se edite desde el admin.

## Capabilities

### New Capabilities
- `fixed-pages`: páginas fijas del portal editables desde el admin.

## Impact

Archivos (lista cerrada):
- `Domain/Content/FixedPages.cs` (nuevo)
- `Application/Services/OtherServices.cs` (`PageService`)
- `Infrastructure/Persistence/FixedPagesSeed.cs` (nuevo), `DatabaseInitialization.cs`
- `paginaWeb/Controllers/HomeController.cs`, `SeoController.cs`
- `paginaWeb/PublicSite/SiteRequestContext.cs` (sin `ContactEmail`, que ya no usa ninguna vista)
- `paginaWeb/Views/Home/PaginaFija.cshtml` (nueva); se eliminan `Contacto.cshtml` y `QuienesSomos.cshtml`
- `paginaWeb/Areas/Admin/Controllers/SeccionesController.cs`, `Views/Secciones/Index.cshtml`, `_PageForm.cshtml`
- Pruebas: `ContentServiceTests.cs`, `FixedPagesTests.cs` (nueva) e instantáneas `contacto` y `quienes-somos`

`Site:ContactEmail` solo se usa como valor inicial al crear las páginas.
