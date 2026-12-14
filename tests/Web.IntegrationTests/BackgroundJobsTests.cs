using Application;
using Domain.Common;
using Domain.ContentBlocks;
using Domain.ValueObjects;
using Domain.Entities;
using Hangfire;
using Hangfire.Storage;
using Infrastructure;
using Infrastructure.BackgroundJobs;
using Infrastructure.Persistence;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using MongoDB.Driver;
using Web.IntegrationTests.Infraestructura;

namespace Web.IntegrationTests;

/// <summary>Bloqueo de la automatización y trabajos de Hangfire contra un MongoDB real (ADR-004).</summary>
/// <remarks>
/// En la colección del sitio para no ejecutarse en paralelo con ella: Hangfire guarda su proveedor de logs en
/// un estático y cerrar otra web a la vez lo dejaría apuntando a un <c>LoggerFactory</c> desechado.
/// </remarks>
[Collection(SiteCollection.Name)]
public class BackgroundJobsTests : IAsyncLifetime
{
    private static readonly AutomationLockTimings FastTimings = new(TimeSpan.FromSeconds(3), TimeSpan.FromMilliseconds(100));

    private readonly string _databaseName = $"trabajos_{Guid.NewGuid():N}";
    private string _connectionString = string.Empty;
    private MongoDbContext _context = null!;

    public async Task InitializeAsync()
    {
        _connectionString = await MongoServer.GetConnectionStringAsync();
        _context = new MongoDbContext(Options.Create(new MongoDbSettings
        {
            ConnectionString = _connectionString,
            DatabaseName = _databaseName
        }));
    }

    public Task DisposeAsync() => _context.Database.Client.DropDatabaseAsync(_databaseName);

    private MongoAutomationRunLock NewLock() => new(_context, NullLogger<MongoAutomationRunLock>.Instance, FastTimings);

    [Fact]
    public async Task El_bloqueo_es_exclusivo_entre_instancias_y_se_libera()
    {
        var web = NewLock();
        var worker = NewLock();

        var lease = await worker.TryAcquireAsync();
        Assert.NotNull(lease);
        Assert.Null(await web.TryAcquireAsync());
        Assert.True(await web.IsBusyAsync());

        await lease.DisposeAsync();

        Assert.False(await web.IsBusyAsync());
        await using var second = await web.TryAcquireAsync();
        Assert.NotNull(second);
    }

    [Fact]
    public async Task Detener_desde_otra_instancia_cancela_la_corrida()
    {
        var web = NewLock();
        await using var lease = await NewLock().TryAcquireAsync();

        Assert.True(await web.RequestStopAsync());

        await WaitUntilAsync(() => Task.FromResult(lease!.StopToken.IsCancellationRequested));
    }

    [Fact]
    public async Task Detener_sin_corrida_devuelve_false()
    {
        Assert.False(await NewLock().RequestStopAsync());
    }

    [Fact]
    public async Task Un_bloqueo_caducado_de_un_proceso_caido_se_puede_tomar()
    {
        await _context.Locks.InsertOneAsync(new DistributedLockDocument
        {
            Id = MongoAutomationRunLock.LockId,
            Owner = "proceso-caido",
            LockedUntil = DateTime.UtcNow.AddSeconds(-1)
        });

        await using var lease = await NewLock().TryAcquireAsync();

        Assert.NotNull(lease);
    }

    [Fact]
    public async Task La_concesion_se_renueva_mientras_dura_la_corrida()
    {
        var other = NewLock();
        await using var lease = await NewLock().TryAcquireAsync();

        // Más que la concesión (3 s): sin renovación, otro proceso podría tomarlo.
        await Task.Delay(TimeSpan.FromSeconds(4));

        Assert.Null(await other.TryAcquireAsync());
    }

    [Fact]
    public async Task Una_peticion_manual_cuenta_como_ocupado_hasta_que_empieza()
    {
        var runLock = NewLock();

        await runLock.MarkRequestedAsync();
        Assert.True(await runLock.IsBusyAsync());

        await using (await runLock.TryAcquireAsync()) { }

        Assert.False(await runLock.IsBusyAsync());
    }

