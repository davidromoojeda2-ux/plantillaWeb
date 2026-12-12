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

    /// <summary>Precio de la batería instalada. Su cambio cuesta la misma proporción que en los parámetros.</summary>
    public decimal? BatteryCost { get; init; }

    /// <summary>Capacidad útil de la batería; la potencia y el rendimiento siguen siendo los de los parámetros.</summary>
    public double? BatteryCapacityKwh { get; init; }
}

/// <summary>Datos que se mueven de uno en uno para ver qué pesa más en el resultado.</summary>
public enum SolarLever
{
    EnergyPrice,
    Production,
    Investment,
    SurplusPrice
}

/// <summary>El caso central con un solo dato un <see cref="Change"/> peor y otro tanto mejor.</summary>
public sealed record SolarSensitivity(SolarLever Lever, SolarScenario Worse, SolarScenario Better)
{
    public const decimal Change = 0.20m;
}

/// <summary>
/// Precio de referencia de la instalación del presupuesto, del coste favorable al prudente.
/// <see cref="WithoutBattery"/> es el presupuesto sin la batería, si la lleva.
/// </summary>
public sealed record SolarQuoteReference(decimal Low, decimal High, decimal WithoutBattery);

/// <summary>Aviso del resultado. Es un código: el texto lo pone cada presentación.</summary>
public enum SolarWarning
{
    RoofLimited,
    LowConsumption,
    SharedInstallation,
    BatteryNotWorthwhile,
    NotRecovered,
    /// <summary>El visitante dice cumplir los requisitos, pero hoy no hay ninguna ayuda para su inmueble.</summary>
    NoAidAvailable
}

/// <param name="FirstPaybackYears">Primera vez que el saldo deja de ser negativo; distinta de la amortización si hay retroceso.</param>
/// <param name="SetbackYear">Año en que un cambio de equipo vuelve a dejar el saldo en negativo.</param>
public sealed record SolarScenario(
    double ProductionKwh, double SelfConsumptionKwh, decimal Investment, decimal AnnualSaving,
    double? PaybackYears, decimal NetBenefit, double? FirstPaybackYears = null, int? SetbackYear = null);

public sealed record SolarMonth(double ConsumptionKwh, MonthEnergy Energy, MonthSaving Saving);

/// <summary>Ayudas aplicables, siempre fuera de los escenarios.</summary>
public sealed record SolarAidResult(IReadOnlyList<SolarAid> Aids, decimal Amount, double? PaybackYears);

/// <summary>Instalación propuesta. Los meses, los años y la sensibilidad son los del escenario central.</summary>
/// <param name="Sensitivity">De más a menos efecto en el beneficio a 25 años.</param>
/// <param name="QuoteReference">Solo si el visitante da un presupuesto.</param>
/// <param name="BatteryBreakEven">
/// Precio de la batería con el que gana lo mismo que sin ella, a decenas hacia abajo; cero si no compensa a ningún
/// precio. Nulo sin batería o si no hay con qué compararla.
/// </param>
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
    IReadOnlySet<SolarWarning> Warnings,
    IReadOnlyList<SolarSensitivity> Sensitivity,
    SolarQuoteReference? QuoteReference,
    decimal? BatteryBreakEven = null);
