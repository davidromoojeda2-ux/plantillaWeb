---
name: nuevo-caso-uso
description: Implementa un caso de uso .NET con TDD - comando o consulta, handler con Result, reglas en la entidad de dominio, puerto de salida, adaptador MongoDB, evento de dominio y pruebas unitarias y de integración con MongoDB efímero. Úsala para cualquier cambio que agregue o modifique comportamiento (por ejemplo /nuevo-caso-uso Articles PublishArticle).
argument-hint: <Modulo> <NombreCasoUso>
---

# /nuevo-caso-uso

Argumentos: `<Modulo> <NombreCasoUso>` (`$ARGUMENTS`). Los módulos de `Application` son los de la sección 2.2 del plan (`Articles`, `Categories`, `Pages`, `Media`, `Documents`, `Comments`, `Automation`, `Settings`, `Ads`, `Seo`).

## Antes de codificar
1. Carga la skill `dominio`. Lee el cambio de OpenSpec y sus escenarios `WHEN/THEN`.
2. Decide: si es comando (cambia estado) o consulta; quién puede ejecutarlo (rol del admin, clave MCP con ámbito o público); qué evento publica; si es reintentable.

## Orden (TDD)
1. **Dominio** (`Domain/Entities`, `Domain/ValueObjects`): prueba xUnit pura por cada regla y caso borde; luego el código mínimo. Las transiciones van en métodos de la entidad (`Publicar()`, `EnviarARevision()`), no en `set` públicos. Nombra la prueba con la regla: `Rechaza_publicar_sin_revision`.
2. **Contrato del caso de uso** (`Application/<Modulo>/<Nombre>`): `record <Nombre>Command` o `<Nombre>Query`, y su `ICommandHandler<,>` / `IQueryHandler<,>` que devuelve `Result<T>`.
3. **Handler**: valida, carga el agregado por su puerto (`I<Entidad>Repository`), llama al dominio, guarda y registra el evento de dominio en el outbox. Sin MongoDB ni ASP.NET.
4. **Decoradores** (validación, autorización, auditoría, caché) se registran con Scrutor en `AddApplication()`; el handler no los repite.
5. **Adaptador** en `Infrastructure/Persistence`: implementación del puerto con MongoDB.Driver; índices en `MongoDbIndexer`; migraciones idempotentes.
6. **Prueba de integración** en `tests/` con el MongoDB efímero de `Web.IntegrationTests` (o un fixture equivalente): camino feliz, error de negocio e idempotencia si aplica.
7. **Entrada**: el controlador, componente Blazor o herramienta MCP solo construye el comando y traduce el `Result`.

## Errores
- Errores de negocio con código estable (`article.review_required`). La web los convierte en mensaje o código HTTP; una API, en `ProblemDetails`.
- Nunca devuelvas trazas, consultas ni datos internos en el mensaje.

## Criterios de terminado
- Cada escenario de OpenSpec tiene una prueba que pasa.
- `dotnet test paginaWeb.slnx -c Release` en verde, incluidas arquitectura e instantáneas.
- El PR cita el cambio de OpenSpec, qué se probó y qué quedó fuera.
