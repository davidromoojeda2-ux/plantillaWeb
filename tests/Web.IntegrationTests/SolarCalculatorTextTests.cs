using Application.Solar;
using Application.Solar.Presentation;
using Domain.Solar;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Hosting.Internal;
using Microsoft.Extensions.Options;
using paginaWeb.Models.Calculadora;
using paginaWeb.PublicSite;

namespace Web.IntegrationTests;

/// <summary>Frases del resultado y configuración de la calculadora. No necesitan la aplicación en marcha.</summary>
public sealed class SolarCalculatorTextTests
{
    private static SolarScenarioDto Escenario(double? anos, decimal ahorro = 400) => new(0, 0, 3000, ahorro, anos, 0);

    private static string Normal(string texto) => texto.Replace(' ', ' ');

    [Theory]
    [InlineData(13.5, 8.5, 6.5, "De 6,5 a 13,5 años", "Caso central: 8,5 años")]
    [InlineData(8d, 8d, 8d, "8 años", "Caso central: 8 años")]
    [InlineData(null, 18d, 10d, "Desde 10 años", "Caso central: 18 años. En el peor caso no se recupera en 25 años.")]
    [InlineData(null, null, 20d, "Solo en el mejor caso", "En ese caso tardaría 20 años. En los demás no se recupera en 25 años.")]
    [InlineData(null, null, null, "No se recupera", "En 25 años, el ahorro no paga la instalación.")]
    public void La_amortizacion_se_cuenta_sin_inventar_anos(double? prudente, double? central, double? favorable, string titular, string nota)
    {
        var (headline, note) = SolarTexts.Payback(Escenario(prudente), Escenario(central), Escenario(favorable));
        Assert.Equal((titular, nota), (Normal(headline), Normal(note)));
    }

    [Fact]
    public void El_ahorro_va_en_rango_de_menor_a_mayor()
    {
        Assert.Equal("De 330 € a 460 €", Normal(SolarTexts.Range(330, 460)));
        Assert.Equal("400 €", Normal(SolarTexts.Range(400, 400)));
        Assert.Equal("De 1.230 € a 2.890 €", Normal(SolarTexts.Range(1230, 2890)));
    }

    [Fact]
    public void Todos_los_avisos_del_motor_tienen_su_frase()
    {
        var frases = Enum.GetValues<SolarWarning>().Select(SolarTexts.Warning).ToList();
        Assert.All(frases, f => Assert.EndsWith(".", f));
        Assert.Equal(frases.Count, frases.Distinct().Count());
    }

    [Theory]
    [InlineData("€/kWh", 0.2, "0,20 €/kWh")]
    [InlineData("€", 4000, "4.000 €")]
    [InlineData("%", 90, "90 %")]
    [InlineData("% al año", 0.5, "0,5 % al año")]
    [InlineData("año", 13, "año 13")]
    public void Los_supuestos_se_leen_bien(string unidad, double valor, string esperado) =>
        Assert.Equal(esperado, Normal(SolarTexts.AssumptionValue((decimal)valor, unidad)));

    [Theory]
    [InlineData("Production", true)]
    [InlineData("Development", false)]
    public void En_produccion_la_firma_se_exige_aunque_la_configuracion_diga_lo_contrario(string entorno, bool exigida)
    {
        var configuracion = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?> { ["SolarCalculator:RequireReview"] = "false" }).Build();
        var opciones = new ServiceCollection()
            .AddSolarCalculator(configuracion, new HostingEnvironment { EnvironmentName = entorno })
            .BuildServiceProvider().GetRequiredService<IOptions<SolarCalculatorOptions>>().Value;

        Assert.Equal(exigida, opciones.RequireReview);
    }
}
