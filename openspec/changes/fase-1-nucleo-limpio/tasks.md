# Tasks

## 1. Renombrado mecánico (D1)

- [x] 1.1 Renombrar carpetas y proyectos `Domine` → `Domain` y `Aplication` → `Application`.
- [x] 1.2 Sustituir los espacios de nombres en C#, Razor, Blazor, `.csproj`, `.slnx` y `Dockerfile`.
- [x] 1.3 Compilar y probar; commit único sin otros cambios.
- [x] 1.4 Actualizar la documentación vigente (`CLAUDE.md`, plan, agentes, guías) en un commit aparte.

## 2. Aplicación sin ASP.NET

- [x] 2.1 Sustituir la `FrameworkReference` de `Application` por paquetes `Microsoft.Extensions.*`.
- [x] 2.2 Prueba de arquitectura: `Application` no referencia ensamblados `Microsoft.AspNetCore.*`.

## 3. Registro por capa

- [x] 3.1 `AddApplication()` en `Application`.
- [x] 3.2 `AddInfrastructure(configuration)` en `Infrastructure`.
- [x] 3.3 `InitializeDatabaseAsync(...)` en `Infrastructure` con el mismo orden y mensajes.
- [x] 3.4 `Program.cs` usa los métodos de extensión.

## 4. Web sin infraestructura

- [x] 4.1 Crear `IImageService` y registrarlo.
- [x] 4.2 Sustituir `ImageService` por `IImageService` en los 9 tipos de la web y quitar los `using Infrastructure.*`.
- [x] 4.3 Comprobar que la web no usa `DocumentService` concreto.
- [x] 4.4 Vaciar la línea base de `WebSinInfraestructura`.

## 5. División de `HomeViewModels.cs`

- [x] 5.1 Separar modelos y fábrica en archivos por responsabilidad, sin cambiar tipos ni espacios de nombres.

## 6. Verificación

- [x] 6.1 `dotnet build paginaWeb.slnx -c Release -p:SkipTailwind=true` sin errores.
- [x] 6.2 `dotnet test paginaWeb.slnx -c Release` en verde, con las instantáneas HTML sin cambios.
- [x] 6.3 Actualizar el plan (fase 1 hecha, medidas P2–P4) y el ADR que corresponda si cambia una decisión.
