using Domain.Common;
using Domain.Exceptions;
using Domain.ValueObjects;

namespace Domain.Solar;

/// <summary>Valor de un parámetro de la calculadora con su fuente (ADR-013).</summary>
public sealed record SolarFigure(decimal Value, string Source, string? Url, DateOnly ConsultedOn);

/// <summary>Lo que se puede cambiar de una ayuda sin un PR. El porcentaje va de 0 a 100, como en el archivo.</summary>
public sealed record SolarAidFigure(
    decimal Percent, decimal MaxBase, DateOnly From, DateOnly Until, string Source, string Url, DateOnly ConsultedOn);

/// <summary>Dato que cambia una propuesta: el valor de un parámetro o un campo de una ayuda.</summary>
public enum SolarFigureField
{
    Value,
    AidPercent,
    AidMaxBase,
    AidFrom,
    AidUntil
}

/// <param name="Id">Identificador del parámetro (<c>precioEnergia</c>) o de la ayuda (<c>irpf-autoconsumo-vivienda</c>).</param>
public sealed record SolarFigureTarget(string Id, SolarFigureField Field)
{
    public bool IsAid => Field != SolarFigureField.Value;

    /// <summary>Los campos de fecha llevan fecha; el resto, número.</summary>
    public bool TakesDate => Field is SolarFigureField.AidFrom or SolarFigureField.AidUntil;
}

/// <summary>Un dato nuevo con su fuente. Lleva número o fecha según el campo.</summary>
public sealed record SolarFigureChange(
    SolarFigureTarget Target, decimal? Number, DateOnly? Date, string Source, string Url, DateOnly ConsultedOn);

/// <summary>
/// Cifras editables de la calculadora en un momento dado. Guarda todas, no solo la que cambió: se superponen al
/// archivo del repositorio, que es la versión 0 y aporta etiquetas, unidades, escenarios y curvas.
/// </summary>
public sealed class SolarFigureVersion
{
    public string Id { get; private set; } = EntityId.New();
    public int Number { get; private set; }
    public Dictionary<string, SolarFigure> Values { get; private set; } = [];
    public Dictionary<string, SolarAidFigure> Aids { get; private set; } = [];
    public string? ReviewedBy { get; private set; }
    public DateOnly? ReviewedOn { get; private set; }
    public DateTime CreatedAt { get; private set; }
    public string CreatedBy { get; private set; } = string.Empty;

    /// <summary>Qué cambió, en una frase.</summary>
    public string Change { get; private set; } = string.Empty;

    public string? ProposalId { get; private set; }

    public bool IsReviewed => !string.IsNullOrWhiteSpace(ReviewedBy) && ReviewedOn is not null;

    /// <summary>Las cifras del archivo, como versión 0. No se guarda.</summary>
    public static SolarFigureVersion FromFile(
        IReadOnlyDictionary<string, SolarFigure> values, IReadOnlyDictionary<string, SolarAidFigure> aids,
        string? reviewedBy, DateOnly? reviewedOn) =>
        new()
        {
            Values = new Dictionary<string, SolarFigure>(values),
            Aids = new Dictionary<string, SolarAidFigure>(aids),
            ReviewedBy = reviewedBy,
            ReviewedOn = reviewedOn,
            Change = "Cifras del archivo del repositorio"
        };

