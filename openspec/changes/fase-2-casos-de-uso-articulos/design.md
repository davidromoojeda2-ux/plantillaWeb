# Design

## Núcleo de casos de uso (`Application/Common`)

- `Error(Code, Message, ErrorType Type, string? Field)` con `ErrorType` = `Validation`, `NotFound`, `Conflict`, `Failure`.
- `Result` y `Result<T>` inmutables; `IsSuccess`, `Value`, `Error`; conversión implícita desde `T` y desde `Error`.
- `ICommand<TResponse>`, `IQuery<TResponse>`, `ICommandHandler<TCommand,TResponse>`, `IQueryHandler<TQuery,TResponse>` devuelven `Task<Result<TResponse>>`.
- Decoradores, de fuera hacia dentro: `LoggingDecorator` (nombre, duración y resultado) → `DomainExceptionDecorator` (traduce `DomainValidationException`, `ConflictException`, `DuplicateSlugException` y `NotFoundException` en `Result` fallido).
- **Sin Scrutor**: la regla 2.3.2 limita `Application` a `Domain` y `Microsoft.Extensions.*`. El registro escanea el ensamblado y envuelve cada handler con los decoradores en una fábrica de DI (unas 40 líneas). ADR-002 se actualiza con esta precisión.

## `Article`

- `Status`, `PublishedAt`, `ScheduledAt`, `Origin`, `ReviewedBy`, `ReviewedAt`, `ProposedPublishAt` y `PublishOnApproval` con `private set`; MongoDB los rellena por reflexión (`AutoMap` incluye propiedades con setter privado).
- `ArticleStatus.EnRevision` se añade al final; el estado se guarda como texto.
- Transiciones (el reloj entra como parámetro para que las pruebas sean deterministas):
  - `Publicar(now)`: desde cualquier estado salvo `EnRevision`; conserva `PublishedAt` si ya existía.
  - `Programar(fecha, now)`: fecha estrictamente futura.
  - `PasarABorrador(now)`: despublica sin borrar `PublishedAt`.
  - `MarcarGeneradoPorIa(propuestaFecha, publicarAlAprobar, now)`: solo al crear; `Origin = Ia`, `Status = EnRevision`.
  - `Aprobar(revisor, now)`: solo desde `EnRevision`; queda en `Borrador` revisado.
  - `CambiarEstado(destino, fecha, now)`: lo usa el formulario y delega en las anteriores.
- Invariante: un artículo `Ia` sin revisar no puede estar `Publicado` ni `Programado`; `Publicar` y `Programar` lo rechazan con `DomainValidationException`.
- Eventos: `ArticleCreated`, `ArticleUpdated`, `ArticleDeleted`, `ArticlePublished`, `ArticleScheduled`, `ArticleSentToReview`, `ArticleApproved`. La entidad acumula los suyos en una lista no persistida; los de crear, actualizar y eliminar los registra el caso de uso.

## Revisión de IA

- `ArticleAutomationService` crea con `CreateArticleCommand` y `AiProposal(ProposedPublishAt, PublishOnApproval)` en lugar de un estado. La propuesta reproduce la lógica anterior: fecha explícita o próxima hora configurada → programada; `AutoPublish` → inmediata; si no, ninguna.
- `ApproveArticleCommand(Id, Reviewer, Decision, ScheduledAt?)` con `Decision` = `Publish`, `Schedule`, `KeepDraft`. El formulario del admin propone la decisión según la propuesta y precarga la fecha.
- `ArticleList` muestra el estado «En revisión» y un filtro propio.

## Casos de uso de artículos (`Application/Articles`)

- Comandos: `CreateArticle`, `UpdateArticle`, `DeleteArticle`, `ToggleFeaturedArticle`, `ApproveArticle`, `PublishScheduledArticles`, `RewriteArticleWithAi`, `CorrectArticleWithAi`, `RemoveBrokenLinks`, `ApplyLinkActions`.
- Consulta: `ValidateArticle`.
- `IArticleService` se queda con las lecturas; las escrituras salen de él.
- La URL base del sitio (para enlaces internos) llega en el comando; el controlador la construye.

## Controladores

Mismo prefijo `admin/articulos` en los cuatro controladores, así las URL no cambian. Las vistas que generaban URL con `Url.Action("Validar", "Articulos")` pasan al controlador nuevo.

## Outbox

- Puerto `IDomainEventPublisher` en `Application`; la implementación guarda los eventos en `outbox` (`Type`, `Payload` JSON, `OccurredAt`, `ProcessedAt`, `Attempts`, `LockedUntil`) y avisa al despachador.
- `OutboxDispatcher` (servicio en segundo plano de la web): reclama lotes con `findOneAndUpdate` y `LockedUntil` (seguro con dos réplicas durante un despliegue), entrega a los `IDomainEventHandler<T>` y marca `ProcessedAt`. Reintenta hasta 5 veces. Índice TTL de 7 días sobre `ProcessedAt`.
- Manejadores: tiempo real del admin (`ICmsChangePublisher`) e invalidación del menú.
- **Limitación conocida**: el guardado del artículo y del evento no van en una transacción (las pruebas usan MongoDB sin réplica). Si el proceso cae entre ambos, se pierde el aviso, no el dato. Se revisará en la fase 5 con transacciones en Atlas.
