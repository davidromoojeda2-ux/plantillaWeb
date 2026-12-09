# ADR-004 Worker en un proceso aparte con Hangfire.Mongo

| Estado | Aceptada (decisión D4) |
|---|---|
| Fecha | 2026-12-09 |
| Referencias | Plan actual, sección 6 |

## Contexto
La automatización con IA, el procesado de imágenes y las tareas programadas corren en el proceso web: compiten con las visitas y se cortan en cada despliegue.

## Opciones
| Opción | A favor | En contra | Costo / riesgo |
|---|---|---|---|
| Hangfire + Hangfire.Mongo | Reintentos, recurrentes, panel y bloqueo distribuido; usa el MongoDB actual | Dependencia de terceros (Hangfire LGPL, Hangfire.Mongo MIT) | Bajo |
| Cola propia en MongoDB | Sin dependencias | Reimplementar reintentos, panel y bloqueos | Medio |
| Quartz.NET | Planificación potente | Menos orientado a colas de trabajos; sin panel integrado | Medio |

## Decisión
Proyecto `Worker` (Worker Service) con Hangfire.Mongo, desplegado como contenedor aparte. Interruptor `Worker:Mode = InProcess | External` durante la transición.

## Consecuencias
- Dos contenedores en Dokploy; el panel de trabajos se protege dentro del admin.
- El `AutomationCoordinator` en memoria se sustituye por un bloqueo distribuido.
