using System.Diagnostics;
using Application;
using Application.Common;
using Application.Solar;
using Domain.Solar;
using Infrastructure;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Xunit.Abstractions;

namespace Solar.Tests.CasoDeUso;

/// <summary>La consulta con los datos y los parámetros reales, resuelta como en la aplicación.</summary>
public class IntegracionTests(ITestOutputHelper salida)
{
    // 15 kW, tejado grande, batería y comparación: la búsqueda más larga.
    private static readonly EstimateSolarSavingsQuery MasCostosa = new()
    {
        Property = PropertyType.House,
        AnnualKwh = 50_000,
        Pattern = ConsumptionPattern.Night,
        LocationId = "sevilla",
        Pitch = RoofPitch.Normal,
        Orientation = RoofOrientation.South,
        Battery = BatteryChoice.Compare
    };

    private static ServiceProvider Servicios() => new ServiceCollection()
        .AddLogging()
        .AddApplication()
        .AddInfrastructure(new ConfigurationBuilder().Build())
        .BuildServiceProvider();

    [Fact]
    public async Task El_contenedor_de_la_aplicacion_resuelve_la_estimacion()
    {
        await using var servicios = Servicios();
        await using var ambito = servicios.CreateAsyncScope();
        var caso = ambito.ServiceProvider.GetRequiredService<IQueryHandler<EstimateSolarSavingsQuery, SolarEstimateDto>>();

        var resultado = await caso.HandleAsync(MasCostosa);

        Assert.Equal([33, 33], resultado.Value.Proposals.Select(p => p.Panels));
        Assert.False(resultado.Value.ParametersReviewed);
    }

    [Fact]
    public async Task La_estimacion_mas_costosa_tarda_menos_de_100_ms()
    {
        await using var servicios = Servicios();
        await using var ambito = servicios.CreateAsyncScope();
        var caso = ambito.ServiceProvider.GetRequiredService<IQueryHandler<EstimateSolarSavingsQuery, SolarEstimateDto>>();

        var primera = Stopwatch.StartNew();
        await caso.HandleAsync(MasCostosa);
        salida.WriteLine($"Primera, con la lectura de los datos: {primera.Elapsed.TotalMilliseconds:F1} ms");

        // Se toma la mejor de varias: mide el cálculo, no la carga de la máquina que ejecuta las pruebas.
        var mejor = Enumerable.Range(0, 10).Min(_ =>
        {
            var reloj = Stopwatch.StartNew();
            caso.HandleAsync(MasCostosa).GetAwaiter().GetResult();
            return reloj.Elapsed.TotalMilliseconds;
        });
        salida.WriteLine($"Siguientes: {mejor:F2} ms");
        Assert.True(mejor < 100, $"Tardó {mejor:F1} ms.");
    }
}
