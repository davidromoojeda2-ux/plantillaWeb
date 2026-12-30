using Hangfire;
using Hangfire.Logging;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Web.IntegrationTests.Infraestructura;

namespace Web.IntegrationTests;

/// <summary>
/// Hangfire guarda su proveedor de logs en un estático, y cada host que lo configura pone el suyo. Cerrar un host de
/// pruebas no puede dejarlo apuntando a un <c>LoggerFactory</c> liberado: lo siguiente que registrara Hangfire en el
/// host compartido fallaría con <see cref="ObjectDisposedException"/>, según el orden de las pruebas.
/// </summary>
[Collection(SiteCollection.Name)]
public sealed class LogsDeHangfireTests(SiteFactory factory)
{
    [Fact]
    public async Task Al_cerrar_otra_web_Hangfire_vuelve_a_los_logs_de_la_que_sigue_abierta()
    {
        var registros = new LogRecorder();
        await using var abierta = factory.WithWebHostBuilder(b => b.ConfigureTestServices(s =>
            s.AddLogging(l => l.AddProvider(registros).AddFilter<LogRecorder>((_, _) => true))));
        _ = abierta.Services;

        // Al arrancar, la otra web configura Hangfire y le deja su proveedor de logs.
        await using (var otraWeb = factory.WithWebHostBuilder(_ => { }))
            _ = otraWeb.Services;

        LogProvider.GetLogger(nameof(LogsDeHangfireTests)).Info("Hangfire sigue registrando");
        Assert.Contains(registros.Lines, l => l.Contains("Hangfire sigue registrando"));
    }

    [Fact]
    public void Cerrar_un_worker_sin_arrancarlo_no_deja_a_Hangfire_con_sus_logs_liberados()
    {
        _ = factory.Services;

        // Como en BackgroundJobsTests: basta con pedir un servicio de Hangfire, sin arrancar el host.
        var builder = Host.CreateApplicationBuilder(new HostApplicationBuilderSettings { EnvironmentName = "Testing" });
        builder.Services.AddHangfire(_ => { });
        builder.Services.DevolverLogsDeHangfireAlCerrar();
        using (var worker = builder.Build())
            worker.Services.GetRequiredService<IGlobalConfiguration>();

        AssertHangfirePuedeRegistrar();
    }

    // Lo que hace Hangfire al crear sus objetos, por ejemplo el cliente de trabajos que piden las pantallas de automatización.
    private static void AssertHangfirePuedeRegistrar() =>
        Assert.Null(Record.Exception(() => LogProvider.GetLogger(nameof(LogsDeHangfireTests))));
}
