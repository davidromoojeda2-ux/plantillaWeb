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
    private static SolarScenarioDto Escenario(double? anos, decimal ahorro = 400, decimal beneficio = 0) =>
        new(0, 0, 3000, ahorro, anos, beneficio, anos, null);

    private static SolarScenarioDto ConRetroceso(double primera, int ano, double? definitiva) =>
        Escenario(definitiva) with { FirstPaybackYears = primera, SetbackYear = ano };

    private static string? Cambio(int ano) => ano == 13 ? "el cambio de inversor" : null;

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
    public void Si_un_cambio_de_equipo_retrasa_la_amortizacion_se_explica_empezando_por_el_caso_central()
    {
        Assert.Equal(
            "En el caso central recuperarías la inversión a los 11 años, pero el cambio de inversor del año 13 te vuelve a dejar "
            + "en negativo: la recuperas del todo a los 13,5 años.",
            Normal(SolarTexts.PaybackDelay(ConRetroceso(12, 13, 14), ConRetroceso(11, 13, 13.5), Escenario(7), Cambio)!));
        Assert.Equal(
            "En el caso prudente recuperarías la inversión a los 12,5 años, pero el cambio de inversor del año 13 te vuelve a dejar "
            + "en negativo: ya no la recuperas en 25 años.",
            Normal(SolarTexts.PaybackDelay(ConRetroceso(12.5, 13, null), Escenario(9), Escenario(7), Cambio)!));
        Assert.Contains("un cambio de equipo del año 20", SolarTexts.PaybackDelay(Escenario(9), ConRetroceso(19, 20, 21), Escenario(7), Cambio));
    }

    [Fact]
    public void Sin_retroceso_o_si_al_redondear_no_se_nota_no_hay_explicacion()
    {
        Assert.Null(SolarTexts.PaybackDelay(Escenario(13.5), Escenario(8.5), Escenario(6.5), Cambio));
        Assert.Null(SolarTexts.PaybackDelay(Escenario(13.5), ConRetroceso(13, 13, 13), Escenario(6.5), Cambio));
    }

    [Theory]
    [InlineData(SolarLever.EnergyPrice, 0.16, 8.5, 12d, "Lo que más pesa es el precio de la luz: si baja un 20 % (a 0,16 €/kWh), la amortización pasa de 8,5 a 12 años.")]
    [InlineData(SolarLever.Investment, 3468, 8.5, 10d, "Lo que más pesa es el precio de la instalación: si sube un 20 % (a 3.468 €), la amortización pasa de 8,5 a 10 años.")]
    [InlineData(SolarLever.Production, 2080, 20d, null, "Lo que más pesa es la producción de las placas: si baja un 20 % (a 2.080 kWh al año), ya no recuperas la inversión en 25 años.")]
    [InlineData(SolarLever.SurplusPrice, 0.048, 8.5, 8.5, "Lo que más pesa es el pago por excedentes: si baja un 20 % (a 0,048 €/kWh), lo que ganas a 25 años pasa de 4.680 € a 4.100 €.")]
    public void La_frase_de_lo_que_mas_pesa_dice_cuanto_cambia(SolarLever dato, double valor, double central, double? peor, string esperada) =>
        Assert.Equal(esperada, Normal(SolarTexts.Sensitivity(
            dato, (decimal)valor, Escenario(central, beneficio: 4680), Escenario(peor, beneficio: 4100))));

    [Fact]
    public void El_precio_limite_de_la_bateria_se_compara_con_el_que_cuenta()
    {
        Assert.Equal(
            "A 25 años, la batería compensa si cuesta menos de 3.200 € instalada, IVA incluido; la que hemos supuesto cuesta 4.000 €.",
            Normal(SolarTexts.BatteryBreakEven(3200, 4000, providedByVisitor: false)));
        Assert.EndsWith("la tuya cuesta 2.500 €.", Normal(SolarTexts.BatteryBreakEven(3200, 2500, providedByVisitor: true)));
        Assert.Contains("no compensa a ningún precio", SolarTexts.BatteryBreakEven(0, 4000, providedByVisitor: false));
    }

    [Theory]
    [InlineData(3500, "Está por encima: pide que te detallen qué incluye y compáralo con otro presupuesto.")]
    [InlineData(3000, "Está dentro de lo habitual.")]
    [InlineData(2000, "Está por debajo: comprueba que incluye la estructura, las protecciones, la legalización y el IVA.")]
    public void El_presupuesto_se_valora_frente_a_la_referencia(decimal presupuesto, string veredicto)
    {
        var (precio, referencia, valoracion) = SolarTexts.Quote(presupuesto, 1.8, false, new SolarQuoteReferenceDto(2520, 3220, presupuesto));

        Assert.Equal($"Tu presupuesto: {Normal(SolarTexts.Euros(presupuesto))} por 1,8 kWp ({Normal(SolarTexts.Euros(Math.Round(presupuesto / 1.8m)))}/kWp).", Normal(precio));
        Assert.Equal("Nuestra referencia para esa instalación va de 2.520 € a 3.220 €.", Normal(referencia));
        Assert.Equal(veredicto, valoracion);
    }

    [Fact]
    public void Con_bateria_el_precio_por_kwp_no_la_cuenta()
    {
        var (precio, referencia, _) = SolarTexts.Quote(9000, 1.8, true, new SolarQuoteReferenceDto(6120, 7820, 5000));

        Assert.Equal("Tu presupuesto: 9.000 € por 1,8 kWp (2.778 €/kWp sin contar la batería).", Normal(precio));
        Assert.Contains(", con batería,", referencia);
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
