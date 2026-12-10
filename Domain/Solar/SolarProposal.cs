namespace Domain.Solar;

public enum BatteryChoice
{
    Without,
    With,
    Compare
}

/// <summary>Datos ya validados de una estimación. Los opcionales sustituyen al valor de los parámetros.</summary>
public sealed record SolarEstimateRequest
{
    public required PropertyType Property { get; init; }
    public required double AnnualKwh { get; init; }
    public required ConsumptionProfile Profile { get; init; }
    public required SolarProduction Production { get; init; }
    public required BatteryChoice Battery { get; init; }

    /// <summary>Fecha en la que se mira la vigencia de las ayudas.</summary>
    public required DateOnly Date { get; init; }

    /// <summary>Parte de la producción que se pierde por sombras (0 a 1).</summary>
    public double ShadeLoss { get; init; }
    public double? RoofAreaM2 { get; init; }
    public int? Panels { get; init; }

    /// <summary>Presupuesto recibido por toda la instalación.</summary>
    public decimal? Quote { get; init; }
    public decimal? EnergyPrice { get; init; }
    public decimal? SurplusPrice { get; init; }
    public bool ClaimsAids { get; init; }
}

/// <summary>Aviso del resultado. Es un código: el texto lo pone cada presentación.</summary>
public enum SolarWarning
{
    RoofLimited,
    LowConsumption,
    SharedInstallation,
    BatteryNotWorthwhile,
    NotRecovered
}

public sealed record SolarScenario(
    double ProductionKwh, double SelfConsumptionKwh, decimal Investment, decimal AnnualSaving,
    double? PaybackYears, decimal NetBenefit);

public sealed record SolarMonth(double ConsumptionKwh, MonthEnergy Energy, MonthSaving Saving);

/// <summary>Ayudas aplicables, siempre fuera de los escenarios.</summary>
public sealed record SolarAidResult(IReadOnlyList<SolarAid> Aids, decimal Amount, double? PaybackYears);

/// <summary>Instalación propuesta. Los meses y los años son los del escenario central.</summary>
public sealed record SolarProposal(
    bool HasBattery,
    int Panels,
    double Kwp,
    SolarScenario Prudent,
    SolarScenario Central,
    SolarScenario Favorable,
    IReadOnlyList<SolarMonth> Months,
    IReadOnlyList<CashFlowYear> Years,
    SolarAidResult? Aid,
    IReadOnlySet<SolarWarning> Warnings);
