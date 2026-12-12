using Application;
using Application.Common;
using Application.Solar;
using Domain.Solar;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace Solar.Tests.CasoDeUso;

public class EstimarAhorroTests
{
    private static readonly EstimateSolarSavingsQuery Respuestas = new()
    {
        Property = PropertyType.House,
        MonthlyBill = 80m,
        Pattern = ConsumptionPattern.Spread,
        LocationId = "madrid",
        Pitch = RoofPitch.Normal,
        Orientation = RoofOrientation.South,
        Battery = BatteryChoice.Without
    };

    private static Task<Result<SolarEstimateDto>> Estimar(
        EstimateSolarSavingsQuery respuestas, string ahora = "2026-12-10T10:00:00Z", SolarParameterSet? parametros = null) =>
        new EstimateSolarSavingsHandler(new CatalogoDePrueba(), new ParametrosDePrueba(parametros), new Reloj(ahora))
            .HandleAsync(respuestas);

    private static async Task<SolarEstimateDto> Valida(EstimateSolarSavingsQuery respuestas) => (await Estimar(respuestas)).Value;

    [Fact]
    public async Task La_factura_se_convierte_con_la_potencia_por_defecto() =>
        Assert.Equal(3600, (await Valida(Respuestas)).AnnualKwh);

    [Fact]
    public async Task Una_factura_que_no_cubre_la_parte_fija_es_un_error_del_campo()
    {
        var resultado = await Estimar(Respuestas with { MonthlyBill = 20m });

        Assert.Equal(ErrorType.Validation, resultado.Error!.Type);
        Assert.Equal(nameof(EstimateSolarSavingsQuery.MonthlyBill), resultado.Error.Field);
    }

    public static TheoryData<string, EstimateSolarSavingsQuery> RespuestasInvalidas() => new()
    {
        { nameof(EstimateSolarSavingsQuery.AnnualKwh), Respuestas with { AnnualKwh = 3000 } },
        { nameof(EstimateSolarSavingsQuery.MonthlyBill), Respuestas with { MonthlyBill = null } },
        { nameof(EstimateSolarSavingsQuery.MonthlyBill), Respuestas with { MonthlyBill = 100000m } },
        { nameof(EstimateSolarSavingsQuery.AnnualKwh), Respuestas with { MonthlyBill = null, AnnualKwh = 100 } },
        { nameof(EstimateSolarSavingsQuery.AnnualKwh), Respuestas with { MonthlyBill = null, AnnualKwh = double.NaN } },
        { nameof(EstimateSolarSavingsQuery.LocationId), Respuestas with { LocationId = "atlantida" } },
        { nameof(EstimateSolarSavingsQuery.Orientation), Respuestas with { Orientation = null } },
        { nameof(EstimateSolarSavingsQuery.Property), Respuestas with { Property = (PropertyType)99 } },
        { nameof(EstimateSolarSavingsQuery.Pattern), Respuestas with { Pattern = (ConsumptionPattern)99 } },
        { nameof(EstimateSolarSavingsQuery.Pitch), Respuestas with { Pitch = (RoofPitch)99 } },
        { nameof(EstimateSolarSavingsQuery.Orientation), Respuestas with { Orientation = (RoofOrientation)99 } },
        { nameof(EstimateSolarSavingsQuery.Battery), Respuestas with { Battery = (BatteryChoice)99 } },
        { nameof(EstimateSolarSavingsQuery.ContractedKw), Respuestas with { ContractedKw = 20m } },
        { nameof(EstimateSolarSavingsQuery.EnergyPrice), Respuestas with { EnergyPrice = 0m } },
        { nameof(EstimateSolarSavingsQuery.SurplusPrice), Respuestas with { SurplusPrice = -0.01m } },
        { nameof(EstimateSolarSavingsQuery.ShadePercent), Respuestas with { ShadePercent = 80 } },
        { nameof(EstimateSolarSavingsQuery.RoofAreaM2), Respuestas with { RoofAreaM2 = 4 } },
        { nameof(EstimateSolarSavingsQuery.Panels), Respuestas with { Panels = 1 } },
        { nameof(EstimateSolarSavingsQuery.Panels), Respuestas with { Panels = 34 } },
        { nameof(EstimateSolarSavingsQuery.Panels), Respuestas with { Panels = 8, RoofAreaM2 = 10 } },
        { nameof(EstimateSolarSavingsQuery.Panels), Respuestas with { Property = PropertyType.Flat, Panels = 5 } },
        { nameof(EstimateSolarSavingsQuery.Panels), Respuestas with { Quote = 6000m } },
        { nameof(EstimateSolarSavingsQuery.Quote), Respuestas with { Quote = 6000m, Panels = 6, Battery = BatteryChoice.Compare } },
        { nameof(EstimateSolarSavingsQuery.Quote), Respuestas with { Quote = 10m, Panels = 6 } },
        { nameof(EstimateSolarSavingsQuery.BatteryCost), ConBateria with { BatteryCost = 100m } },
        { nameof(EstimateSolarSavingsQuery.BatteryCost), ConBateria with { BatteryCapacityKwh = 10 } },
        { nameof(EstimateSolarSavingsQuery.BatteryCapacityKwh), ConBateria with { BatteryCost = 3000m, BatteryCapacityKwh = 50 } },
        { nameof(EstimateSolarSavingsQuery.BatteryCapacityKwh), ConBateria with { BatteryCost = 3000m, BatteryCapacityKwh = double.NaN } },
        { nameof(EstimateSolarSavingsQuery.BatteryCost), ConBateria with { Quote = 6000m, Panels = 6, BatteryCost = 6000m } },
    };

