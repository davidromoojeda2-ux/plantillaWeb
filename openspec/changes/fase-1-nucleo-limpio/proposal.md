# Proposal

## Why

La fase 0 dejó la red de seguridad (instantáneas HTML, pruebas de integración y reglas de arquitectura con línea base). La fase 1 del plan (`docs/plan-refactorizacion-proyecto-actual.md`, sección 14) limpia el núcleo antes de introducir casos de uso en la fase 2:

- Los proyectos `Domine` y `Aplication` tienen nombres mal escritos (decisión D1).
- `Aplication` depende de todo ASP.NET Core (`FrameworkReference`) solo para usar `IMemoryCache`, `ILogger` e `IOptions` (P4).
- `Program.cs` registra a mano todos los servicios en 274 líneas (P3).
- La web usa la clase concreta `Infrastructure.Storage.ImageService` desde 9 tipos (P2); son las 9 entradas de la línea base de `WebSinInfraestructura`.
- `HomeViewModels.cs` mezcla 8 modelos y una fábrica de 320 líneas en un archivo de 439 (P9).

## What Changes

- **Renombrado (D1)**: `Domine` → `Domain` y `Aplication` → `Application` (carpetas, proyectos, ensamblados y espacios de nombres) en **un único commit mecánico**, sin ningún otro cambio.
- **`Application` sin ASP.NET**: se quita la `FrameworkReference` y se usan solo paquetes `Microsoft.Extensions.*.Abstractions` (y `Options`).
- **Registro por capa**: `AddApplication()` en `Application`, `AddInfrastructure(configuration)` e `InitializeDatabaseAsync(...)` en `Infrastructure`; `Program.cs` queda con lo propio de la web.
- **`IImageService`**: interfaz en `Application/Interfaces` que implementa `ImageService`; la web solo usa la interfaz. `IDocumentService` ya existía y se mantiene.
- **La web deja de importar `Infrastructure`** fuera de `Program.cs`; la línea base de `WebSinInfraestructura` queda vacía.
- **División de `HomeViewModels.cs`** en archivos por responsabilidad, sin cambiar tipos ni espacios de nombres.

## Capabilities

### New Capabilities

- `clean-core-layering`: nombres de las capas, independencia de `Application` respecto a ASP.NET, registro por capa y web sin infraestructura fuera de la raíz de composición.

### Modified Capabilities

<!-- Ninguna: el comportamiento público no cambia. -->

## Impact

- **Código**: todos los archivos C#, Razor y Blazor que importan `Domine` o `Aplication`; `paginaWeb.slnx`, los `.csproj`, `Dockerfile`; `Program.cs`; 9 tipos de la web que usaban `ImageService`; `tests/Architecture.Tests`.
- **Comportamiento público**: ninguno. Las instantáneas HTML no deben cambiar.
- **Persistencia**: ninguna. Los discriminadores de MongoDB son cadenas fijas (`paragraph`, `heading`…), no nombres de tipo, así que el renombrado de espacios de nombres no afecta a los datos guardados.
- **Ramas abiertas**: el renombrado toca casi todos los archivos C#. Las ramas o worktrees con cambios en `Domine/`, `Aplication/` o en archivos que los importan deben integrarse antes o rebasarse después (Git detecta los renombrados de carpeta).
- **Fuera de alcance**: casos de uso, `Result` y división de controladores (fase 2); quitar `@inject` de vistas (fase 3); `AddPublicSite()`/`AddAdmin()` (se hacen cuando esas áreas se reorganicen).
