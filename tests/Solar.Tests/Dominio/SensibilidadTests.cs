using Domain.Solar;

namespace Solar.Tests.Dominio;

/// <summary>Qué dato pesa más en el resultado (cambio calculadora-solar-mejoras).</summary>
public class SensibilidadTests
{
    private static readonly SolarParameters Parametros = Ejemplos.Parametros();

    private static SolarProposal Unica(SolarEstimateRequest peticion) =>
        Assert.Single(SolarEstimator.Estimate(peticion, Parametros));

    [Theory]
    [InlineData(BatteryChoice.Without)]
    [InlineData(BatteryChoice.With)]
    public void Cada_dato_tiene_un_caso_peor_y_uno_mejor_alrededor_del_central(BatteryChoice bateria)
    {
        var propuesta = Unica(Ejemplos.Peticion() with { Battery = bateria });

        Assert.Equal(
            [SolarLever.EnergyPrice, SolarLever.Production, SolarLever.Investment, SolarLever.SurplusPrice],
            propuesta.Sensitivity.Select(s => s.Lever).Order());
        Assert.All(propuesta.Sensitivity, s =>
        {
            Assert.True(s.Worse.NetBenefit <= propuesta.Central.NetBenefit, $"{s.Lever}: el peor gana más que el central.");
            Assert.True(propuesta.Central.NetBenefit <= s.Better.NetBenefit, $"{s.Lever}: el mejor gana menos que el central.");
        });
    }

    [Fact]
    public void Van_de_mayor_a_menor_efecto()
    {
        var efectos = Unica(Ejemplos.Peticion()).Sensitivity.Select(s => s.Better.NetBenefit - s.Worse.NetBenefit).ToList();

        Assert.Equal(efectos.OrderDescending(), efectos);
    }

    [Fact]
    public void El_precio_de_la_luz_cambia_solo_la_energia_y_con_las_mismas_placas()
    {
        var propuesta = Unica(Ejemplos.Peticion());
        var luz = propuesta.Sensitivity.Single(s => s.Lever == SolarLever.EnergyPrice);

        var masBarata = Unica(Ejemplos.Peticion() with { Panels = propuesta.Panels, EnergyPrice = 0.16m });
        var masCara = Unica(Ejemplos.Peticion() with { Panels = propuesta.Panels, EnergyPrice = 0.24m });
        Assert.Equal(masBarata.Central, luz.Worse);
        Assert.Equal(masCara.Central, luz.Better);
    }

    [Fact]
    public void La_produccion_y_el_coste_cambian_un_20_por_ciento()
    {
        var propuesta = Unica(Ejemplos.Peticion());
        var produccion = propuesta.Sensitivity.Single(s => s.Lever == SolarLever.Production);
        var coste = propuesta.Sensitivity.Single(s => s.Lever == SolarLever.Investment);

        Assert.Equal(propuesta.Central.ProductionKwh * 0.8, produccion.Worse.ProductionKwh, 6);
        Assert.Equal(propuesta.Central.ProductionKwh * 1.2, produccion.Better.ProductionKwh, 6);
        Assert.Equal(propuesta.Central.Investment * 1.2m, coste.Worse.Investment);
        Assert.Equal(propuesta.Central.Investment * 0.8m, coste.Better.Investment);
    }

    [Fact]
    public void Con_presupuesto_el_coste_no_se_mueve()
    {
        var propuesta = Unica(Ejemplos.Peticion() with { Panels = 4, Quote = 5000m });

        Assert.DoesNotContain(propuesta.Sensitivity, s => s.Lever == SolarLever.Investment);
        Assert.Equal(3, propuesta.Sensitivity.Count);
    }
}