    private static readonly EstimateSolarSavingsQuery ConBateria = Respuestas with { Battery = BatteryChoice.With };

    [Theory]
    [MemberData(nameof(RespuestasInvalidas))]
    public async Task Las_respuestas_invalidas_indican_su_campo(string campo, EstimateSolarSavingsQuery respuestas)
    {
        var resultado = await Estimar(respuestas);

        Assert.Equal(ErrorType.Validation, resultado.Error?.Type);
        Assert.Equal(campo, resultado.Error!.Field);
    }

    [Fact]
    public async Task La_cubierta_plana_no_necesita_orientacion() =>
        Assert.True((await Estimar(Respuestas with { Pitch = RoofPitch.Flat, Orientation = null })).IsSuccess);

    [Theory]
    [InlineData(481.55, 7.29, 480, 7.5)]
    [InlineData(485, 7.25, 490, 7.5)]
    [InlineData(484.99, 7.24, 480, 7)]
    public void Redondeo_a_decenas_y_medios_anos(decimal ahorro, double anos, decimal ahorroVisible, double anosVisibles)
    {
        Assert.Equal(ahorroVisible, SolarRounding.Saving(ahorro));
        Assert.Equal(anosVisibles, SolarRounding.Years(anos));
    }

    [Fact]
    public void Sin_recuperacion_el_redondeo_no_inventa_anos() => Assert.Null(SolarRounding.Years(null));

    [Fact]
    public async Task El_resultado_va_redondeado_y_coincide_con_el_motor()
    {
        var resultado = await Valida(Respuestas);
        var motor = SolarEstimator.Estimate(Ejemplos.Peticion(), Ejemplos.Parametros())[0];

        var propuesta = Assert.Single(resultado.Proposals);
        Assert.Equal(motor.Panels, propuesta.Panels);
        Assert.Equal(SolarRounding.Saving(motor.Central.AnnualSaving), propuesta.Central.AnnualSaving);
        Assert.Equal(SolarRounding.Years(motor.Central.PaybackYears), propuesta.Central.PaybackYears);
    }

    [Fact]
    public async Task La_ayuda_caduca_con_el_dia_peninsular()
    {
        var conAyuda = Respuestas with { MeetsAidRequirements = true };

        // 22:30 UTC del 31 de diciembre todavía es día 31 en Madrid; 23:30 UTC ya es 1 de enero.
        Assert.NotNull((await Estimar(conAyuda, "2026-12-31T22:30:00Z")).Value.Proposals[0].Aid);
        Assert.Null((await Estimar(conAyuda, "2026-12-31T23:30:00Z")).Value.Proposals[0].Aid);
    }

