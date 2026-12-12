using Application;
using Infrastructure;
using Infrastructure.BackgroundJobs;
using Infrastructure.Persistence;

namespace Worker;

/// <summary>
/// Proceso de trabajos en segundo plano (ADR-004): automatización con IA y publicación de programados
/// con Hangfire sobre el mismo MongoDB que la web. Se usa con <c>Worker:Mode=External</c> en la web.
/// Guía: <c>docs/operacion/worker.md</c>.
/// </summary>
public static class WorkerProgram
{
    public static async Task<int> Main(string[] args)
    {
        var builder = CreateBuilder(args);
        using var host = builder.Build();
        var logger = host.Services.GetRequiredService<ILoggerFactory>().CreateLogger("Worker");

        // Antes de que Hangfire escriba nada: fuera de producción, nunca la base de producción.
        try
        {
            await host.Services.EnsureDatabaseEnvironmentAsync(builder.Environment.IsProduction(), logger);
        }
        catch (DatabaseEnvironmentGuardException)
        {
            return 1;
        }

        logger.LogInformation("Worker en marcha: colas {Automation} y {Publishing}.", JobQueues.Automation, JobQueues.Publishing);
        await host.RunAsync();
        return 0;
    }

    /// <summary>Servicios del worker. Pública para que las pruebas validen el contenedor completo.</summary>
    public static HostApplicationBuilder CreateBuilder(string[] args, HostApplicationBuilderSettings? settings = null)
    {
        settings ??= new HostApplicationBuilderSettings();
        settings.Args = args;
        var builder = Host.CreateApplicationBuilder(settings);

        builder.Services.AddApplication();
        builder.Services.AddInfrastructure(builder.Configuration);
        builder.Services.AddBackgroundJobs(runJobs: true);
        builder.Services.AddHostedService<AliveFileHeartbeat>();
        builder.Services.Configure<HostOptions>(options =>
            options.BackgroundServiceExceptionBehavior = BackgroundServiceExceptionBehavior.Ignore);

        return builder;
    }
}

/// <summary>
/// Renueva un archivo cada 30 s para la comprobación de salud del contenedor (el worker no expone HTTP).
/// Ruta: <c>Worker:AliveFile</c> o <c>worker-alive</c> en la carpeta temporal (<c>/tmp</c> en Linux).
/// </summary>
public sealed class AliveFileHeartbeat(IConfiguration configuration, ILogger<AliveFileHeartbeat> logger) : BackgroundService
{
    private static readonly TimeSpan Interval = TimeSpan.FromSeconds(30);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var path = configuration["Worker:AliveFile"] ?? Path.Combine(Path.GetTempPath(), "worker-alive");

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await File.WriteAllTextAsync(path, DateTime.UtcNow.ToString("O"), stoppingToken);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                logger.LogWarning(ex, "No se pudo escribir el latido en {Path}.", path);
            }

            try { await Task.Delay(Interval, stoppingToken); }
            catch (OperationCanceledException) { return; }
        }
    }
}
