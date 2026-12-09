using Application.Common;
using Domain.Common;
using Domain.Events;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using MongoDB.Driver;

namespace Infrastructure.Persistence;

/// <summary>Evento pendiente o procesado en la colección <c>outbox</c>.</summary>
public sealed class OutboxMessage
{
    public string Id { get; set; } = EntityId.New();
    public string Type { get; set; } = string.Empty;
    public string Payload { get; set; } = string.Empty;
    public DateTime OccurredAt { get; set; }
    public DateTime? ProcessedAt { get; set; }
    public int Attempts { get; set; }
    public DateTime? LockedUntil { get; set; }
    public string? LastError { get; set; }
}

/// <summary>Despierta al despachador en cuanto se guarda un evento, sin esperar al siguiente sondeo.</summary>
public sealed class OutboxSignal
{
    private readonly SemaphoreSlim _signal = new(0, 1);

    public void Notify()
    {
        if (_signal.CurrentCount == 0)
        {
            try { _signal.Release(); } catch (SemaphoreFullException) { }
        }
    }

    public Task WaitAsync(TimeSpan timeout, CancellationToken ct) => _signal.WaitAsync(timeout, ct);
}

/// <summary>Guarda los eventos de dominio en MongoDB (ADR-003).</summary>
public sealed class MongoOutbox(MongoDbContext context, OutboxSignal signal) : IDomainEventPublisher
{
    public async Task PublishAsync(IEnumerable<IDomainEvent> events, CancellationToken ct = default)
    {
        var messages = events.Select(e => new OutboxMessage
        {
            Type = DomainEventTypes.NameOf(e.GetType()),
            Payload = DomainEventTypes.Serialize(e),
            OccurredAt = e.OccurredAt
        }).ToList();

        if (messages.Count == 0) return;

        await context.Outbox.InsertManyAsync(messages, cancellationToken: ct);
        signal.Notify();
    }
}

/// <summary>
/// Reclama eventos pendientes de uno en uno (seguro con varias réplicas), los entrega a sus manejadores
/// y los marca como procesados. Un fallo cuenta un intento; a los 5 intentos el evento se deja de reintentar.
/// Vive en la web hasta que la fase 5 lo mueva al worker.
/// </summary>
public sealed class OutboxDispatcherService(
    IServiceScopeFactory scopes,
    OutboxSignal signal,
    ILogger<OutboxDispatcherService> logger) : BackgroundService
{
    public const int MaxAttempts = 5;
    private static readonly TimeSpan PollInterval = TimeSpan.FromSeconds(10);
    private static readonly TimeSpan LockDuration = TimeSpan.FromMinutes(1);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                while (await DispatchNextAsync(stoppingToken)) { }
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                return;
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Error al leer el outbox; se reintentará.");
            }

            try
            {
                await signal.WaitAsync(PollInterval, stoppingToken);
            }
            catch (OperationCanceledException)
            {
                return;
            }
        }
    }

    /// <summary>Procesa un evento si hay alguno disponible. Público para las pruebas.</summary>
    public async Task<bool> DispatchNextAsync(CancellationToken ct)
    {
        using var scope = scopes.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<MongoDbContext>();
        var now = DateTime.UtcNow;

        var filter = Builders<OutboxMessage>.Filter.And(
            Builders<OutboxMessage>.Filter.Eq(m => m.ProcessedAt, null),
            Builders<OutboxMessage>.Filter.Lt(m => m.Attempts, MaxAttempts),
            Builders<OutboxMessage>.Filter.Or(
                Builders<OutboxMessage>.Filter.Eq(m => m.LockedUntil, null),
                Builders<OutboxMessage>.Filter.Lt(m => m.LockedUntil, now)));

        var message = await context.Outbox.FindOneAndUpdateAsync(
            filter,
            Builders<OutboxMessage>.Update.Set(m => m.LockedUntil, now.Add(LockDuration)),
            new FindOneAndUpdateOptions<OutboxMessage>
            {
                Sort = Builders<OutboxMessage>.Sort.Ascending(m => m.OccurredAt),
                ReturnDocument = ReturnDocument.After
            },
            ct);

        if (message is null) return false;

        try
        {
            var domainEvent = DomainEventTypes.Deserialize(message.Type, message.Payload);
            if (domainEvent is null)
            {
                logger.LogWarning("Evento {Type} desconocido en el outbox; se marca como procesado.", message.Type);
            }
            else
            {
                await scope.ServiceProvider.GetRequiredService<DomainEventDispatcher>().DispatchAsync(domainEvent, ct);
            }

            await context.Outbox.UpdateOneAsync(
                m => m.Id == message.Id,
                Builders<OutboxMessage>.Update
                    .Set(m => m.ProcessedAt, DateTime.UtcNow)
                    .Set(m => m.LockedUntil, null),
                cancellationToken: ct);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            logger.LogError(ex, "Fallo al despachar el evento {Type} ({Id}).", message.Type, message.Id);
            await context.Outbox.UpdateOneAsync(
                m => m.Id == message.Id,
                Builders<OutboxMessage>.Update
                    .Inc(m => m.Attempts, 1)
                    .Set(m => m.LastError, ex.Message)
                    // Espera creciente antes del siguiente intento: 30 s, 60 s, 90 s…
                    .Set(m => m.LockedUntil, DateTime.UtcNow.AddSeconds(30 * (message.Attempts + 1))),
                cancellationToken: ct);
        }

        return true;
    }
}