    [Fact]
    public async Task La_ayuda_dice_hasta_cuando_esta_vigente() =>
        Assert.Equal(new DateOnly(2026, 12, 31), (await Valida(Respuestas with { MeetsAidRequirements = true })).Proposals[0].Aid!.ValidUntil);

    [Fact]
    public async Task Sin_firma_el_resultado_lo_indica() => Assert.False((await Valida(Respuestas)).ParametersReviewed);

    [Fact]
    public async Task Con_persona_y_fecha_consta_como_revisado()
    {
        var firmados = ParametrosDePrueba.PorDefecto with { ReviewedBy = "Nombre Apellido", ReviewedOn = new DateOnly(2026, 12, 1) };
        Assert.True((await Estimar(Respuestas, parametros: firmados)).Value.ParametersReviewed);
    }

    [Fact]
    public async Task El_precio_del_visitante_figura_como_suyo()
    {
        var supuestos = (await Valida(Respuestas with { EnergyPrice = 0.18m })).Assumptions;

        var precio = supuestos.Single(s => s.Id == SolarAssumptionIds.EnergyPrice);
        Assert.Equal(0.18m, precio.Value);
        Assert.True(precio.ProvidedByVisitor);
        Assert.Null(precio.SourceName);
        Assert.False(supuestos.Single(s => s.Id == SolarAssumptionIds.SurplusPrice).ProvidedByVisitor);
    }

    [Fact]
    public async Task Sin_bateria_su_precio_y_su_capacidad_no_cuentan()
    {
        var resultado = await Estimar(Respuestas with { BatteryCost = 100m, BatteryCapacityKwh = 99 });

        Assert.True(resultado.IsSuccess);
        Assert.All(resultado.Value.Assumptions, s => Assert.False(s.ProvidedByVisitor));
        Assert.Null(Assert.Single(resultado.Value.Proposals).BatteryCost);
    }

    [Fact]
    public async Task La_bateria_del_visitante_figura_como_suya_y_su_cambio_en_proporcion()
    {
        var resultado = await Valida(ConBateria with { BatteryCost = 2000m, BatteryCapacityKwh = 8 });

        var precio = resultado.Assumptions.Single(s => s.Id == SolarAssumptionIds.BatteryCost);
        var capacidad = resultado.Assumptions.Single(s => s.Id == SolarAssumptionIds.BatteryCapacity);
        var cambio = resultado.Assumptions.Single(s => s.Id == SolarAssumptionIds.BatteryReplacementCost);
        Assert.Equal((2000m, true), (precio.Value, precio.ProvidedByVisitor));
        Assert.Equal((8m, true), (capacidad.Value, capacidad.ProvidedByVisitor));
        Assert.Equal((1500m, false), (cambio.Value, cambio.ProvidedByVisitor));
        Assert.StartsWith("Proporcional", cambio.SourceName);
        Assert.Equal(2000m, resultado.Proposals[0].BatteryCost);
    }

    [Fact]
    public async Task Cada_propuesta_dice_que_pesa_mas_y_cuanto_vale_cada_dato()
    {
        var propuesta = (await Valida(Respuestas)).Proposals[0];

        Assert.Equal(4, propuesta.Sensitivity.Count);
        var luz = propuesta.Sensitivity.Single(s => s.Lever == SolarLever.EnergyPrice);
        Assert.Equal((0.20m, 0.16m, 0.24m), (luz.Value, luz.WorseValue, luz.BetterValue));
        var coste = propuesta.Sensitivity.Single(s => s.Lever == SolarLever.Investment);
        Assert.Equal(propuesta.Central.Investment, coste.Value);
        Assert.True(coste.WorseValue > coste.Value, "El coste empeora al subir.");
        var produccion = propuesta.Sensitivity.Single(s => s.Lever == SolarLever.Production);
        Assert.Equal(decimal.Round(produccion.WorseValue), produccion.WorseValue);
        Assert.Null(propuesta.QuoteReference);
        Assert.Null(propuesta.BatteryBreakEven);
    }

