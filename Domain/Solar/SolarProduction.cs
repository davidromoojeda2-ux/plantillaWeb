namespace Domain.Solar;

/// <summary>Día tipo de un mes: cuántos días representa y los kWh que produce cada kWp en cada hora local.</summary>
public sealed record TypicalDay(double Days, IReadOnlyList<double> KwhPerKwp);

/// <summary>
/// Producción de una superficie en una localidad. Cada mes tiene varios días tipo (nublado, medio y
/// soleado): un solo día medio esconde los nublados y exagera el autoconsumo.
/// </summary>
public sealed class SolarProduction
{
    public const int MonthsPerYear = 12;
    public const int HoursPerDay = 24;

    public SolarProduction(IReadOnlyList<IReadOnlyList<TypicalDay>> months)
    {
        if (months.Count != MonthsPerYear)
            throw new ArgumentException("La producción necesita 12 meses.", nameof(months));
        if (months.Any(m => m.Count == 0 || m.Any(d => d.Days < 0 || d.KwhPerKwp.Count != HoursPerDay || d.KwhPerKwp.Any(v => v < 0))))
            throw new ArgumentException("Cada mes necesita días tipo de 24 horas sin valores negativos.", nameof(months));

        Months = months;
        AnnualKwhPerKwp = months.Sum(m => m.Sum(d => d.Days * d.KwhPerKwp.Sum()));
    }

    public IReadOnlyList<IReadOnlyList<TypicalDay>> Months { get; }

    public double AnnualKwhPerKwp { get; }
}
