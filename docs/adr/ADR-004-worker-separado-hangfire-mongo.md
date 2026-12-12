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

## Precisión (fase 5)
Implementada en el cambio `fase-5-worker-separado`. Lo que se concretó o cambió respecto al plan:

- **Modo**: `Worker:Mode=InProcess` (defecto) ejecuta los trabajos en la web, igual que antes; `External` los deja al proceso `Worker` y la web solo encola. Si web y worker ejecutan servidores a la vez no pasa nada: Hangfire entrega cada trabajo una vez y el bloqueo impide dos corridas.
- **Colas de esta iteración**: `automation` (corridas, un hilo, sin reintentos automáticos para no gastar créditos de IA) y `publishing` (programados y comprobación de si toca corrida, cada minuto). Las colas `media` y `maintenance`, sitemap e IndexNow quedan para otra iteración.
- **Outbox**: el despacho **sigue en la web**, porque sus manejadores actualizan memoria de la web (tiempo real, menú y, en la fase 3, la caché de salida). El worker solo escribe eventos (`automation.run-changed`, `automation.settings-changed` y los de artículos). La web se despierta con *change streams* en Atlas; sin réplica (desarrollo) sondea cada 10 s. Una cola `outbox` en el worker solo tendrá sentido con manejadores de efecto externo (IndexNow, avisos).
- **Bloqueo**: colección `locks`, documento `automation` con concesión de 60 s renovada cada 5 s; la renovación lee la petición de «Detener». No se usa `DisableConcurrentExecution` de Hangfire porque hace falta saber desde la web si hay corrida y poder detenerla.
- **Almacenamiento**: `Hangfire.Mongo` con prefijo `hangfire`, sondeo de colas cada 5 s (funciona sin réplica) y `JobStorage` registrado por contenedor de servicios, no en la configuración estática de Hangfire. Exige `MongoDB.Driver` 3.14.1; se fija `Newtonsoft.Json` 13.0.3 porque Hangfire arrastra una versión vulnerable.
- **Panel**: `/admin/trabajos`, solo con la sesión del admin.
- **Despliegue**: etapa `worker` del `Dockerfile` (la imagen por defecto sigue siendo la web), imagen `-worker` en GHCR y guía en `docs/operacion/worker.md`.