    [Fact]
    public async Task Con_presupuesto_lleva_la_referencia_a_decenas()
    {
        var propuesta = (await Valida(Respuestas with { Quote = 5000m, Panels = 4 })).Proposals[0];

        Assert.Equal(new SolarQuoteReferenceDto(2520m, 3220m, 5000m), propuesta.QuoteReference);
    }

    [Fact]
    public async Task El_resultado_lleva_versiones_y_localidad()
    {
        var resultado = await Valida(Respuestas);

        Assert.Equal("datos-1", resultado.ProductionSource.Version);
        Assert.Equal("param-1", resultado.ParametersVersion);
        Assert.Equal("Madrid", resultado.Location.Province);
    }

    [Fact]
    public async Task Los_registros_no_contienen_las_respuestas()
    {
        var registros = new RegistroDePrueba();
        var servicios = new ServiceCollection()
            .AddLogging(b => b.SetMinimumLevel(LogLevel.Trace).AddProvider(registros))
            .AddApplication()
            .AddSingleton<ISolarProductionCatalog>(new CatalogoDePrueba())
            .AddSingleton<ISolarParametersSource>(new ParametrosDePrueba(null))
            .BuildServiceProvider();
        using var ambito = servicios.CreateScope();
        var caso = ambito.ServiceProvider.GetRequiredService<IQueryHandler<EstimateSolarSavingsQuery, SolarEstimateDto>>();

        Assert.True((await caso.HandleAsync(Respuestas with { MonthlyBill = 83.17m })).IsSuccess);
        Assert.True((await caso.HandleAsync(Respuestas with { MonthlyBill = 13.37m, LocationId = "madrid" })).IsFailure);

        Assert.NotEmpty(registros.Lineas);
        Assert.DoesNotContain(registros.Lineas, l => l.Contains("83") || l.Contains("13,37") || l.Contains("13.37") || l.Contains("madrid"));
    }

    private sealed class CatalogoDePrueba : ISolarProductionCatalog
    {
        public SolarDataSource Source { get; } = new("datos-1", "PVGIS", "Atribución", "https://example.test", new DateOnly(2026, 12, 10));

        public IReadOnlyList<SolarLocation> Locations { get; } = [new("madrid", "Madrid", "Madrid", 40.4, -3.7)];

        public SolarProduction? Find(string locationId, RoofSurface surface) =>
            locationId == "madrid" ? Ejemplos.Produccion() : null;
    }

    private sealed class ParametrosDePrueba(SolarParameterSet? conjunto) : ISolarParametersSource
    {
        public static readonly SolarParameterSet PorDefecto = new(
            "param-1", null, null, Ejemplos.Parametros(),
            Enum.GetValues<ConsumptionPattern>().ToDictionary(p => p, _ => Ejemplos.CurvaPlana),
            [
                new(SolarAssumptionIds.EnergyPrice, "Precio de la energía", 0.20m, "€/kWh", true, "Ejemplo", null, null),
                new(SolarAssumptionIds.SurplusPrice, "Pago por excedentes", 0.06m, "€/kWh", true, "Ejemplo", null, null),
                new(SolarAssumptionIds.BatteryCost, "Batería instalada", 4000m, "€", true, "Ejemplo", null, null),
                new(SolarAssumptionIds.BatteryCapacity, "Capacidad útil de la batería", 5m, "kWh", null, "Ejemplo", null, null),
                new(SolarAssumptionIds.BatteryReplacementCost, "Cambio de batería", 3000m, "€", true, "Ejemplo", null, null)
            ]);

        public ValueTask<SolarParameterSet> GetAsync(CancellationToken ct = default) => ValueTask.FromResult(conjunto ?? PorDefecto);
    }

    private sealed class RegistroDePrueba : ILoggerProvider, ILogger
    {
        public List<string> Lineas { get; } = [];

        public ILogger CreateLogger(string categoryName) => this;

        public void Dispose() { }

        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

        public bool IsEnabled(LogLevel logLevel) => true;

        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter) =>
            Lineas.Add(formatter(state, exception));
    }
}
