using Domain.Solar;

namespace Solar.Tests.Dominio;

/// <summary>Batería y presupuesto del visitante (cambio calculadora-solar-mejoras).</summary>
public class BateriaYPresupuestoTests
{
    private static readonly SolarParameters Parametros = Ejemplos.Parametros();

    private static readonly SolarEstimateRequest ConBateria = Ejemplos.Peticion() with { Panels = 4, Battery = BatteryChoice.With };

    private static SolarProposal Unica(SolarEstimateRequest peticion, SolarParameters? parametros = null) =>
        Assert.Single(SolarEstimator.Estimate(peticion, parametros ?? Parametros));

    private static (SolarProposal Sin, SolarProposal Con) Comparar(SolarEstimateRequest peticion)
    {
        var propuestas = SolarEstimator.Estimate(peticion with { Battery = BatteryChoice.Compare }, Parametros);
        return (propuestas[0], propuestas[1]);
    }

    [Fact]
    public void El_precio_del_visitante_cambia_la_inversion_y_el_cambio_de_bateria_en_proporcion()
    {
        var normal = Unica(ConBateria);
        var barata = Unica(ConBateria with { BatteryCost = 2000m });

        Assert.Equal(normal.Central.Investment - 2000m, barata.Central.Investment);
        // 2.000 € menos al comprarla y 1.500 € menos al cambiarla (el 75 %, como 3.000 de 4.000 €).
        Assert.Equal(normal.Central.NetBenefit + 3500m, barata.Central.NetBenefit, 6);
        Assert.Equal(normal.Central.AnnualSaving, barata.Central.AnnualSaving);
    }

    [Fact]
    public void Mas_capacidad_guarda_mas_energia()
    {
        var pequena = Unica(ConBateria with { BatteryCost = 4000m, BatteryCapacityKwh = 2 });
        var grande = Unica(ConBateria with { BatteryCost = 4000m, BatteryCapacityKwh = 8 });

        Assert.True(grande.Central.SelfConsumptionKwh > pequena.Central.SelfConsumptionKwh);
    }

    [Fact]
    public void Sin_bateria_el_precio_de_la_bateria_no_cuenta() =>
        Assert.Equal(
            Unica(Ejemplos.Peticion() with { Panels = 4 }).Central,
            Unica(Ejemplos.Peticion() with { Panels = 4, BatteryCost = 1000m, BatteryCapacityKwh = 10 }).Central);

    [Fact]
    public void Al_precio_limite_con_y_sin_bateria_ganan_casi_lo_mismo()
    {
        var (sin, con) = Comparar(ConBateria);
        Assert.Null(sin.BatteryBreakEven);
        var limite = con.BatteryBreakEven!.Value;
        Assert.True(limite > 0, "Con estos datos la batería debería tener un precio límite positivo.");
        Assert.Equal(0, limite % 10);

        var (sinAlLimite, conAlLimite) = Comparar(ConBateria with { BatteryCost = limite });
        // Redondear el precio a decenas hacia abajo mueve el beneficio, como mucho, 10 € más su 75 % del cambio.
        Assert.InRange(conAlLimite.Central.NetBenefit - sinAlLimite.Central.NetBenefit, 0m, 17.5m);
    }

    [Fact]
    public void El_aviso_de_que_no_compensa_coincide_con_el_precio_limite()
    {
        var con = Unica(ConBateria);
        Assert.Equal(Parametros.BatteryCost > con.BatteryBreakEven, con.Warnings.Contains(SolarWarning.BatteryNotWorthwhile));
    }

    [Fact]
    public void Si_guardar_energia_pierde_dinero_no_compensa_a_ningun_precio()
    {
        // Pagan más por verter que por comprar: guardar la energía para después solo resta.
        var con = Unica(ConBateria with { EnergyPrice = 0.10m, SurplusPrice = 0.30m });
        Assert.Equal(0m, con.BatteryBreakEven);
    }

    [Fact]
    public void Con_presupuesto_y_bateria_la_comparacion_descuenta_la_bateria()
    {
        var con = Unica(ConBateria with { Quote = 9000m });
        var sinPorSuParte = Unica(Ejemplos.Peticion() with { Panels = 4, Quote = 5000m });

        var esperado = Math.Floor((4000m + (con.Central.NetBenefit - sinPorSuParte.Central.NetBenefit) / 1.75m) / 10) * 10;
        Assert.Equal(Math.Max(0, esperado), con.BatteryBreakEven);
        Assert.Equal(con.Central.NetBenefit < sinPorSuParte.Central.NetBenefit, con.Warnings.Contains(SolarWarning.BatteryNotWorthwhile));
    }

    [Fact]
    public void Si_el_presupuesto_no_cubre_la_bateria_no_se_compara()
    {
        var con = Unica(ConBateria with { Quote = 3500m });

        Assert.Null(con.BatteryBreakEven);
        Assert.DoesNotContain(SolarWarning.BatteryNotWorthwhile, con.Warnings);
    }

    [Fact]
    public void La_referencia_del_presupuesto_va_del_coste_favorable_al_prudente()
    {
        // 4 placas de 0,45 kWp: 1.000 € + 1,8 × 1.000 € = 2.800 €, entre 0,90 y 1,15.
        var referencia = Unica(Ejemplos.Peticion() with { Panels = 4, Quote = 5000m }).QuoteReference!;

        Assert.Equal((2520m, 3220m, 5000m), (referencia.Low, referencia.High, referencia.WithoutBattery));
    }

    [Fact]
    public void La_referencia_suma_la_bateria_y_respeta_su_precio_si_lo_da_el_visitante()
    {
        var supuesta = Unica(ConBateria with { Quote = 9000m }).QuoteReference!;
        var suya = Unica(ConBateria with { Quote = 9000m, BatteryCost = 3000m }).QuoteReference!;

        Assert.Equal((6120m, 7820m, 5000m), (supuesta.Low, supuesta.High, supuesta.WithoutBattery));
        Assert.Equal((5520m, 6220m, 6000m), (suya.Low, suya.High, suya.WithoutBattery));
    }

    [Fact]
    public void Sin_presupuesto_no_hay_referencia() => Assert.Null(Unica(Ejemplos.Peticion()).QuoteReference);
}
