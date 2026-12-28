using Application.Security;
using Infrastructure.BackgroundJobs;
using Infrastructure.Persistence;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.OutputCaching;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using paginaWeb.PublicSite;

namespace Web.IntegrationTests.Infraestructura;

/// <summary>
/// Arranca la aplicación completa contra un MongoDB efímero con datos de prueba fijos.
/// Entorno <c>Testing</c>: no se cargan secretos de usuario ni se toca ninguna base real.
/// </summary>
public sealed class SiteFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    public const string BaseUrl = "https://unautonomo.com";
    private const string DatabaseName = "portal_noticias_pruebas";

    private string _connectionString = string.Empty;

    public async Task InitializeAsync()
    {
        _connectionString = await MongoServer.GetConnectionStringAsync();
        await TestData.SeedAsync(CreateContext());
    }

    /// <summary>
    /// Devuelve las lecturas de los artículos a sus valores sembrados y vacía la caché de salida,
    /// que podría tener páginas pintadas con las lecturas de otra prueba.
    /// </summary>
    public async Task ResetViewCountsAsync()
    {
        await TestData.ResetViewCountsAsync(CreateContext());
        await ClearOutputCacheAsync();
    }

    /// <summary>Vacía todas las páginas públicas de la caché de salida.</summary>
    public Task ClearOutputCacheAsync() =>
        Services.GetRequiredService<IOutputCacheStore>().EvictByTagAsync(PublicOutputCache.TagPublico, default).AsTask();

    public HttpClient CreatePublicClient(bool followRedirects = true) =>
        CreateClient(new WebApplicationFactoryClientOptions
        {
            BaseAddress = new Uri(BaseUrl),
            AllowAutoRedirect = followRedirects
        });

    /// <summary>Ámbito que actúa como el sistema, igual que un trabajo en segundo plano.</summary>
    public IServiceScope CreateSystemScope()
    {
        var scope = Services.CreateScope();
        scope.ServiceProvider.GetRequiredService<SystemExecution>().Enter();
        return scope;
    }

    private MongoDbContext CreateContext() =>
        new(Options.Create(new MongoDbSettings
        {
            ConnectionString = _connectionString,
            DatabaseName = DatabaseName
        }));

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");

        // Sin servidores de Hangfire: la automatización llamaría a proveedores externos de IA y búsqueda.
        // Program.cs lee el modo antes de Build() y a esa altura solo ve lo que llega con UseSetting: lo que se añade
        // con ConfigureAppConfiguration no aparece hasta que se construye el host.
        builder.UseSetting(BackgroundJobsRegistration.ConfigurationKey, nameof(WorkerMode.External));

        builder.ConfigureAppConfiguration((_, configuration) =>
            configuration.AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["MongoDB:ConnectionString"] = _connectionString,
                ["MongoDB:DatabaseName"] = DatabaseName,
                // Los datos de prueba se siembran antes de arrancar: la base tiene datos sin marca.
                ["MongoDB:ClaimAsDevelopment"] = "true",
                ["Site:BaseUrl"] = BaseUrl,
                ["Storage:Provider"] = "Local",
                // Las pruebas entran muchas veces desde la misma dirección.
                ["Admin:LoginAttemptsPerMinute"] = "1000",
            }));

        // También en los hosts extra de WithWebHostBuilder, que heredan esta configuración: al cerrarse uno, Hangfire
        // no se queda con sus logs liberados (ver LogsDeHangfire).
        builder.ConfigureTestServices(services => services.DevolverLogsDeHangfireAlCerrar());
    }

    async Task IAsyncLifetime.DisposeAsync() => await DisposeAsync();
}

[CollectionDefinition(Name)]
public sealed class SiteCollection : ICollectionFixture<SiteFactory>
{
    public const string Name = "Sitio público";
}