    /// <summary>
    /// Versión siguiente con el dato cambiado. Solo queda firmada, por quien aprueba, si esta lo estaba:
    /// aprobar un dato no avala los demás.
    /// </summary>
    public SolarFigureVersion Apply(SolarFigureChange change, string approver, DateTime now, DateOnly today, string? proposalId)
    {
        var next = Next(approver, now, Describe(change), proposalId);
        if (!change.Target.IsAid)
        {
            if (!Values.ContainsKey(change.Target.Id))
                throw Unknown(change.Target);
            next.Values[change.Target.Id] = new SolarFigure(
                change.Number ?? throw MissingNumber(), change.Source, change.Url, change.ConsultedOn);
        }
        else
        {
            var aid = Aids.GetValueOrDefault(change.Target.Id) ?? throw Unknown(change.Target);
            var updated = change.Target.Field switch
            {
                SolarFigureField.AidPercent => aid with { Percent = change.Number ?? throw MissingNumber() },
                SolarFigureField.AidMaxBase => aid with { MaxBase = change.Number ?? throw MissingNumber() },
                SolarFigureField.AidFrom => aid with { From = change.Date ?? throw MissingDate() },
                _ => aid with { Until = change.Date ?? throw MissingDate() }
            };
            next.Aids[change.Target.Id] = updated with { Source = change.Source, Url = change.Url, ConsultedOn = change.ConsultedOn };
        }

        if (IsReviewed)
            (next.ReviewedBy, next.ReviewedOn) = (approver, today);
        return next;
    }

    /// <summary>Las mismas cifras, firmadas por quien las ha contrastado una a una.</summary>
    public SolarFigureVersion Sign(string reviewer, DateTime now, DateOnly today)
    {
        var next = Next(reviewer, now, "Firma de todas las cifras", proposalId: null);
        (next.ReviewedBy, next.ReviewedOn) = (reviewer, today);
        return next;
    }

    /// <summary>Valor actual del dato, como número o fecha.</summary>
    public (decimal? Number, DateOnly? Date) Current(SolarFigureTarget target)
    {
        if (!target.IsAid)
            return Values.TryGetValue(target.Id, out var value) ? (value.Value, null) : throw Unknown(target);

        var aid = Aids.GetValueOrDefault(target.Id) ?? throw Unknown(target);
        return target.Field switch
        {
            SolarFigureField.AidPercent => (aid.Percent, null),
            SolarFigureField.AidMaxBase => (aid.MaxBase, null),
            SolarFigureField.AidFrom => (null, aid.From),
            _ => (null, aid.Until)
        };
    }

    private SolarFigureVersion Next(string actor, DateTime now, string change, string? proposalId) => new()
    {
        Number = Number + 1,
        Values = new Dictionary<string, SolarFigure>(Values),
        Aids = new Dictionary<string, SolarAidFigure>(Aids),
        CreatedAt = now,
        CreatedBy = actor,
        Change = change,
        ProposalId = proposalId
    };

    private static string Describe(SolarFigureChange change) =>
        $"{change.Target.Id}: {(change.Target.TakesDate ? change.Date?.ToString("yyyy-MM-dd") : change.Number?.ToString(System.Globalization.CultureInfo.InvariantCulture))}";

    private static DomainValidationException Unknown(SolarFigureTarget target) =>
        new(target.IsAid ? $"No existe la ayuda «{target.Id}»." : $"No existe el parámetro «{target.Id}».", "Id");

    private static DomainValidationException MissingNumber() => new("Indica el valor nuevo.", "Number");

    private static DomainValidationException MissingDate() => new("Indica la fecha nueva.", "Date");
}

public enum SolarProposalStatus
{
    Pending,
    Approved,
    Rejected,
    Superseded
}

/// <summary>
/// Cambio de una cifra que espera revisión. No cambia nada hasta que una persona lo aprueba (ADR-013).
/// </summary>
public sealed class SolarFigureProposal
{
    public const int MaxPending = 50;
    public const int MaxSourceLength = 200;
    public const int MaxUrlLength = 500;
    public const int MaxReasonLength = 500;
    public const int MaxNoteLength = 500;

    public string Id { get; private set; } = EntityId.New();
    public SolarFigureTarget Target { get; private set; } = new(string.Empty, SolarFigureField.Value);
    public decimal? Number { get; private set; }
    public DateOnly? Date { get; private set; }
    public string Source { get; private set; } = string.Empty;
    public string Url { get; private set; } = string.Empty;
    public DateOnly ConsultedOn { get; private set; }
    public string Reason { get; private set; } = string.Empty;

    /// <summary>Número de la versión vigente al proponer. Al aprobar se aplica a la última.</summary>
    public int BaseVersion { get; private set; }

