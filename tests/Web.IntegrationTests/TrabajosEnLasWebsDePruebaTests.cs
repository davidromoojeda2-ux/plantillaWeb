using Hangfire;
using Infrastructure.BackgroundJobs;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Web.IntegrationTests.Infraestructura;

namespace Web.IntegrationTests;

/// <summary>
/// Las webs de prueba solo encolan los trabajos (<c>Worker:Mode=External</c>). Si los ejecutaran, la automatización
/// llamaría a los proveedores externos de IA y búsqueda, y los trabajos recurrentes correrían cada minuto contra la
/// base de las pruebas.
/// </summary>
[Collection(SiteCollection.Name)]
public sealed class TrabajosEnLasWebsDePruebaTests(SiteFactory factory)
{
    [Fact]
    public void La_web_compartida_no_arranca_servidores_de_Hangfire() =>
        AssertSinServidoresDeHangfire(factory.Services);

    [Fact]
    public async Task Una_web_extra_tampoco()
    {
        await using var otraWeb = factory.WithWebHostBuilder(_ => { });

        AssertSinServidoresDeHangfire(otraWeb.Services);
    }

    private static void AssertSinServidoresDeHangfire(IServiceProvider services) =>
        Assert.DoesNotContain(services.GetServices<IHostedService>(),
            servicio => servicio is BackgroundJobServerHostedService or RecurringJobsRegistrar);
}
