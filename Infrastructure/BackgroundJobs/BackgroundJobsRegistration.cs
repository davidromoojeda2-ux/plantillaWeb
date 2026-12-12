using Application.Automation;
using Hangfire;
using Hangfire.Mongo;
using Hangfire.Mongo.Migration.Strategies;
using Hangfire.Mongo.Migration.Strategies.Backup;
using Infrastructure.Persistence;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace Infrastructure.BackgroundJobs;

/// <summary>Dónde se ejecutan los trabajos en segundo plano (<c>Worker:Mode</c>, ADR-004).</summary>
public enum WorkerMode
{
    /// <summary>La web ejecuta los trabajos, como antes de la fase 5. Valor por defecto y vuelta atrás.</summary>
    InProcess,

    /// <summary>Los ejecuta el proceso <c>Worker</c>; la web solo los encola.</summary>
    External
}

public static class BackgroundJobsRegistration
{
    public const string ConfigurationKey = "Worker:Mode";

    /// <summary>
    /// Registra Hangfire sobre el MongoDB de la aplicación y la cola de trabajos. Con <paramref name="runJobs"/>
    /// añade además los servidores (colas <c>automation</c> y <c>publishing</c>) y los trabajos recurrentes.
    /// El almacenamiento escribe en la base al crearse: el proceso debe pasar antes el guardián de entorno.
    /// </summary>
    public static IServiceCollection AddBackgroundJobs(this IServiceCollection services, bool runJobs)
    {
        // Almacenamiento propio de cada contenedor de servicios (no el estático de Hangfire), para que
        // dos procesos o dos hosts de prueba en el mismo proceso no compartan base por error.
        // Hangfire registra JobStorage con TryAdd: este registro manda.
        services.AddSingleton<JobStorage>(sp =>
        {
            var database = sp.GetRequiredService<MongoDbContext>().Database;
            return new MongoStorage(database.Client, database.DatabaseNamespace.DatabaseName, new MongoStorageOptions
            {
                Prefix = "hangfire",
                // Sondeo: funciona en MongoDB sin réplica (desarrollo) y en Atlas.
                CheckQueuedJobsStrategy = CheckQueuedJobsStrategy.Poll,
                QueuePollInterval = TimeSpan.FromSeconds(5),
                MigrationOptions = new MongoMigrationOptions
                {
                    MigrationStrategy = new MigrateMongoMigrationStrategy(),
                    BackupStrategy = new CollectionMongoBackupStrategy()
                }
            });
        });

        services.AddHangfire(config => config
            .SetDataCompatibilityLevel(CompatibilityLevel.Version_180)
            .UseSimpleAssemblyNameTypeSerializer()
            .UseRecommendedSerializerSettings());

        services.AddTransient<BackgroundJobs>();
        services.AddScoped<IBackgroundJobQueue, HangfireBackgroundJobQueue>();

        if (!runJobs) return services;

        // Un hilo por cola: una corrida larga no retrasa la publicación de programados.
        services.AddHangfireServer(options =>
        {
            options.ServerName = $"{Environment.MachineName}-{JobQueues.Automation}";
            options.Queues = [JobQueues.Automation];
            options.WorkerCount = 1;
        });
        services.AddHangfireServer(options =>
        {
            options.ServerName = $"{Environment.MachineName}-{JobQueues.Publishing}";
            options.Queues = [JobQueues.Publishing, "default"];
            options.WorkerCount = 1;
        });
        services.AddHostedService<RecurringJobsRegistrar>();

        return services;
    }
}

/// <summary>Da de alta (o actualiza) los trabajos recurrentes al arrancar el proceso que los ejecuta.</summary>
public sealed class RecurringJobsRegistrar(IRecurringJobManager recurring) : IHostedService
{
    public const string PublishScheduledId = "publicar-programados";
    public const string ScheduleAutomationId = "comprobar-automatizacion";

    public Task StartAsync(CancellationToken cancellationToken)
    {
        recurring.AddOrUpdate<BackgroundJobs>(
            PublishScheduledId, JobQueues.Publishing,
            j => j.PublishScheduledArticlesAsync(CancellationToken.None), Cron.Minutely());

        recurring.AddOrUpdate<BackgroundJobs>(
            ScheduleAutomationId, JobQueues.Publishing,
            j => j.ScheduleDueAutomationRunAsync(CancellationToken.None), Cron.Minutely());

        return Task.CompletedTask;
    }

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;
}
