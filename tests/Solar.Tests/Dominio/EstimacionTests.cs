using Domain.Solar;

namespace Solar.Tests.Dominio;

public class EstimacionTests
{
    private static readonly SolarParameters Parametros = Ejemplos.Parametros();

    private static SolarProposal Unica(SolarEstimateRequest peticion) =>
        Assert.Single(SolarEstimator.Estimate(peticion, Parametros));

    [Fact]
    public void El_tamano_elegido_es_el_de_mayor_beneficio()
    {
        var propuesta = Unica(Ejemplos.Peticion());

        // 3.600 kWh / (0,45 kWp × 1.460) permiten hasta 5 placas.
        var beneficios = Enumerable.Range(2, 4)
            .Select(n => Unica(Ejemplos.Peticion() with { Panels = n }))
            .ToDictionary(p => p.Panels, p => p.Central.NetBenefit);
        Assert.Equal(beneficios.MaxBy(b => b.Value).Key, propuesta.Panels);
        Assert.Equal(beneficios[propuesta.Panels], propuesta.Central.NetBenefit);
    }

    [Fact]
    public void La_produccion_no_supera_el_consumo_del_ano()
    {
        var propuesta = Unica(Ejemplos.Peticion());
        Assert.True(propuesta.Central.ProductionKwh <= 3600);
    }

    [Fact]
    public void El_tejado_pequeno_limita_y_avisa()
    {
        var propuesta = Unica(Ejemplos.Peticion() with { AnnualKwh = 12000, RoofAreaM2 = 10.5 });

        Assert.Equal(4, propuesta.Panels);
        Assert.Contains(SolarWarning.RoofLimited, propuesta.Warnings);
    }

    [Fact]
    public void Un_tejado_grande_no_avisa() =>
        Assert.DoesNotContain(SolarWarning.RoofLimited, Unica(Ejemplos.Peticion() with { RoofAreaM2 = 200 }).Warnings);

    [Fact]
    public void Con_consumo_muy_bajo_propone_dos_placas_y_avisa()
    {
        var propuesta = Unica(Ejemplos.Peticion() with { AnnualKwh = 800 });

        Assert.Equal(2, propuesta.Panels);
        Assert.Contains(SolarWarning.LowConsumption, propuesta.Warnings);
    }

    [Fact]
    public void Nunca_supera_los_15_kW() =>
        Assert.Equal(33, Unica(Ejemplos.Peticion() with { AnnualKwh = 50000 }).Panels);

    [Fact]
    public void El_piso_respeta_su_maximo_y_avisa_de_la_aproximacion()
    {
        var propuesta = Unica(Ejemplos.Peticion() with { Property = PropertyType.Flat, AnnualKwh = 9000 });

        Assert.Equal(4, propuesta.Panels);
        Assert.Contains(SolarWarning.SharedInstallation, propuesta.Warnings);
    }

    [Fact]
    public void Respeta_las_placas_del_visitante() =>
        Assert.Equal(8, Unica(Ejemplos.Peticion() with { Panels = 8 }).Panels);

    [Theory]
    [InlineData(BatteryChoice.Without)]
    [InlineData(BatteryChoice.With)]
    public void Los_escenarios_van_de_menos_a_mas_ahorro(BatteryChoice bateria)
    {
        foreach (var consumo in new[] { 600, 2000, 3600, 9000, 40000 })
        {
            var p = Unica(Ejemplos.Peticion() with { AnnualKwh = consumo, Battery = bateria });
            Assert.True(p.Prudent.AnnualSaving <= p.Central.AnnualSaving);
            Assert.True(p.Central.AnnualSaving <= p.Favorable.AnnualSaving);
        }
    }

    [Fact]
    public void El_desglose_mensual_suma_el_ahorro_central()
    {
        var propuesta = Unica(Ejemplos.Peticion());

        Assert.Equal(12, propuesta.Months.Count);
        Assert.Equal(25, propuesta.Years.Count);
        Assert.Equal(propuesta.Central.AnnualSaving, propuesta.Months.Sum(m => m.Saving.Total));
    }