    public string ProposedBy { get; private set; } = string.Empty;
    public bool ProposedByAgent { get; private set; }
    public DateTime CreatedAt { get; private set; }
    public SolarProposalStatus Status { get; private set; } = SolarProposalStatus.Pending;
    public string? DecidedBy { get; private set; }
    public DateTime? DecidedAt { get; private set; }
    public string? DecisionNote { get; private set; }

    /// <summary>Versión que creó al aprobarse.</summary>
    public int? ResultVersion { get; private set; }

    public SolarFigureChange Change => new(Target, Number, Date, Source, Url, ConsultedOn);

    public static SolarFigureProposal Create(
        SolarFigureChange change, string? reason, int baseVersion, string proposedBy, bool byAgent, DateTime now, DateOnly today)
    {
        var target = change.Target;
        if (string.IsNullOrWhiteSpace(target.Id))
            throw new DomainValidationException("Indica qué parámetro o ayuda cambia.", "Id");
        if (target.TakesDate ? change.Date is null : change.Number is null)
            throw target.TakesDate
                ? new DomainValidationException("Indica la fecha nueva.", "Date")
                : new DomainValidationException("Indica el valor nuevo.", "Number");

        var source = Required(change.Source, MaxSourceLength, "Indica de dónde sale el dato.", "Source");
        var url = change.Url?.Trim() ?? string.Empty;
        if (url.Length > MaxUrlLength || !WebUri.TryCreateAbsolute(url, out var uri) || uri.Scheme != Uri.UriSchemeHttps)
            throw new DomainValidationException("La fuente debe ser una dirección https completa.", "Url");
        if (change.ConsultedOn > today)
            throw new DomainValidationException("La fecha de consulta no puede ser posterior a hoy.", "ConsultedOn");
        if (change.ConsultedOn < today.AddYears(-1))
            throw new DomainValidationException("La fuente debe haberse consultado en el último año.", "ConsultedOn");

        return new SolarFigureProposal
        {
            Target = target with { Id = target.Id.Trim() },
            Number = target.TakesDate ? null : change.Number,
            Date = target.TakesDate ? change.Date : null,
            Source = source,
            Url = url,
            ConsultedOn = change.ConsultedOn,
            Reason = Required(reason, MaxReasonLength, "Explica por qué cambia el dato.", "Reason"),
            BaseVersion = baseVersion,
            ProposedBy = proposedBy,
            ProposedByAgent = byAgent,
            CreatedAt = now
        };
    }

    public void Approve(string by, DateTime now, int resultVersion)
    {
        EnsurePending();
        (Status, DecidedBy, DecidedAt, ResultVersion) = (SolarProposalStatus.Approved, by, now, resultVersion);
    }

    public void Reject(string by, DateTime now, string? note)
    {
        EnsurePending();
        var trimmed = note?.Trim();
        if (trimmed?.Length > MaxNoteLength)
            throw new DomainValidationException($"El motivo admite {MaxNoteLength} caracteres como máximo.", "Note");
        (Status, DecidedBy, DecidedAt, DecisionNote) =
            (SolarProposalStatus.Rejected, by, now, string.IsNullOrEmpty(trimmed) ? null : trimmed);
    }

    /// <summary>Otra propuesta del mismo dato se acaba de aprobar.</summary>
    public void Supersede(string by, DateTime now, int resultVersion)
    {
        EnsurePending();
        (Status, DecidedBy, DecidedAt, DecisionNote) =
            (SolarProposalStatus.Superseded, by, now, $"Sustituida por la versión {resultVersion}.");
    }

    private void EnsurePending()
    {
        if (Status != SolarProposalStatus.Pending)
            throw new DomainValidationException("Esta propuesta ya está resuelta.", nameof(Status));
    }

    private static string Required(string? value, int max, string message, string field)
    {
        var trimmed = value?.Trim() ?? string.Empty;
        if (trimmed.Length == 0)
            throw new DomainValidationException(message, field);
        return trimmed.Length <= max
            ? trimmed
            : throw new DomainValidationException($"Admite {max} caracteres como máximo.", field);
    }
}
