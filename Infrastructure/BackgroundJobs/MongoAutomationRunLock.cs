using Application.Automation;
using Infrastructure.Persistence;
using Microsoft.Extensions.Logging;
using MongoDB.Driver;

namespace Infrastructure.BackgroundJobs;

/// <summary>Documento de la colección <c>locks</c>. Un bloqueo por <see cref="Id"/>.</summary>
public sealed class DistributedLockDocument
{
    public string Id { get; set; } = string.Empty;
    public string? Owner { get; set; }
    public DateTime? LockedUntil { get; set; }
    public DateTime? AcquiredAt { get; set; }
    public bool StopRequested { get; set; }
    public DateTime? RequestedAt { get; set; }
}

/// <summary>Duración de la concesión y frecuencia de renovación del bloqueo.</summary>
public sealed record AutomationLockTimings(TimeSpan Lease, TimeSpan Renew)
{
    public static AutomationLockTimings Default { get; } = new(TimeSpan.FromSeconds(60), TimeSpan.FromSeconds(5));
}

/// <summary>
/// Bloqueo de la corrida de automatización en MongoDB, compartido por la web y el worker (ADR-004).
/// La concesión caduca sola si el proceso que la tiene muere; mientras vive, se renueva y comprueba
/// si alguien pidió detener la corrida.
/// </summary>
public sealed class MongoAutomationRunLock(
    MongoDbContext context,
    ILogger<MongoAutomationRunLock> logger,
    AutomationLockTimings? timings = null) : IAutomationRunLock
{
    public const string LockId = "automation";

    /// <summary>Durante cuánto tiempo una petición manual aún no recogida cuenta como «Procesando…».</summary>
    private static readonly TimeSpan RequestWindow = TimeSpan.FromMinutes(2);

    private readonly MongoDbContext _context = context;
    private readonly ILogger<MongoAutomationRunLock> _logger = logger;
    private readonly AutomationLockTimings _timings = timings ?? AutomationLockTimings.Default;

    private static FilterDefinitionBuilder<DistributedLockDocument> Filter => Builders<DistributedLockDocument>.Filter;
    private static UpdateDefinitionBuilder<DistributedLockDocument> Update => Builders<DistributedLockDocument>.Update;

    public async Task<IAutomationRunLease?> TryAcquireAsync(CancellationToken ct = default)
    {
        var now = DateTime.UtcNow;
        var owner = $"{Environment.MachineName}:{Environment.ProcessId}:{Guid.NewGuid():N}";

        var free = Filter.And(
            Filter.Eq(l => l.Id, LockId),
            Filter.Or(Filter.Eq(l => l.LockedUntil, null), Filter.Lt(l => l.LockedUntil, now)));

        try
        {
            await _context.Locks.FindOneAndUpdateAsync(
                free,
                Update
                    .Set(l => l.Owner, owner)
                    .Set(l => l.LockedUntil, now.Add(_timings.Lease))
                    .Set(l => l.AcquiredAt, now)
                    .Set(l => l.StopRequested, false)
                    .Set(l => l.RequestedAt, null),
                new FindOneAndUpdateOptions<DistributedLockDocument> { IsUpsert = true },
                ct);
        }
        catch (MongoException ex) when (IsDuplicateKey(ex))
        {
            // El documento existe y el bloqueo está vigente: otra corrida lo tiene.
            return null;
        }

        return new Lease(this, owner);
    }

    public async Task<bool> IsBusyAsync(CancellationToken ct = default)
    {
        var now = DateTime.UtcNow;
        var current = await _context.Locks.Find(l => l.Id == LockId).FirstOrDefaultAsync(ct);
        return current is not null
               && (current.LockedUntil > now || current.RequestedAt > now - RequestWindow);
    }

    public Task MarkRequestedAsync(CancellationToken ct = default) =>
        _context.Locks.UpdateOneAsync(
            l => l.Id == LockId,
            Update.Set(l => l.RequestedAt, DateTime.UtcNow),
            new UpdateOptions { IsUpsert = true },
            ct);

    public async Task<bool> RequestStopAsync(CancellationToken ct = default)
    {
        var result = await _context.Locks.UpdateOneAsync(
            Filter.And(Filter.Eq(l => l.Id, LockId), Filter.Gt(l => l.LockedUntil, DateTime.UtcNow)),
            Update.Set(l => l.StopRequested, true),
            cancellationToken: ct);

        return result.MatchedCount > 0;
    }

    private static bool IsDuplicateKey(MongoException ex) => ex switch
    {
        MongoCommandException command => command.Code == 11000,
        MongoWriteException write => write.WriteError?.Category == ServerErrorCategory.DuplicateKey,
        _ => false
    };

    private sealed class Lease : IAutomationRunLease
    {
        private readonly MongoAutomationRunLock _owner;
        private readonly string _ownerId;
        private readonly CancellationTokenSource _stop = new();
        private readonly CancellationTokenSource _renewal = new();
        private readonly Task _renewLoop;

        public Lease(MongoAutomationRunLock owner, string ownerId)
        {
            _owner = owner;
            _ownerId = ownerId;
            _renewLoop = Task.Run(RenewLoopAsync);
        }

        public CancellationToken StopToken => _stop.Token;

        private FilterDefinition<DistributedLockDocument> Mine =>
            Filter.And(Filter.Eq(l => l.Id, LockId), Filter.Eq(l => l.Owner, _ownerId));

        private async Task RenewLoopAsync()
        {
            while (!_renewal.IsCancellationRequested)
            {
                try
                {
                    await Task.Delay(_owner._timings.Renew, _renewal.Token);
                }
                catch (OperationCanceledException)
                {
                    return;
                }

                try
                {
                    var current = await _owner._context.Locks.FindOneAndUpdateAsync(
                        Mine,
                        Update.Set(l => l.LockedUntil, DateTime.UtcNow.Add(_owner._timings.Lease)),
                        new FindOneAndUpdateOptions<DistributedLockDocument> { ReturnDocument = ReturnDocument.After },
                        _renewal.Token);

                    if (current is null)
                    {
                        _owner._logger.LogWarning("Se perdió el bloqueo de la automatización; se detiene la corrida.");
                        await _stop.CancelAsync();
                        return;
                    }

                    if (current.StopRequested && !_stop.IsCancellationRequested)
                    {
                        _owner._logger.LogInformation("Se pidió detener la corrida de automatización.");
                        await _stop.CancelAsync();
                    }
                }
                catch (OperationCanceledException) when (_renewal.IsCancellationRequested)
                {
                    return;
                }
                catch (Exception ex)
                {
                    // Un corte breve no debe cortar la corrida: la concesión dura más que varias renovaciones.
                    _owner._logger.LogWarning(ex, "No se pudo renovar el bloqueo de la automatización.");
                }
            }
        }

        public async ValueTask DisposeAsync()
        {
            await _renewal.CancelAsync();
            try { await _renewLoop; } catch (OperationCanceledException) { }

            try
            {
                await _owner._context.Locks.UpdateOneAsync(
                    Mine,
                    Update
                        .Set(l => l.Owner, null)
                        .Set(l => l.LockedUntil, null)
                        .Set(l => l.StopRequested, false));
            }
            catch (Exception ex)
            {
                // Si no se puede liberar, caduca solo al terminar la concesión.
                _owner._logger.LogWarning(ex, "No se pudo liberar el bloqueo de la automatización.");
            }

            _renewal.Dispose();
            _stop.Dispose();
        }
    }
}
