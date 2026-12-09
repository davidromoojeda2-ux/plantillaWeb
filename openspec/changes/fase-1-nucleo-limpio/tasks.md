# Tasks

## 1. Renombrado mecánico (D1)

- [ ] 1.1 Renombrar carpetas y proyectos `Domine` → `Domain` y `Aplication` → `Application`.
- [ ] 1.2 Sustituir los espacios de nombres en C#, Razor, Blazor, `.csproj`, `.slnx` y `Dockerfile`.
- [ ] 1.3 Compilar y probar; commit único sin otros cambios.
- [ ] 1.4 Actualizar la documentación vigente (`CLAUDE.md`, plan, agentes, guías) en un commit aparte.

## 2. Aplicación sin ASP.NET

- [ ] 2.1 Sustituir la `FrameworkReference` de `Application` por paquetes `Microsoft.Extensions.*`.
- [ ] 2.2 Prueba de arquitectura: `Application` no referencia ensamblados `Microsoft.AspNetCore.*`.

## 3. Registro por capa

- [ ] 3.1 `AddApplication()` en `Application`.
- [ ] 3.2 `AddInfrastructure(configuration)` en `Infrastructure`.
- [ ] 3.3 `InitializeDatabaseAsync(...)` en `Infrastructure` con el mismo orden y mensajes.
- [ ] 3.4 `Program.cs` usa los métodos de extensión.

## 4. Web sin infraestructura

- [ ] 4.1 Crear `IImageService` y registrarlo.
- [ ] 4.2 Sustituir `ImageService` por `IImageService` en los 9 tipos de la web y quitar los `using Infrastructure.*`.
- [ ] 4.3 Comprobar que la web no usa `DocumentService` concreto.
- [ ] 4.4 Vaciar la línea base de `WebSinInfraestructura`.

## 5. División de `HomeViewModels.cs`

- [ ] 5.1 Separar modelos y fábrica en archivos por responsabilidad, sin cambiar tipos ni espacios de nombres.

## 6. Verificación

- [ ] 6.1 `dotnet build paginaWeb.slnx -c Release -p:SkipTailwind=true` sin errores.
- [ ] 6.2 `dotnet test paginaWeb.slnx -c Release` en verde, con las instantáneas HTML sin cambios.
- [ ] 6.3 Actualizar el plan (fase 1 hecha, medidas P2–P4) y el ADR que corresponda si cambia una decisión.
