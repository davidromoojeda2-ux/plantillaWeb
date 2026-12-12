using Domain.Solar;

namespace Application.Solar;

/// <summary>
/// Estimación lista para presentar. El redondeo ya está hecho: la web, el PDF y el servidor MCP deben
/// mostrar estas cifras sin volver a redondearlas.
/// </summary>
public sealed record SolarEstimateDto(
    double AnnualKwh,
    SolarLocation Location,
    IReadOnlyList<SolarProposalDto> Proposals,
    IReadOnlyList<SolarAssumption> Assumptions,
    SolarDataSource ProductionSource,
    string ParametersVersion,
    bool ParametersReviewed);

public sealed record SolarProposalDto(
    bool HasBattery,
    int Panels,
    double Kwp,
    SolarScenarioDto Prudent,
    SolarScenarioDto Central,
    SolarScenarioDto Favorable,
    IReadOnlyList<SolarMonthDto> Months,
    IReadOnlyList<CashFlowYear> Years,
    SolarAidDto? Aid,
    IReadOnlyList<SolarWarning> Warnings,
    IReadOnlyList<SolarSensitivityDto> Sensitivity,
    SolarQuoteReferenceDto? QuoteReference,
    decimal? BatteryCost,
    decimal? BatteryBreakEven);

/// <summary>
/// <see cref="PaybackYears"/> es nulo si la inversión no se recupera en 25 años. Si un cambio de equipo deshace
/// la recuperación, <see cref="SetbackYear"/> dice en qué año y <see cref="FirstPaybackYears"/>, cuándo se recuperaba.
/// </summary>
public sealed record SolarScenarioDto(
    double ProductionKwh, double SelfConsumptionKwh, decimal Investment, decimal AnnualSaving,
    double? PaybackYears, decimal NetBenefit, double? FirstPaybackYears, int? SetbackYear);

/// <param name="Value">Valor del caso central: €/kWh en los precios, kWh al año en la producción y euros en el coste.</param>
/// <param name="WorseValue">El valor del caso peor: más bajo, salvo el coste, que empeora al subir.</param>
public sealed record SolarSensitivityDto(
    SolarLever Lever, decimal Value, decimal WorseValue, decimal BetterValue, SolarScenarioDto Worse, SolarScenarioDto Better);

/// <param name="WithoutBattery">El presupuesto sin la batería; igual al presupuesto si no la lleva.</param>
public sealed record SolarQuoteReferenceDto(decimal Low, decimal High, decimal WithoutBattery);

public sealed record SolarMonthDto(
    int Month, double ConsumptionKwh, double ProductionKwh, double SelfConsumptionKwh,
    double SurplusKwh, double GridKwh, decimal Saving);

/// <param name="ValidUntil">Último día en que siguen vigentes todas las ayudas aplicadas.</param>
public sealed record SolarAidDto(IReadOnlyList<string> Names, decimal Amount, double? PaybackYears, DateOnly ValidUntil);

/// <summary>Redondeo único de las cifras visibles: no aparentan una precisión que no existe.</summary>
public static class SolarRounding
{
    /// <summary>Ahorro anual, beneficio y precios de referencia, a decenas de euros.</summary>
    public static decimal Saving(decimal amount) => Math.Round(amount / 10, MidpointRounding.AwayFromZero) * 10;

    /// <summary>Años, de medio en medio.</summary>
    public static double? Years(double? years) =>
        years is { } value ? Math.Round(value * 2, MidpointRounding.AwayFromZero) / 2 : null;

    public static decimal Money(decimal amount) => Math.Round(amount, 2, MidpointRounding.AwayFromZero);

    public static double Kwh(double kwh) => Math.Round(kwh, MidpointRounding.AwayFromZero);
}
