using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Infrastructure.Persistence;

/// <summary>Preparación de MongoDB al arrancar un proceso que use la base de datos.</summary>
public static class DatabaseInitialization
{
    /// <summary>
    /// Ejecuta, en este orden: guardián de entorno (antes de escribir nada), índices, migración de
    /// páginas informativas legadas y datos semilla. Si el guardián detiene el arranque, registra el
    /// motivo como crítico y relanza <see cref="DatabaseEnvironmentGuardException"/>.
    /// </summary>
    public static async Task InitializeDatabaseAsync(this IServiceProvider services, bool isProduction, ILogger logger)
    {
        using var scope = services.CreateScope();
        var ctx = scope.ServiceProvider.GetRequiredService<MongoDbContext>();

        // Antes de escribir nada: fuera de producción, la base no puede ser la de producción.
        var mongoSettings = scope.ServiceProvider.GetRequiredService<IOptions<MongoDbSettings>>().Value;
        try
        {
            var environmentStatus = await DatabaseEnvironmentGuard.EnsureAsync(
                ctx.Database, isProduction, mongoSettings.ClaimAsDevelopment);
            logger.LogInformation("{DatabaseEnvironment}", environmentStatus);
        }
        catch (DatabaseEnvironmentGuardException ex)
        {
            logger.LogCritical("{Reason}", ex.Message);
            throw;
        }

        await MongoDbIndexer.EnsureIndexesAsync(ctx);

        // Migración idempotente: páginas informativas con el campo legado "Content" (HTML) → "Blocks"
        var migratedPages = await MongoDbIndexer.MigrateLegacyPageContentAsync(ctx);
        if (migratedPages > 0)
        {
            logger.LogInformation(
                "Migración de páginas informativas: {Count} documento(s) convertidos del campo legado 'Content' a bloques estructurados.",
                migratedPages);
        }

        await MongoDbIndexer.EnsureSeedDataAsync(ctx);
    }
}
