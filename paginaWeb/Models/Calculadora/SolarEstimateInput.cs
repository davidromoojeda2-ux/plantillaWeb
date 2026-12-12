using Application.Solar;
using Domain.Solar;

namespace paginaWeb.Models.Calculadora;

/// <summary>
/// Respuestas que envía el navegador (<c>Scripts/calculadora/contract.ts</c>). Las opciones llegan como
/// texto: una desconocida se convierte en un valor sin definir, que el caso de uso rechaza con su campo.
/// </summary>
public sealed record SolarEstimateInput
{
    public string? Property { get; init; }
    public decimal? MonthlyBill { get; init; }
    public double? AnnualKwh { get; init; }
    public string? Pattern { get; init; }
    public string? LocationId { get; init; }
    public string? Pitch { get; init; }
    public string? Orientation { get; init; }
    public string? Battery { get; init; }
    public decimal? ContractedKw { get; init; }
    public decimal? EnergyPrice { get; init; }
    public decimal? SurplusPrice { get; init; }
    public double? RoofAreaM2 { get; init; }
    public double? ShadePercent { get; init; }
    public int? Panels { get; init; }
    public decimal? Quote { get; init; }
    public bool MeetsAidRequirements { get; init; }
    public decimal? BatteryCost { get; init; }
    public double? BatteryCapacityKwh { get; init; }

    public EstimateSolarSavingsQuery ToQuery() => new()
    {
        Property = Choice<PropertyType>(Property),
        MonthlyBill = MonthlyBill,
        AnnualKwh = AnnualKwh,
        Pattern = Choice<ConsumptionPattern>(Pattern),
        LocationId = LocationId ?? string.Empty,
        Pitch = Choice<RoofPitch>(Pitch),
        Orientation = Orientation is null ? null : Choice<RoofOrientation>(Orientation),
        Battery = Choice<BatteryChoice>(Battery),
        ContractedKw = ContractedKw,
        EnergyPrice = EnergyPrice,
        SurplusPrice = SurplusPrice,
        RoofAreaM2 = RoofAreaM2,
        ShadePercent = ShadePercent ?? 0,
        Panels = Panels,
        Quote = Quote,
        MeetsAidRequirements = MeetsAidRequirements,
        BatteryCost = BatteryCost,
        BatteryCapacityKwh = BatteryCapacityKwh
    };

    /// <summary>Por nombre y nunca por número: «0» no es una opción.</summary>
    private static T Choice<T>(string? value) where T : struct, Enum
    {
        foreach (var option in Enum.GetValues<T>())
            if (string.Equals(option.ToString(), value, StringComparison.OrdinalIgnoreCase))
                return option;
        return (T)(object)-1;
    }
}
