# Design

## Procesos y modo

| `Worker:Mode` | Web | Worker |
|---|---|---|
| `InProcess` (defecto) | Cliente de Hangfire, servidores de Hangfire, trabajos recurrentes, panel, despachador del outbox | No se despliega |
| `External` | Cliente de Hangfire (encola «Ejecutar ahora»), panel, despachador del outbox | Servidores de Hangfire y trabajos recurrentes |

- Dos servidores de Hangfire de un hilo cada uno: `automation` y `publishing` (+ `default`). Una corrida larga no retrasa la publicación de programados.
- Si web y worker ejecutan servidores a la vez (cambio de modo a medias) no pasa nada: Hangfire entrega cada trabajo una vez y el bloqueo impide dos corridas.
- `Hangfire.Mongo`: prefijo `hangfire`, migración `Migrate` con copia de seguridad en colección, `CheckQueuedJobsStrategy.Poll` (funciona en MongoDB sin réplica y en Atlas) con intervalo de 5 s.
- El almacenamiento de Hangfire escribe en la base al crearse: la web lo crea después del guardián de entorno; el worker ejecuta el guardián antes de arrancar.

## Puertos (`Application/Automation`)

- `IAutomationRunLock`: `TryAcquireAsync` devuelve un `IAutomationRunLease` (con `StopToken`) o `null`; `IsBusyAsync`; `MarkRequestedAsync`; `RequestStopAsync`.
- `IBackgroundJobQueue.EnqueueAutomationRunAsync()`.
- Casos de uso: `StartAutomationRunCommand` (marca la petición y encola) y `StopAutomationRunCommand`.
- `AutomationSchedule.IsDue(settings, últimaCorrida, ahora)`: habilitada, no pausada, con temáticas base y pasada la frecuencia desde el inicio de la última corrida (persistida, no en memoria).

## Bloqueo (`MongoAutomationRunLock`, colección `locks`)

- Documento `_id: "automation"` con `Owner`, `LockedUntil`, `StopRequested`, `RequestedAt`.
- Adquirir: `findOneAndUpdate` con `upsert` si `LockedUntil` es nulo o pasado; una clave duplicada significa que otro lo tiene.
- La concesión dura 60 s y se renueva cada 15 s; en cada renovación lee `StopRequested` y cancela `StopToken`. Si el proceso muere, el bloqueo caduca solo.
- `IsBusy` = bloqueo vigente o petición de los últimos 2 minutos aún no recogida.

## Progreso

- Eventos de dominio `AutomationRunChanged(RunId, Change)` y `AutomationSettingsChanged(SettingsId)`; la corrida se guarda antes de publicar cada evento.
- `AutomationProgressNotifier` (web) carga la corrida, actualiza `AutomationLiveState` y avisa a `ICmsChangePublisher`.
- `OutboxChangeListener` (web) vigila las inserciones del outbox con *change streams* y despierta al despachador; si el servidor no es un conjunto de réplicas, lo registra y se queda en el sondeo de 10 s.
- `GetStatusAsync` toma `IsRunning` del bloqueo y, si la web se reinició durante una corrida, recupera la foto de la corrida en curso desde la base.

## Despliegue

- `Dockerfile`: etapas `worker-publish` y `worker` antes de `runtime`, para que la imagen por defecto siga siendo la web. Comprobación de salud del worker por un archivo de latido (`/tmp/worker-alive`) que se renueva cada 30 s.
- CI publica `ghcr.io/<repo>-worker:latest` y `:sha` junto a la imagen web.
