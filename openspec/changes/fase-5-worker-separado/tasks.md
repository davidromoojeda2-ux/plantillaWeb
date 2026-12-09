# Tasks

## 1. Preparación

- [x] 1.1 Corregir los `\n` literales del `Dockerfile` (fase 0).
- [x] 1.2 Paquetes: Hangfire.NetCore, Hangfire.Mongo, Hangfire.AspNetCore; MongoDB.Driver 3.14.1; Newtonsoft.Json 13.0.3.

## 2. Aplicación

- [x] 2.1 `IAutomationRunLock`, `IBackgroundJobQueue`, `AutomationSchedule` con pruebas.
- [x] 2.2 Casos de uso `StartAutomationRunCommand` y `StopAutomationRunCommand` con pruebas.
- [x] 2.3 Eventos `AutomationRunChanged` y `AutomationSettingsChanged`; `AutomationProgressNotifier`.
- [x] 2.4 `ArticleAutomationService` sobre el bloqueo y el outbox; retirar `AutomationCoordinator`.

## 3. Infraestructura

- [x] 3.1 `MongoAutomationRunLock` (colección `locks`) con pruebas de integración.
- [x] 3.2 `AddBackgroundJobs` (almacenamiento, servidores, trabajos recurrentes) y `HangfireBackgroundJobQueue`.
- [x] 3.3 `OutboxChangeListener` con vuelta al sondeo.
- [x] 3.4 Prueba de integración de un trabajo de Hangfire contra MongoDB efímero.

## 4. Web y worker

- [x] 4.1 `Worker:Mode` en la web; retirar `ArticleAutomationWorker`.
- [x] 4.2 `AutomationController` con los casos de uso; panel en `/admin/trabajos` con autorización.
- [x] 4.3 Proyecto `Worker` con guardián de entorno y latido.
- [x] 4.4 Regla de arquitectura para el worker.

## 5. Despliegue y documentación

- [x] 5.1 `Dockerfile` (etapa `worker`), CI (imagen `-worker`) y `docker-compose.yml`.
- [x] 5.2 `docs/operacion/worker.md`, precisión en ADR-004 y estado en el plan.
- [x] 5.3 Compilación, pruebas e instantáneas en verde; prueba manual en local con el worker externo.
