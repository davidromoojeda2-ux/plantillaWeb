using Application.Common;
using Application.Solar;
using Domain.Solar;
using Infrastructure.Solar;
using Microsoft.Extensions.Options;
using Moq;

namespace Solar.Tests.Informe;

/// <summary>El informe con los datos reales de la aplicación.</summary>
internal static class InformeDePrueba
{
    public const string Direccion = "https://unautonomo.com/calculadora-solar";

    public static readonly EstimateSolarSavingsQuery Corriente = new()
    {
        Property = PropertyType.House,
        MonthlyBill = 80m,
        Pattern = ConsumptionPattern.Spread,
        LocationId = "a-coruna",
        Pitch = RoofPitch.Normal,
        Orientation = RoofOrientation.South,
        Battery = BatteryChoice.Without
    };

    /// <summary>Lo que más ocupa: dos propuestas, todos los datos opcionales, ayuda y avisos.</summary>
    public static readonly EstimateSolarSavingsQuery PeorCaso = new()
    {
        Property = PropertyType.Flat,
        MonthlyBill = 700m,
        Pattern = ConsumptionPattern.Night,
        LocationId = "santa-cruz-de-tenerife",
        Pitch = RoofPitch.Steep,
        Orientation = RoofOrientation.SouthWest,
        Battery = BatteryChoice.Compare,
        ContractedKw = 9.2m,
        EnergyPrice = 0.1999m,
        SurplusPrice = 0.0555m,
        RoofAreaM2 = 7.5,
        ShadePercent = 50,
        Panels = 3,
        MeetsAidRequirements = true
    };

    public static Task<Result<SolarReportFile>> Generar(
        EstimateSolarSavingsQuery respuestas, ISolarReportRenderer generador,
        string ahora = "2026-12-10T10:00:00Z", bool firmadas = true, bool exigeFirma = true)
    {
        var cifras = new EmbeddedSolarParametersSource().Get() with
        {
            ReviewedBy = firmadas ? "Persona de prueba" : null,
            ReviewedOn = firmadas ? new DateOnly(2026, 12, 1) : null
        };
        var fuente = Mock.Of<ISolarParametersSource>(s => s.Get() == cifras);
        var reloj = new Reloj(ahora);
        var opciones = Options.Create(new SolarCalculatorOptions { Enabled = true, RequireReview = exigeFirma });
        return new GenerateSolarReportHandler(
                new SolarCalculatorAvailability(opciones, fuente),
                new EstimateSolarSavingsHandler(new EmbeddedSolarProductionCatalog(), fuente, reloj), generador, reloj)
            .HandleAsync(new GenerateSolarReportQuery(respuestas, Direccion));
    }
}

/// <summary>Guarda lo que se iba a dibujar.</summary>
internal sealed class GeneradorEspia : ISolarReportRenderer
{
    public SolarReportContent? Contenido { get; private set; }

    public byte[] Render(SolarReportContent content)
    {
        Contenido = content;
        return [1, 2, 3];
    }
}