    [Fact]
    public async Task Hangfire_ejecuta_la_publicacion_de_programados_y_registra_los_recurrentes()
    {
        var article = new Article
        {
            Id = EntityId.New(),
            Title = "Programado para Hangfire",
            Slug = $"programado-{Guid.NewGuid():N}",
            Summary = "Resumen",
            CategoryId = EntityId.New(),
            Author = "Redacción",
            Blocks = [new ContentParagraphBlock { Text = RichText.Create("<p>Texto.</p>", "Texto.") }]
        };
        article.Programar(DateTime.UtcNow.AddSeconds(-30), DateTime.UtcNow.AddMinutes(-5));
        article.ClearDomainEvents();
        await _context.Articles.InsertOneAsync(article);

        using var host = BuildWorkerHost();
        await host.StartAsync();
        try
        {
            host.Services.GetRequiredService<IBackgroundJobClient>()
                .Enqueue<BackgroundJobs>(JobQueues.Publishing, j => j.PublishScheduledArticlesAsync(CancellationToken.None));

            await WaitUntilAsync(async () =>
                (await _context.Articles.Find(a => a.Id == article.Id).FirstAsync()).Status == ArticleStatus.Publicado,
                TimeSpan.FromSeconds(30));

            using var connection = host.Services.GetRequiredService<JobStorage>().GetConnection();
            var recurring = connection.GetRecurringJobs().Select(j => j.Id).ToList();
            Assert.Contains(RecurringJobsRegistrar.PublishScheduledId, recurring);
            Assert.Contains(RecurringJobsRegistrar.ScheduleAutomationId, recurring);

            var collections = await (await _context.Database.ListCollectionNamesAsync()).ToListAsync();
            Assert.Contains(collections, c => c.StartsWith("hangfire.", StringComparison.Ordinal));
        }
        finally
        {
            await host.StopAsync();
        }
    }

    [Fact]
    public void El_contenedor_del_worker_se_valida_completo()
    {
        // Lo mismo que hace el host en Development: resolver cada servicio registrado. Así se detecta un
        // servicio que solo la web registra (IMemoryCache, IWebHostEnvironment…) antes de desplegar.
        var builder = global::Worker.WorkerProgram.CreateBuilder([], new HostApplicationBuilderSettings { EnvironmentName = "Testing" });
        builder.Configuration.AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["MongoDB:ConnectionString"] = _connectionString,
            ["MongoDB:DatabaseName"] = _databaseName
        });
        // Pedir BackgroundJobs configura Hangfire, aunque el host no arranque.
        builder.Services.DevolverLogsDeHangfireAlCerrar();
        builder.ConfigureContainer(new DefaultServiceProviderFactory(new ServiceProviderOptions
        {
            ValidateOnBuild = true,
            ValidateScopes = true
        }));

        using var host = builder.Build();

        using var scope = host.Services.CreateScope();
        Assert.NotNull(scope.ServiceProvider.GetRequiredService<BackgroundJobs>());
    }

    private IHost BuildWorkerHost()
    {
        var builder = Host.CreateApplicationBuilder(new HostApplicationBuilderSettings { EnvironmentName = "Testing" });
        builder.Configuration.AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["MongoDB:ConnectionString"] = _connectionString,
            ["MongoDB:DatabaseName"] = _databaseName,
            ["Storage:Provider"] = "Local"
        });
        builder.Services.AddApplication();
        builder.Services.AddInfrastructure(builder.Configuration);
        builder.Services.AddBackgroundJobs(runJobs: true);
        builder.Services.DevolverLogsDeHangfireAlCerrar();
        return builder.Build();
    }

    private static async Task WaitUntilAsync(Func<Task<bool>> condition, TimeSpan? timeout = null)
    {
        var deadline = DateTime.UtcNow.Add(timeout ?? TimeSpan.FromSeconds(5));
        while (!await condition())
        {
            Assert.True(DateTime.UtcNow < deadline, "La condición no se cumplió a tiempo.");
            await Task.Delay(50);
        }
    }
}
