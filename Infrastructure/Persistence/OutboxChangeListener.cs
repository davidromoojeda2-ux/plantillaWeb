using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using MongoDB.Driver;

namespace Infrastructure.Persistence;

/// <summary>
/// Despierta al despachador del outbox en cuanto otro proceso (el worker) guarda un evento, con
/// <i>change streams</i>. Si MongoDB no es un conjunto de réplicas (desarrollo local), se retira y el
/// despachador sigue con su sondeo periódico.
/// </summary>
public sealed class OutboxChangeListener(
    MongoDbContext context,
    OutboxSignal signal,
    ILogger<OutboxChangeListener> logger) : BackgroundService
{
    /// <summary>«The $changeStream stage is only supported on replica sets».</summary>
    private const int ChangeStreamsNotSupported = 40573;

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var inserts = new EmptyPipelineDefinition<ChangeStreamDocument<OutboxMessage>>()
            .Match(change => change.OperationType == ChangeStreamOperationType.Insert);

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                using var cursor = await context.Outbox.WatchAsync(inserts, cancellationToken: stoppingToken);
                logger.LogInformation("Outbox vigilado con change streams.");
                await cursor.ForEachAsync(_ => signal.Notify(), stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                return;
            }
            catch (MongoCommandException ex) when (ex.Code == ChangeStreamsNotSupported)
            {
                logger.LogInformation("MongoDB sin réplica: el outbox se revisa por sondeo.");
                return;
            }
            catch (Exception ex)
            {
                logger.LogWarning(ex, "Se cortó la vigilancia del outbox; se reintenta en 30 s.");
                try { await Task.Delay(TimeSpan.FromSeconds(30), stoppingToken); }
                catch (OperationCanceledException) { return; }
            }
        }
    }
}
