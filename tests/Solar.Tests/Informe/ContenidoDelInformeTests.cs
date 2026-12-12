using Application.Common;
using Application.Solar;
using Application.Solar.Presentation;
using Domain.Solar;
using Infrastructure.Solar;
using static Solar.Tests.Informe.InformeDePrueba;

namespace Solar.Tests.Informe;

/// <summary>Qué dice el informe, sin dibujarlo (cambio calculadora-solar-pdf).</summary>
public class ContenidoDelInformeTests
{
    private static async Task<SolarReportContent> Contenido(
        EstimateSolarSavingsQuery respuestas, string ahora = "2026-12-10T10:00:00Z", bool firmadas = true)
    {
        var espia = new GeneradorEspia();
        var resultado = await Generar(respuestas, espia, ahora, firmadas, exigeFirma: firmadas);
        Assert.True(resultado.IsSuccess, resultado.Error?.Message);
        return espia.Contenido!;
    }

    [Fact]
    public async Task Lleva_las_mismas_frases_que_la_pagina()
    {
        var contenido = await Contenido(PeorCaso);

        var estimacion = await new EstimateSolarSavingsHandler(
            new EmbeddedSolarProductionCatalog(), new CifrasFijas(new EmbeddedSolarParametersFile().Get()), new Reloj("2026-12-10T10:00:00Z")).HandleAsync(PeorCaso);
        var pagina = SolarEstimateResponse.From(estimacion.Value, PeorCaso);
        Assert.Equivalent(pagina, contenido.Estimate, strict: true);
        Assert.Equal(2, contenido.Estimate.Proposals.Count);
    }

    [Fact]
    public async Task Repite_las_respuestas_del_visitante()
    {
        var contenido = await Contenido(Corriente with { Battery = BatteryChoice.With, Panels = 5, Quote = 7_250.5m, RoofAreaM2 = 20, ShadePercent = 10 });

        Assert.Equal(
            ["Casa", "80 €", "Repartido", "A Coruña", "Inclinado", "Sur", "Con batería", "20 m²", "10 %", "5 placas", "7.250,50 €"],
            contenido.Answers.Select(a => a.Value.Replace(' ', ' ')));
        Assert.Contains("Dato tuyo", contenido.Estimate.Proposals[0].InvestmentNote);
    }

    [Fact]
    public async Task No_inventa_la_orientacion_de_una_cubierta_plana_ni_los_datos_que_faltan()
    {
        var contenido = await Contenido(Corriente with { Pitch = RoofPitch.Flat, Orientation = null, MonthlyBill = null, AnnualKwh = 3_500 });

        Assert.Equal(["Casa", "3.500 kWh", "Repartido", "A Coruña", "Plano o azotea", "Sin batería"],
            contenido.Answers.Select(a => a.Value.Replace(' ', ' ')));
    }

    [Fact]
    public async Task La_fecha_es_la_de_la_peninsula_y_da_nombre_al_archivo()
    {
        var espia = new GeneradorEspia();
        var archivo = (await Generar(Corriente, espia, "2026-12-10T23:30:00Z")).Value;

        Assert.Equal("estimacion-solar-2026-12-11.pdf", archivo.Name);
        Assert.Equal([1, 2, 3], archivo.Content);
        Assert.Equal("11 de diciembre de 2026", espia.Contenido!.IssuedOn);
        Assert.Equal(Direccion, espia.Contenido.CalculatorUrl);
        Assert.Equal(new EmbeddedSolarParametersFile().Get().Version, espia.Contenido.ParametersVersion);
    }

    [Fact]
    public async Task Dice_quien_reviso_las_cifras_o_que_nadie_lo_ha_hecho()
    {
        var firmado = await Contenido(Corriente);
        var sinFirmar = await Contenido(Corriente, firmadas: false);

        Assert.False(firmado.IsPreview);
        Assert.Equal("Cifras revisadas por Persona de prueba el 1 de diciembre de 2026.", firmado.Review);
        Assert.True(sinFirmar.IsPreview);
        Assert.Null(sinFirmar.Review);
    }

    [Fact]
    public async Task Los_supuestos_llevan_su_fuente_y_su_fecha_salvo_los_del_visitante()
    {
        var contenido = await Contenido(Corriente with { EnergyPrice = 0.15m, Battery = BatteryChoice.With });

        Assert.Equal(contenido.Estimate.Assumptions.Select(a => (a.Label, a.Value)), contenido.Assumptions.Select(a => (a.Label, a.Value)));
        var precio = contenido.Assumptions.Single(a => a.Label == "Precio de la energía");
        Assert.Equal(("Dato tuyo", (string?)null), (precio.Source, precio.CheckedOn));
        Assert.All(contenido.Assumptions.Where(a => a != precio), a =>
        {
            Assert.NotEmpty(a.Source);
            Assert.Matches(@"^\d{2}/\d{2}/\d{4}$", a.CheckedOn);
        });
    }

    [Fact]
    public async Task Sin_bateria_no_lista_los_supuestos_de_la_bateria()
    {
        var sin = await Contenido(Corriente);
        var con = await Contenido(Corriente with { Battery = BatteryChoice.With });

        Assert.Equal(con.Assumptions.Count - SolarAssumptionIds.BatteryOnly.Count, sin.Assumptions.Count);
        Assert.DoesNotContain(sin.Assumptions, a => a.Label.Contains("batería", StringComparison.OrdinalIgnoreCase));
        Assert.Contains(con.Assumptions, a => a.Label.Contains("batería", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public async Task Repite_la_bateria_del_visitante_y_su_cambio_proporcional()
    {
        var contenido = await Contenido(Corriente with { Battery = BatteryChoice.With, BatteryCost = 3_500m, BatteryCapacityKwh = 7.5 });

        var respuestas = contenido.Answers.ToDictionary(a => a.Label, a => a.Value.Replace('\u00A0', ' '));
        Assert.Equal("3.500 €", respuestas["Precio de la batería"]);
        Assert.Equal("7,5 kWh", respuestas["Capacidad útil de la batería"]);
        Assert.Contains(contenido.Assumptions, a => a.Source.StartsWith("Proporcional", StringComparison.Ordinal));
        Assert.EndsWith("la tuya cuesta 3.500 €.", contenido.Estimate.Proposals[0].BatteryBreakEven!.Replace('\u00A0', ' '));
    }

    [Fact]
    public async Task Lleva_preguntas_para_el_instalador() =>
        Assert.Equal(5, (await Contenido(Corriente)).InstallerQuestions.Count);

    [Fact]
    public async Task Sin_firma_en_produccion_no_hay_informe()
    {
        var espia = new GeneradorEspia();

        Assert.Equal(ErrorType.NotFound, (await Generar(Corriente, espia, firmadas: false)).Error!.Type);
        Assert.Null(espia.Contenido);
    }

    [Fact]
    public async Task Una_respuesta_invalida_senala_su_campo_y_no_dibuja_nada()
    {
        var espia = new GeneradorEspia();
        var error = (await Generar(Corriente with { MonthlyBill = 5 }, espia)).Error!;

        Assert.Equal(ErrorType.Validation, error.Type);
        Assert.Equal(nameof(EstimateSolarSavingsQuery.MonthlyBill), error.Field);
        Assert.Null(espia.Contenido);
    }
}
