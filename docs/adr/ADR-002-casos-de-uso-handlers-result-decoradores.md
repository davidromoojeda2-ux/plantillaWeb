# ADR-002 Casos de uso con handlers propios, Result y decoradores (sin MediatR)

| Estado | Aceptada |
|---|---|
| Fecha | 2026-12-09 |
| Referencias | Plan actual, sección 3 |

## Contexto
La lógica vive en controladores y servicios grandes (`ArticulosController` 1.030 líneas, `ArticleAutomationService` 779). El admin, el MCP y el worker necesitan la misma lógica.

## Opciones
| Opción | A favor | En contra | Costo / riesgo |
|---|---|---|---|
| Handlers propios (`ICommandHandler`, `IQueryHandler`) + decoradores con Scrutor | Sin dependencias de licencia; explícito; fácil de probar | Algo de código de infraestructura propio | Bajo |
| MediatR | Conocido | Licencia comercial desde 2025 (gratuita solo bajo condiciones) | Medio |
| Servicios de aplicación grandes (como hoy) | Nada que cambiar | Acoplamiento y duplicación | Alto a medio plazo |

## Decisión
Un handler por operación que devuelve `Result<T>`; validación, autorización, auditoría, caché y *logging* como decoradores registrados con Scrutor.

## Consecuencias
- Controladores, componentes Blazor y herramientas MCP quedan como adaptadores finos.
- Hay que mantener las interfaces de handler y los decoradores comunes.

## Precisión (fase 2, 2026-12-09)
Los decoradores se registran sin Scrutor: `Application/Common/UseCaseRegistration.cs` escanea el ensamblado y envuelve cada handler en una fábrica de DI. Así `Application` sigue dependiendo solo de `Domain` y de `Microsoft.Extensions.*` (regla 2.3.2 del plan). Decoradores actuales: *logging* y traducción de excepciones de dominio a `Result`.
