using Application.Security;
using Microsoft.Extensions.Configuration;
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
        await services.EnsureDatabaseEnvironmentAsync(isProduction, logger);

        using var scope = services.CreateScope();
        var ctx = scope.ServiceProvider.GetRequiredService<MongoDbContext>();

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

        var configuration = scope.ServiceProvider.GetRequiredService<IConfiguration>();
        await AdminUsersSetup.EnsureAsync(
            ctx, scope.ServiceProvider.GetRequiredService<IPasswordHasher>(),
            configuration[AdminUsersSetup.InitialPasswordKey], isProduction, logger);

        await AuthorsSetup.EnsureAsync(ctx, logger);

        // El correo de la configuración solo es el valor inicial; después se edita en el admin.
        var contactEmail = configuration["Site:ContactEmail"];
        var createdPages = await FixedPagesSeed.EnsureAsync(ctx, contactEmail);
        if (createdPages > 0)
            logger.LogInformation("Páginas fijas creadas: {Count}.", createdPages);
    }

    /// <summary>
    /// Solo el guardián de entorno: fuera de producción, la base no puede ser la de producción. Lo usa el
    /// worker, que no crea índices ni siembra datos (lo hace la web). Si detiene el arranque, registra el
    /// motivo como crítico y relanza <see cref="DatabaseEnvironmentGuardException"/>.
    /// </summary>
    public static async Task EnsureDatabaseEnvironmentAsync(this IServiceProvider services, bool isProduction, ILogger logger)
    {
        var ctx = services.GetRequiredService<MongoDbContext>();
        var mongoSettings = services.GetRequiredService<IOptions<MongoDbSettings>>().Value;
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
    }
}
