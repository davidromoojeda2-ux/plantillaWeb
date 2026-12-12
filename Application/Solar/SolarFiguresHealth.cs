using Domain.Solar;

namespace Application.Solar;

public enum SolarFiguresWarningKind
{
    /// <summary>Sin firma, la calculadora no se publica en producción.</summary>
    Unsigned,

    /// <summary>El dato se consultó hace más de lo que aguanta.</summary>
    StaleSource,

    /// <summary>La ayuda vence pronto: hay que confirmar si se prorroga.</summary>
    AidEnding,

    AidExpired,
    PendingProposals
}

/// <param name="TargetId">Parámetro o ayuda al que se refiere, si es de uno.</param>
public sealed record SolarFiguresWarning(SolarFiguresWarningKind Kind, string? TargetId, string Message);

/// <summary>Cuándo hay que volver a mirar una cifra (ADR-013, D6).</summary>
public static class SolarFiguresHealth
{
    /// <summary>Los precios de la luz cambian cada pocos meses.</summary>
    public const int FastChangingDays = 60;

    /// <summary>Costes, potencias y rendimientos cambian despacio.</summary>
    public const int DefaultDays = 365;

    /// <summary>Con este margen se ve a tiempo si una ayuda se prorroga.</summary>
    public const int AidNoticeDays = 60;

    private static readonly HashSet<string> FastChanging = [SolarAssumptionIds.EnergyPrice, SolarAssumptionIds.SurplusPrice];

    public static int ReviewEveryDays(string id) => FastChanging.Contains(id) ? FastChangingDays : DefaultDays;

    public static bool IsStale(string id, DateOnly consultedOn, DateOnly today) =>
        today.DayNumber - consultedOn.DayNumber > ReviewEveryDays(id);

    public static IReadOnlyList<SolarFiguresWarning> Check(SolarFiguresSnapshot current, int pendingProposals, DateOnly today)
    {
        var warnings = new List<SolarFiguresWarning>();
        if (!current.Parameters.IsReviewed)
            warnings.Add(new(SolarFiguresWarningKind.Unsigned, null,
                "Las cifras no están firmadas: en producción la calculadora responde 404."));

        foreach (var assumption in current.Parameters.Assumptions)
        {
            if (current.Version.Values.TryGetValue(assumption.Id, out var figure) && IsStale(assumption.Id, figure.ConsultedOn, today))
                warnings.Add(new(SolarFiguresWarningKind.StaleSource, assumption.Id,
                    $"«{assumption.Label}» se consultó hace {Days(today.DayNumber - figure.ConsultedOn.DayNumber)}; conviene revisarlo cada {ReviewEveryDays(assumption.Id)} días."));
        }

        foreach (var aid in current.Parameters.Values.Aids)
        {
            var left = aid.ValidUntil.DayNumber - today.DayNumber;
            if (left < 0)
                warnings.Add(new(SolarFiguresWarningKind.AidExpired, aid.Id,
                    $"«{aid.Name}» venció el {aid.ValidUntil:dd-MM-yyyy}: ya no se aplica."));
            else if (left <= AidNoticeDays)
                warnings.Add(new(SolarFiguresWarningKind.AidEnding, aid.Id,
                    $"«{aid.Name}» vence en {Days(left)} ({aid.ValidUntil:dd-MM-yyyy}). Comprueba si se prorroga."));

            if (current.Version.Aids.TryGetValue(aid.Id, out var figure) && today.DayNumber - figure.ConsultedOn.DayNumber > DefaultDays)
                warnings.Add(new(SolarFiguresWarningKind.StaleSource, aid.Id,
                    $"«{aid.Name}» se consultó hace {Days(today.DayNumber - figure.ConsultedOn.DayNumber)}."));
        }

        if (pendingProposals > 0)
            warnings.Add(new(SolarFiguresWarningKind.PendingProposals, null, pendingProposals == 1
                ? "Hay 1 propuesta pendiente de revisión."
                : $"Hay {pendingProposals} propuestas pendientes de revisión."));

        return warnings;
    }

    private static string Days(int days) => days == 1 ? "1 día" : $"{days} días";
}
