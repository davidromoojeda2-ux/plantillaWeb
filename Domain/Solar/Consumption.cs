namespace Domain.Solar;

/// <summary>Consumo anual a partir de la factura.</summary>
public static class AnnualConsumption
{
    /// <summary>
    /// kWh al año con todos los importes con impuestos. Puede ser negativo si la factura no cubre la parte
    /// fija: quien llama decide el error, no se disimula con un cero.
    /// </summary>
    public static double FromMonthlyBill(decimal monthlyBill, decimal fixedCostPerYear, decimal energyPrice) =>
        (double)((monthlyBill * 12 - fixedCostPerYear) / energyPrice);
}

/// <summary>Reparto del consumo: peso de cada hora del día y consumo diario relativo de cada mes.</summary>
public sealed class ConsumptionProfile
{
    private static readonly int[] DaysInMonth = [31, 28, 31, 30, 31, 30, 31, 31, 30, 31, 30, 31];

    private readonly double[] _hours;
    private readonly double[] _months;

    public ConsumptionProfile(IReadOnlyList<double> hourWeights, IReadOnlyList<double> monthWeights)
    {
        if (hourWeights.Count != SolarProduction.HoursPerDay || hourWeights.Any(w => w < 0) || hourWeights.Sum() <= 0)
            throw new ArgumentException("La curva necesita 24 pesos no negativos.", nameof(hourWeights));
        if (monthWeights.Count != SolarProduction.MonthsPerYear || monthWeights.Any(w => w <= 0))
            throw new ArgumentException("La curva necesita 12 pesos mensuales positivos.", nameof(monthWeights));

        var hourTotal = hourWeights.Sum();
        _hours = hourWeights.Select(w => w / hourTotal).ToArray();
        var yearTotal = monthWeights.Select((w, m) => w * DaysInMonth[m]).Sum();
        _months = monthWeights.Select(w => w / yearTotal).ToArray();
    }

    /// <summary>kWh de cada hora de un día del mes (0 = enero).</summary>
    public double[] DailyKwh(double annualKwh, int month) =>
        _hours.Select(h => h * _months[month] * annualKwh).ToArray();
}