    [Fact]
    public void La_inversion_suma_la_parte_fija_los_kWp_y_la_bateria()
    {
        var sin = Unica(Ejemplos.Peticion() with { Panels = 4 });
        var con = Unica(Ejemplos.Peticion() with { Panels = 4, Battery = BatteryChoice.With });

        Assert.Equal(2800m, sin.Central.Investment);
        Assert.Equal(6800m, con.Central.Investment);
    }

    [Fact]
    public void El_presupuesto_propio_sustituye_a_la_inversion_en_todos_los_escenarios()
    {
        var p = Unica(Ejemplos.Peticion() with { Panels = 4, Quote = 5000m });

        Assert.All(new[] { p.Prudent, p.Central, p.Favorable }, e => Assert.Equal(5000m, e.Investment));
    }

    [Fact]
    public void Comparar_devuelve_dos_propuestas()
    {
        var propuestas = SolarEstimator.Estimate(Ejemplos.Peticion() with { Battery = BatteryChoice.Compare }, Parametros);

        Assert.Equal([false, true], propuestas.Select(p => p.HasBattery));
    }

    [Fact]
    public void Una_bateria_cara_avisa_de_que_no_compensa()
    {
        var caros = Parametros with { BatteryCost = 20000m };
        var baratos = Parametros with { BatteryCost = 100m, BatteryReplacementCost = 100m };
        var peticion = Ejemplos.Peticion() with { Battery = BatteryChoice.With };

        Assert.Contains(SolarWarning.BatteryNotWorthwhile, SolarEstimator.Estimate(peticion, caros)[0].Warnings);
        Assert.DoesNotContain(SolarWarning.BatteryNotWorthwhile, SolarEstimator.Estimate(peticion, baratos)[0].Warnings);
    }

    [Fact]
    public void La_ayuda_va_aparte_y_no_cambia_los_escenarios()
    {
        var sin = Unica(Ejemplos.Peticion() with { Panels = 4 });
        var con = Unica(Ejemplos.Peticion() with { Panels = 4, ClaimsAids = true });

        Assert.Null(sin.Aid);
        Assert.Equal(sin.Central, con.Central);
        Assert.Equal(280m, con.Aid!.Amount);
        Assert.True(con.Aid.PaybackYears < con.Central.PaybackYears);
    }

    [Fact]
    public void Una_ayuda_caducada_no_aparece_y_se_avisa()
    {
        var propuesta = Unica(Ejemplos.Peticion() with { ClaimsAids = true, Date = new DateOnly(2027, 1, 1) });

        Assert.Null(propuesta.Aid);
        Assert.Contains(SolarWarning.NoAidAvailable, propuesta.Warnings);
    }

    [Theory]
    [InlineData(false, PropertyType.Business)]
    [InlineData(true, PropertyType.House)]
    public void Sin_pedir_ayudas_o_con_ayuda_no_hay_aviso_de_ayuda(bool pide, PropertyType inmueble) =>
        Assert.DoesNotContain(
            SolarWarning.NoAidAvailable,
            Unica(Ejemplos.Peticion() with { ClaimsAids = pide, Property = inmueble }).Warnings);

    [Fact]
    public void Para_un_negocio_sin_ayudas_se_avisa() =>
        Assert.Contains(
            SolarWarning.NoAidAvailable,
            Unica(Ejemplos.Peticion() with { ClaimsAids = true, Property = PropertyType.Business }).Warnings);

    [Fact]
    public void Las_sombras_reducen_la_produccion()
    {
        var sinSombra = Unica(Ejemplos.Peticion() with { Panels = 4 });
        var conSombra = Unica(Ejemplos.Peticion() with { Panels = 4, ShadeLoss = 0.25 });

        Assert.Equal(sinSombra.Central.ProductionKwh * 0.75, conSombra.Central.ProductionKwh, 6);
    }
}
