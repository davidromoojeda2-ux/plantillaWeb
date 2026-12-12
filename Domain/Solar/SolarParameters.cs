namespace Domain.Solar;

public enum PropertyType
{
    House,
    /// <summary>Participación en una instalación de la comunidad.</summary>
    Flat,
    Business
}

/// <summary>
/// Factores de un escenario sobre el caso central. <see cref="Price"/> mueve la energía y los excedentes a la
/// vez; <see cref="EnergyPrice"/> y <see cref="SurplusPrice"/> mueven solo uno, para ver qué pesa más.
/// </summary>
public sealed record ScenarioFactors(double Production, decimal Price, decimal Cost)
{
    public static readonly ScenarioFactors Central = new(1, 1m, 1m);

    public decimal EnergyPrice { get; init; } = 1m;

    public decimal SurplusPrice { get; init; } = 1m;
}

/// <summary>Ayuda con vigencia: porcentaje de la inversión hasta una base máxima.</summary>
public sealed record SolarAid(
    string Id, string Name, decimal Rate, decimal MaxBase, DateOnly ValidFrom, DateOnly ValidUntil,
    IReadOnlyCollection<PropertyType> Properties)
{
    public bool AppliesTo(PropertyType property, DateOnly date) =>
        Properties.Contains(property) && date >= ValidFrom && date <= ValidUntil;

    public decimal AmountFor(decimal investment) => Math.Min(investment, MaxBase) * Rate;
}

/// <summary>Precios, costes y límites del cálculo. Todos los importes incluyen impuestos.</summary>
public sealed record SolarParameters
{
    /// <summary>Años del flujo de caja.</summary>
    public const int HorizonYears = 25;

    public const int MinPanels = 2;

    /// <summary>Presupuesto más bajo que tiene sentido para una instalación.</summary>
    public const decimal MinimumQuote = 500m;

    public required decimal EnergyPrice { get; init; }
    public required decimal SurplusPrice { get; init; }
    public required decimal FixedCostPerKwYear { get; init; }
    public required decimal DefaultContractedKw { get; init; }

    public required decimal InstallationFixedCost { get; init; }
    public required decimal InstallationCostPerKwp { get; init; }
    public required decimal BatteryCost { get; init; }
    public required Battery Battery { get; init; }

    public required double PanelKwp { get; init; }
    public required double PanelAreaM2 { get; init; }
    public required double MaxKwp { get; init; }
    public required IReadOnlyDictionary<PropertyType, int> MaxPanelsPerProperty { get; init; }

    public required decimal YearlyMaintenance { get; init; }
    public required decimal Degradation { get; init; }
    public required int InverterReplacementYear { get; init; }
    public required decimal InverterReplacementCostPerKwp { get; init; }
    public required int BatteryReplacementYear { get; init; }
    public required decimal BatteryReplacementCost { get; init; }

    public required ScenarioFactors Prudent { get; init; }
    public required ScenarioFactors Favorable { get; init; }
    public required IReadOnlyList<SolarAid> Aids { get; init; }

    /// <summary>Placas que caben por superficie, sin contar otros límites.</summary>
    public int PanelsThatFit(double roofAreaM2) => (int)Math.Floor(roofAreaM2 / PanelAreaM2 + 1e-9);

    /// <summary>Máximo de placas por potencia y tipo de inmueble, sin contar el tejado.</summary>
    public int MaxPanels(PropertyType property)
    {
        var byPower = (int)Math.Floor(MaxKwp / PanelKwp + 1e-9);
        return MaxPanelsPerProperty.TryGetValue(property, out var byProperty) ? Math.Min(byPower, byProperty) : byPower;
    }
}
