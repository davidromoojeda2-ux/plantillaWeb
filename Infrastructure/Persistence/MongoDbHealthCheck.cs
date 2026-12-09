using Microsoft.Extensions.Diagnostics.HealthChecks;
using MongoDB.Bson;

namespace Infrastructure.Persistence;

/// <summary>
/// Comprueba que MongoDB responde a un <c>ping</c>. La respuesta HTTP solo muestra el estado;
/// la excepción queda en el registro, nunca en el cuerpo.
/// </summary>
public sealed class MongoDbHealthCheck(MongoDbContext context) : IHealthCheck
{
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(3);

    public async Task<HealthCheckResult> CheckHealthAsync(
        HealthCheckContext healthContext,
        CancellationToken cancellationToken = default)
    {
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(Timeout);

        try
        {
            await context.Database.RunCommandAsync<BsonDocument>(
                new BsonDocument("ping", 1),
                cancellationToken: timeout.Token);

            return HealthCheckResult.Healthy();
        }
        catch (Exception ex)
        {
            return new HealthCheckResult(healthContext.Registration.FailureStatus, "MongoDB no responde.", ex);
        }
    }
}
