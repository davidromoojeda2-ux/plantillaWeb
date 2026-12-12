# ADR-001 Monolito modular con arquitectura limpia; el CMS como API queda aplazado

| Estado | Aceptada |
|---|---|
| Fecha | 2026-12-09 |
| Referencias | Plan actual, secciones 1 y 2; `docs/plan-futuro-cms-api.md` |

## Contexto
Un solo despliegue (`paginaWeb`) mezcla sitio público, admin, worker e infraestructura: controladores de más de 1.000 líneas, la web usa tipos de infraestructura y el worker corre en el proceso web. Se valoró separar el CMS como API externa multi-sitio, pero exige dos despliegues, versionado de API y caché distribuida antes de tener el código ordenado.

## Opciones
| Opción | A favor | En contra | Costo / riesgo |
|---|---|---|---|
| Monolito modular con arquitectura limpia | Un despliegue; mejora inmediata; prepara la separación | No resuelve todavía el multi-sitio | Bajo |
| CMS como API externa ya | Multi-sitio desde el inicio | Dos despliegues, latencia, versionado; se separa código desordenado | Alto |
| CMS de terceros (Squidex, Umbraco, Orchard) | Funciones hechas | Migración total; se pierde la automatización propia | Alto |

## Decisión
Se ordena el monolito por capas y módulos (Domain, Application, Infrastructure, web y worker como adaptadores). El CMS como API se guarda en `docs/plan-futuro-cms-api.md` y se retomará después.

## Consecuencias
- Los casos de uso, el outbox y el worker separado se reutilizarán tal cual en el plan futuro.
- Las reglas de dependencia se comprueban en CI (`tests/Architecture.Tests`).
- Revisar la decisión al terminar la fase 8 o si aparece una segunda web.
