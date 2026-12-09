# Design

## Renombrado mecánico (D1)

- `git mv Domine Domain`, `git mv Aplication Application` y renombrado de los `.csproj`.
- Sustitución de palabra completa (`\bDomine\b` → `Domain`, `\bAplication\b` → `Application`) en `.cs`, `.cshtml`, `.razor`, `.csproj`, `.slnx` y `Dockerfile`. No hay espacios de nombres ni tipos `*.Domain` o `*.Application` previos que puedan colisionar.
- El commit no incluye ningún otro cambio, ni siquiera de documentación, para que se revise con `git show --stat -M` y otras ramas lo integren con detección de renombrados. La documentación se actualiza en un commit aparte.
- Los documentos históricos (cambios de OpenSpec archivados o de otras fases) no se reescriben.
- Datos: MongoDB usa discriminadores explícitos (`SetDiscriminator("paragraph")`) y la serialización JSON usa `JsonDerivedType` con nombres fijos; ningún dato guardado contiene nombres de ensamblado o de espacio de nombres.

## `Application` sin ASP.NET

- Se sustituye la `FrameworkReference Microsoft.AspNetCore.App` por `PackageReference` a `Microsoft.Extensions.Caching.Abstractions`, `Microsoft.Extensions.Logging.Abstractions`, `Microsoft.Extensions.Options` y `Microsoft.Extensions.DependencyInjection.Abstractions` (versión 10.0.x, la del SDK).
- `Microsoft.Extensions.Options` no es un paquete `*.Abstractions`, pero `IOptions<T>` vive ahí; la regla 2.3.2 del plan lo admite como parte de `Microsoft.Extensions.*`.

## Registro por capa

- `Application/DependencyInjection.cs`: `AddApplication(this IServiceCollection)` registra los servicios de aplicación (`IMenuService`, `IArticleService`, …, `ContentBodySanitizer`, `DocumentValidator`, `AutomationCoordinator`, `AutomationLiveState`).
- `Infrastructure/DependencyInjection.cs`: `AddInfrastructure(this IServiceCollection, IConfiguration)` liga las opciones (`MongoDB`, `ContentSecurity`, `Documents`), registra MongoDB y su *health check*, repositorios, almacenamiento, procesado de imágenes, documentos, IA y Serper.
- `Infrastructure/Persistence/DatabaseInitialization.cs`: `InitializeDatabaseAsync(this IServiceProvider, bool isProduction, ILogger)` ejecuta, en el mismo orden y con los mismos mensajes, guardián de entorno → índices → migración de páginas → siembra.
- Se queda en `Program.cs` lo propio del proceso web: MVC, compresión, Blazor y autenticación, tiempo real del admin (`CmsChangeBus` es un detalle de este proceso hasta la fase 5), worker embebido, límites de Kestrel y la canalización HTTP. `AddPublicSite()` y `AddAdmin()` se crean cuando las fases 3 y 7 reorganicen esas áreas.
- El orden de registro de las dos implementaciones de `IDocumentStorage` (local y S3) se conserva, porque `DocumentService` recibe ambas como `IEnumerable<IDocumentStorage>`.

## `IImageService`

- Interfaz en `Application/Interfaces/IImageService.cs` con los métodos públicos actuales de `ImageService`; sus tipos (`ImageMetadata`, DTOs) ya están en `Domain` y `Application`.
- Registro: `AddScoped<IImageService, ImageService>()`. Las pruebas que construyen `ImageService` directamente no cambian.
- `IDocumentService` ya existía (la medida P2 del plan es anterior); solo se comprueba que la web no use `DocumentService`.

## División de `HomeViewModels.cs`

- `CardImage` y `PostCardViewModel` → `PostCardViewModel.cs`.
- `SectionHeaderViewModel`, `HeroViewModel`, `CategoryBentoCardViewModel`, `CategorySectionViewModel`, `textPersuasivSectionViewModel` → `HomeSectionViewModels.cs`.
- `HomePageViewModel` → `HomePageViewModel.cs`.
- `HomePageViewModelFactory` → `HomePageViewModelFactory.cs`.
- Mismo espacio de nombres (`paginaWeb.Models.Home`) y mismos nombres de tipo; renombrar `textPersuasivSectionViewModel` se deja para la fase 3 para no tocar vistas.

## Pruebas de arquitectura

- `Capas.cs` usa los nombres nuevos.
- La línea base de `WebSinInfraestructura` queda vacía.
- Se añade una regla: `Application.csproj` no tiene `FrameworkReference` ni paquetes `Microsoft.AspNetCore.*`. Se comprueba sobre el proyecto y no sobre el ensamblado, porque el compilador solo registra los ensamblados que algún tipo usa y la `FrameworkReference` pasaría desapercibida.
