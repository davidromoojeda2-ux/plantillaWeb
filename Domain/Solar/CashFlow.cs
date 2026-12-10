namespace Domain.Solar;

/// <summary>Sustitución de un equipo, pagada en el año indicado (1 = primer año).</summary>
public sealed record Replacement(int Year, decimal Cost);

public sealed record CashFlowAssumptions(
    int Years, decimal Degradation, decimal YearlyMaintenance, IReadOnlyList<Replacement> Replacements);

/// <summary>Movimiento neto de un año y saldo acumulado al acabarlo.</summary>
public sealed record CashFlowYear(int Year, decimal Net, decimal Balance);

/// <summary>Flujo de la inversión. <see cref="PaybackYears"/> es nulo si no se recupera en el periodo.</summary>
public sealed record CashFlow(IReadOnlyList<CashFlowYear> Years, double? PaybackYears)
{
    public decimal NetBenefit => Years[^1].Balance;

    /// <summary>Precio de la luz constante y sin descuento financiero.</summary>
    public static CashFlow Project(decimal investment, decimal firstYearSaving, CashFlowAssumptions assumptions)
    {
        var years = new List<CashFlowYear>(assumptions.Years);
        var balance = -investment;
        var saving = firstYearSaving;
        double? payback = balance < 0 ? null : 0;

        for (var year = 1; year <= assumptions.Years; year++)
        {
            var net = saving - assumptions.YearlyMaintenance
                - assumptions.Replacements.Where(r => r.Year == year).Sum(r => r.Cost);
            var previous = balance;
            balance += net;

            // Solo cuenta la recuperación definitiva: si un cambio de equipo vuelve a dejar el saldo en
            // negativo, se descarta la anterior.
            if (balance < 0)
                payback = null;
            else if (payback is null)
                payback = year - 1 + (double)(-previous / net);

            years.Add(new CashFlowYear(year, net, balance));
            saving *= 1 - assumptions.Degradation;
        }

        return new CashFlow(years, payback);
    }
}
