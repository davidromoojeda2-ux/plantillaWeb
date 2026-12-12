# Proposal

## Why

Fase 5 del plan (`docs/plan-refactorizacion-proyecto-actual.md`, secciones 6 y 14; ADR-004, decisión D4), elegida por la persona el 9 de diciembre de 2026 mientras otra sesión hace la fase 3.

- La automatización con IA corre en el proceso web (`ArticleAutomationWorker`): compite con las visitas y **cada despliegue corta la corrida en curso** (P7).
- `AutomationCoordinator` (señal, bloqueo y cancelación) y `AutomationLiveState` viven en memoria: con dos procesos, el botón «Detener» y la barra de progreso dejarían de funcionar.
- Los artículos programados solo se publican si la automatización está **habilitada**: el mismo bucle hace las dos cosas.

## What Changes

- **Proyecto `Worker`** (Worker Service) en la solución, con los mismos casos de uso que la web y desplegable como un segundo contenedor.
- **Hangfire con `Hangfire.Mongo`** (ADR-004) sobre el MongoDB actual, colecciones con prefijo `hangfire`. Trabajos:
  - `automation`: comprobación cada minuto de si toca una corrida programada y corrida manual («Ejecutar ahora»), sin reintentos automáticos para no gastar créditos de IA.
  - `publishing`: publicación de artículos programados cada minuto, **independiente de si la automatización está habilitada**.
- **Bloqueo distribuido** en MongoDB (colección `locks`) en lugar de `AutomationCoordinator`: una sola corrida a la vez entre procesos, «Detener» y «Procesando…» funcionan desde la web aunque la corrida esté en el worker.
- **Progreso por el outbox**: la automatización publica eventos `automation.run-changed` y `automation.settings-changed`; la web los despacha y actualiza la barra de progreso y el tiempo real del admin. En Atlas la web se despierta con *change streams*; sin réplica (MongoDB local) sigue sondeando.
- **Interruptor `Worker:Mode`** = `InProcess` (por defecto: la web ejecuta los trabajos, como hoy) | `External` (los ejecuta el worker). Volver atrás es cambiar una variable.
- **Panel de trabajos** de Hangfire en `/admin/trabajos`, solo para usuarios del admin.
- **Despliegue**: etapa `worker` en el `Dockerfile`, imagen `-worker` en GHCR desde CI, servicio opcional en `docker-compose.yml` y guía en `docs/operacion/worker.md`.
- **Dependencias**: `MongoDB.Driver` 3.13.0 → 3.14.1 (lo exige `Hangfire.Mongo`) y `Newtonsoft.Json` 13.0.3 fijado (Hangfire arrastra la 11.0.1, con una vulnerabilidad conocida).

## Capabilities

### New Capabilities

- `background-jobs`: trabajos en segundo plano con Hangfire, modo de ejecución y proceso worker.
- `automation-run-control`: control de la corrida de automatización entre procesos (bloqueo, detener, progreso).

### Modified Capabilities

<!-- Ninguna especificación vigente cubre estos comportamientos. -->

## Impact

- **HTML público**: sin cambios.
- **Producción**: con `Worker:Mode=InProcess` (valor por defecto) el comportamiento es el actual salvo que los programados se publican aunque la automatización esté deshabilitada. Pasar a `External` requiere crear el servicio worker en Dokploy (guía en `docs/operacion/worker.md`).
- **MongoDB**: colecciones nuevas `locks` y `hangfire.*`.
- **Fuera de alcance** (quedan para otra iteración): colas `media` (variantes de imagen fuera de la petición), `maintenance` (enlaces rotos periódicos), sitemap e IndexNow; mover el despacho del outbox al worker (sus manejadores actuales actualizan memoria de la web); OpenTelemetry.
