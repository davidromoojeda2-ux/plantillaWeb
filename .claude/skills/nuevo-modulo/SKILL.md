---
name: nuevo-modulo
description: Crea un módulo funcional nuevo en la arquitectura limpia del proyecto .NET - carpeta en Application con casos de uso y puertos, adaptadores en Infrastructure, registro en AddApplication/AddInfrastructure y reglas de arquitectura. Úsala cuando haya que añadir un área funcional nueva (por ejemplo /nuevo-modulo Ads).
argument-hint: <NombreModulo>
---

# /nuevo-modulo

Argumento: nombre del módulo en PascalCase (`$ARGUMENTS`). Debe estar en la sección 2.2 del plan o en un ADR; si no, detente y pide al `arquitecto` que lo apruebe.

## Pasos
1. Lee la skill `dominio` y el cambio de OpenSpec que lo justifica.
2. Crea la estructura:
   ```text
   Domain/<Modulo>/                 entidades, value objects y eventos del módulo (sin MongoDB ni ASP.NET)
   Application/<Modulo>/
   ├── <CasoDeUso>/                  Command o Query + Handler (+ validador)
   ├── Ports/                        I<Entidad>Repository y otros puertos de salida
   └── Dtos/                         DTOs que devuelve el módulo
   Infrastructure/<Modulo>/          adaptadores: repositorio MongoDB, clientes externos
   ```
3. Registro: un método `Add<Modulo>()` llamado desde `AddApplication()` y otro desde `AddInfrastructure(config)`. `Program.cs` no registra tipos sueltos.
4. Colecciones nuevas: nombre en `snake_case`, índices en `MongoDbIndexer`, sin cambios destructivos.
5. Si otros módulos necesitan saber algo de este, publica un evento de dominio (outbox); no llames a sus repositorios.
6. Ejecuta `dotnet test paginaWeb.slnx -c Release`: las pruebas de `tests/Architecture.Tests` deben pasar sin tocar su línea base.

## Criterios de terminado
- El módulo no depende de la infraestructura de otro módulo.
- Las reglas de arquitectura pasan y el plan o un ADR reflejan el módulo.
