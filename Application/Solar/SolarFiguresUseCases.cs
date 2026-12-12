using Application.Common;
using Application.Interfaces;
using Application.Security;
using Domain.Entities;
using Domain.Exceptions;
using Domain.Solar;

namespace Application.Solar;

/// <summary>Cifra vigente con su fuente y cada cuánto hay que revisarla.</summary>
public sealed record SolarFigureView(
    string Id, string Label, decimal Value, string Unit, bool? VatIncluded, string Source, string? Url, DateOnly ConsultedOn,
    int ReviewEveryDays, bool IsStale);

/// <param name="Percent">De 0 a 100, como se propone.</param>
public sealed record SolarAidView(
    string Id, string Name, decimal Percent, decimal MaxBase, DateOnly From, DateOnly Until, IReadOnlyList<PropertyType> Properties,
    string Source, string Url, DateOnly ConsultedOn);

/// <summary>Ahorro anual central y amortización del ejemplo de la página, con las cifras vigentes y con la propuesta.</summary>
public sealed record SolarProposalImpact(
    decimal CurrentAnnualSaving, decimal ProposedAnnualSaving, double? CurrentPaybackYears, double? ProposedPaybackYears);

/// <param name="TargetLabel">Qué cambia, en palabras: «Precio de la energía» o «Deducción en el IRPF: fin».</param>
/// <param name="ImpactError">Por qué no se puede calcular el efecto, si la propuesta ya no encaja con las cifras vigentes.</param>
public sealed record SolarProposalView(
    string Id, string TargetId, SolarFigureField Field, string TargetLabel, string Unit,
    decimal? CurrentNumber, DateOnly? CurrentDate, decimal? Number, DateOnly? Date,
    string Source, string Url, DateOnly ConsultedOn, string Reason, string ProposedBy, bool ProposedByAgent, DateTime CreatedAt,
    SolarProposalStatus Status, string? DecidedBy, DateTime? DecidedAt, string? DecisionNote, int? ResultVersion,
    SolarProposalImpact? Impact, string? ImpactError);

public sealed record SolarVersionView(
    int Number, DateTime? CreatedAt, string CreatedBy, string Change, string? ReviewedBy, DateOnly? ReviewedOn);

/// <summary>Todo lo que necesita quien revisa las cifras: el admin y el servidor MCP.</summary>
public sealed record SolarFiguresOverview(
    int Version,
    string ParametersVersion,
    string? ReviewedBy,
    DateOnly? ReviewedOn,
    IReadOnlyList<SolarFigureView> Values,
    IReadOnlyList<SolarAidView> Aids,
    IReadOnlyList<SolarProposalView> Pending,
    IReadOnlyList<SolarProposalView> Decided,
    IReadOnlyList<SolarVersionView> History,
    IReadOnlyList<SolarFiguresWarning> Warnings,
    DateOnly Today)
{
    public bool IsReviewed => !string.IsNullOrWhiteSpace(ReviewedBy) && ReviewedOn is not null;
}

[RequiresPermission(Permission.SolarFiguresView)]
public sealed record GetSolarFiguresQuery : IQuery<SolarFiguresOverview>;

/// <summary>Propone un dato nuevo con su fuente. Queda pendiente y no cambia nada (ADR-013).</summary>
/// <param name="TargetId">Parámetro (<c>precioEnergia</c>) o ayuda (<c>irpf-autoconsumo-vivienda</c>).</param>
/// <param name="Number">Valor nuevo, para el valor de un parámetro, el porcentaje (de 0 a 100) o la base máxima.</param>
/// <param name="Date">Fecha nueva, para el inicio o el fin de una ayuda.</param>
[RequiresPermission(Permission.SolarFiguresPropose)]
public sealed record ProposeSolarFigureCommand(
    string? TargetId, SolarFigureField Field, decimal? Number, DateOnly? Date, string? Source, string? Url, DateOnly? ConsultedOn,
    string? Reason) : ICommand<SolarProposalView>;

/// <returns>El número de la versión nueva.</returns>
[RequiresPermission(Permission.SolarFiguresApprove)]
public sealed record ApproveSolarProposalCommand(string Id) : ICommand<int>;

[RequiresPermission(Permission.SolarFiguresApprove)]
public sealed record RejectSolarProposalCommand(string Id, string? Note) : ICommand<Unit>;

/// <summary>Firma las cifras vigentes. <paramref name="BaseNumber"/> es la versión que ha revisado quien firma.</summary>
/// <returns>El número de la versión firmada.</returns>
[RequiresPermission(Permission.SolarFiguresApprove)]
public sealed record SignSolarFiguresCommand(int BaseNumber, bool Confirmed) : ICommand<int>;

/// <summary>Lo que comparten los casos de uso de las cifras: leer la última versión, describir y medir propuestas.</summary>
public sealed class SolarFiguresWorkbench(
    ISolarFigureRepository repository, ISolarParametersFile file, ISolarProductionCatalog catalog, IAdminUserRepository users)
{
    public const int HistoryLength = 20;

    /// <summary>
    /// Nombre que queda en la firma y en el historial. De una persona, su nombre visible: la firma sale en la página
    /// pública y nunca debe enseñar un usuario de acceso. <c>null</c> si su cuenta ya no existe.
    /// </summary>
    public async Task<string?> NameOfAsync(Actor actor) =>
        actor.Kind != ActorKind.User ? actor.Name
        : actor.Id is { } id && await users.GetByIdAsync(id) is { DisplayName.Length: > 0 } user ? user.DisplayName
        : null;

    public SolarFigureVersion Initial => file.Initial;

    /// <summary>La última versión guardada, sin caché: quien revisa debe ver lo que hay.</summary>
    /// <exception cref="DomainValidationException">Si ya no encaja con el archivo del repositorio.</exception>
    public async Task<SolarFiguresSnapshot> LatestAsync(CancellationToken ct)
    {
        var version = await repository.GetLatestVersionAsync(ct) ?? file.Initial;
        try
        {
            return new SolarFiguresSnapshot(version, file.Compose(version));
        }
        catch (InvalidDataException ex)
        {
            throw new DomainValidationException(
                $"La versión {version.Number} de las cifras no encaja con el archivo del repositorio: {ex.Message}");
        }
    }

    public SolarParameterSet Compose(SolarFigureVersion version) => file.Compose(version);

    /// <summary>Las cifras con la propuesta aplicada, validadas como el archivo.</summary>
    /// <exception cref="DomainValidationException">Si el dato no existe o no es válido.</exception>
    public SolarFiguresSnapshot Apply(SolarFiguresSnapshot current, SolarFigureChange change, string actor, DateTime now, DateOnly today, string? proposalId)
    {
        var next = current.Version.Apply(change, actor, now, today, proposalId);
        try
        {
            return new SolarFiguresSnapshot(next, file.Compose(next));
        }
        catch (InvalidDataException ex)
        {
            throw new DomainValidationException(ex.Message, change.Target.TakesDate ? "Date" : "Number");
        }
    }

    public SolarProposalView Describe(SolarFigureProposal proposal, SolarFiguresSnapshot current, DateOnly today, bool withImpact)
    {
        var (label, unit) = LabelOf(proposal.Target, current.Parameters);
        decimal? currentNumber = null;
        DateOnly? currentDate = null;
        SolarProposalImpact? impact = null;
        string? impactError = null;
        try
        {
            (currentNumber, currentDate) = current.Version.Current(proposal.Target);
            if (withImpact)
                impact = Impact(current, Apply(current, proposal.Change, proposal.ProposedBy, proposal.CreatedAt, today, proposal.Id), today);
        }
        catch (DomainValidationException ex)
        {
            impactError = ex.Message;
        }

        return new SolarProposalView(
            proposal.Id, proposal.Target.Id, proposal.Target.Field, label, unit, currentNumber, currentDate, proposal.Number, proposal.Date,
            proposal.Source, proposal.Url, proposal.ConsultedOn, proposal.Reason, proposal.ProposedBy, proposal.ProposedByAgent,
            proposal.CreatedAt, proposal.Status, proposal.DecidedBy, proposal.DecidedAt, proposal.DecisionNote, proposal.ResultVersion,
            impact, impactError);
    }

    /// <summary>El ejemplo de la página, el mismo que ve el visitante, con unas cifras y con otras.</summary>
    private SolarProposalImpact? Impact(SolarFiguresSnapshot current, SolarFiguresSnapshot proposed, DateOnly today)
    {
        var before = Central(current.Parameters, today);
        var after = Central(proposed.Parameters, today);
        return before is null || after is null
            ? null
            : new SolarProposalImpact(before.AnnualSaving, after.AnnualSaving, before.PaybackYears, after.PaybackYears);
    }

    private SolarScenarioDto? Central(SolarParameterSet parameters, DateOnly today)
    {
        var estimate = EstimateSolarSavingsHandler.Estimate(SolarCalculatorExample.Answers, parameters, catalog, today);
        return estimate.IsSuccess ? estimate.Value.Proposals.FirstOrDefault()?.Central : null;
    }

    private static (string Label, string Unit) LabelOf(SolarFigureTarget target, SolarParameterSet parameters)
    {
        if (!target.IsAid)
            return parameters.Assumptions.FirstOrDefault(a => a.Id == target.Id) is { } assumption
                ? (assumption.Label, assumption.Unit)
                : (target.Id, string.Empty);

        var name = parameters.Values.Aids.FirstOrDefault(a => a.Id == target.Id)?.Name ?? target.Id;
        return target.Field switch
        {
            SolarFigureField.AidPercent => ($"{name}: porcentaje", "%"),
            SolarFigureField.AidMaxBase => ($"{name}: base máxima", "€"),
            SolarFigureField.AidFrom => ($"{name}: desde", string.Empty),
            _ => ($"{name}: hasta", string.Empty)
        };
    }
}

public sealed class GetSolarFiguresHandler(
    SolarFiguresWorkbench workbench, ISolarFigureRepository repository, TimeProvider clock)
    : IQueryHandler<GetSolarFiguresQuery, SolarFiguresOverview>
{
    public async Task<Result<SolarFiguresOverview>> HandleAsync(GetSolarFiguresQuery query, CancellationToken ct = default)
    {
        var current = await workbench.LatestAsync(ct);
        var today = SolarCalendar.Today(clock);
        var pending = await repository.GetPendingProposalsAsync(ct);
        var decided = await repository.GetDecidedProposalsAsync(SolarFiguresWorkbench.HistoryLength, ct);
        var versions = await repository.GetVersionsAsync(SolarFiguresWorkbench.HistoryLength, ct);
        var parameters = current.Parameters;

        var values = parameters.Assumptions
            .Where(a => current.Version.Values.ContainsKey(a.Id))
            .Select(a =>
            {
                var figure = current.Version.Values[a.Id];
                return new SolarFigureView(
                    a.Id, a.Label, figure.Value, a.Unit, a.VatIncluded, figure.Source, figure.Url, figure.ConsultedOn,
                    SolarFiguresHealth.ReviewEveryDays(a.Id), SolarFiguresHealth.IsStale(a.Id, figure.ConsultedOn, today));
            })
            .ToList();
        var aids = parameters.Values.Aids
            .Where(a => current.Version.Aids.ContainsKey(a.Id))
            .Select(a =>
            {
                var figure = current.Version.Aids[a.Id];
                return new SolarAidView(
                    a.Id, a.Name, figure.Percent, figure.MaxBase, figure.From, figure.Until, a.Properties.Order().ToList(),
                    figure.Source, figure.Url, figure.ConsultedOn);
            })
            .ToList();

        IEnumerable<SolarVersionView> history = versions.Select(v => new SolarVersionView(
            v.Number, v.CreatedAt, v.CreatedBy, v.Change, v.ReviewedBy, v.ReviewedOn));
        if (versions.Count < SolarFiguresWorkbench.HistoryLength)
        {
            var initial = workbench.Initial;
            history = history.Append(new SolarVersionView(0, null, "Repositorio", initial.Change, initial.ReviewedBy, initial.ReviewedOn));
        }

        return new SolarFiguresOverview(
            current.Version.Number, parameters.Version, parameters.ReviewedBy, parameters.ReviewedOn, values, aids,
            pending.Select(p => workbench.Describe(p, current, today, withImpact: true)).ToList(),
            decided.Select(p => workbench.Describe(p, current, today, withImpact: false)).ToList(),
            history.ToList(),
            SolarFiguresHealth.Check(current, pending.Count, today),
            today);
    }
}

public sealed class ProposeSolarFigureHandler(
    SolarFiguresWorkbench workbench, ISolarFigureRepository repository, ICurrentActor currentActor, IAuditTrail audit, TimeProvider clock)
    : ICommandHandler<ProposeSolarFigureCommand, SolarProposalView>
{
    public async Task<Result<SolarProposalView>> HandleAsync(ProposeSolarFigureCommand command, CancellationToken ct = default)
    {
        if (!Enum.IsDefined(command.Field))
            return Error.Validation("Elige qué dato cambia.", nameof(command.Field));
        if (command.ConsultedOn is not { } consultedOn)
            return Error.Validation("Indica cuándo consultaste la fuente.", nameof(command.ConsultedOn));

        var pending = await repository.GetPendingProposalsAsync(ct);
        if (pending.Count >= SolarFigureProposal.MaxPending)
            return Error.Validation("Hay demasiadas propuestas pendientes. Revisa las que hay antes de proponer más.");

        var actor = await currentActor.GetAsync(ct);
        if (await workbench.NameOfAsync(actor) is not { } name)
            return Error.Forbidden();
        var now = clock.GetUtcNow().UtcDateTime;
        var today = SolarCalendar.Today(clock);
        var current = await workbench.LatestAsync(ct);
        var change = new SolarFigureChange(
            new SolarFigureTarget(command.TargetId?.Trim() ?? string.Empty, command.Field), command.Number, command.Date,
            command.Source ?? string.Empty, command.Url ?? string.Empty, consultedOn);
        var proposal = SolarFigureProposal.Create(
            change, command.Reason, current.Version.Number, name, actor.Kind == ActorKind.Agent, now, today);

        if (pending.FirstOrDefault(p => p.Target == proposal.Target && p.Number == proposal.Number && p.Date == proposal.Date) is { } twin)
            return Error.Conflict($"Ya hay una propuesta pendiente con ese dato ({twin.Id}).");

        var (number, date) = current.Version.Current(proposal.Target);
        if (number == proposal.Number && date == proposal.Date && proposal.ConsultedOn <= ConsultedOn(current.Version, proposal.Target))
            return Error.Validation("Ese dato ya está así, con una consulta igual o más reciente.");

        // Lo que no pasaría la lectura del archivo no llega a la cola.
        workbench.Apply(current, proposal.Change, name, now, today, proposal.Id);

        await repository.AddProposalAsync(proposal, ct);
        await audit.RecordAsync(AuditAction.SolarFigureProposed, proposal.Id, $"{proposal.Target.Id}: {Shown(proposal)}", ct);
        return workbench.Describe(proposal, current, today, withImpact: true);
    }

    private static DateOnly ConsultedOn(SolarFigureVersion version, SolarFigureTarget target) =>
        target.IsAid ? version.Aids[target.Id].ConsultedOn : version.Values[target.Id].ConsultedOn;

    private static string Shown(SolarFigureProposal proposal) =>
        proposal.Target.TakesDate
            ? proposal.Date!.Value.ToString("yyyy-MM-dd")
            : proposal.Number!.Value.ToString(System.Globalization.CultureInfo.InvariantCulture);
}

public sealed class ApproveSolarProposalHandler(
    SolarFiguresWorkbench workbench, ISolarFigureRepository repository, ISolarFiguresReader reader, ICurrentActor currentActor,
    IAuditTrail audit, TimeProvider clock) : ICommandHandler<ApproveSolarProposalCommand, int>
{
    public async Task<Result<int>> HandleAsync(ApproveSolarProposalCommand command, CancellationToken ct = default)
    {
        var actor = await currentActor.GetAsync(ct);
        if (actor.Kind != ActorKind.User || await workbench.NameOfAsync(actor) is not { } name)
            return SolarFiguresDecision.OnlyPeople;

        var proposal = await repository.GetProposalAsync(command.Id, ct);
        if (proposal is null)
            return Error.NotFound("La propuesta no existe.");
        if (proposal.Status != SolarProposalStatus.Pending)
            return Error.Conflict("Esta propuesta ya está resuelta.");

        var now = clock.GetUtcNow().UtcDateTime;
        var current = await workbench.LatestAsync(ct);
        // Se aplica a la última versión, no a la que había al proponer: así no se pierde lo aprobado entre medias.
        var next = workbench.Apply(current, proposal.Change, name, now, SolarCalendar.Today(clock), proposal.Id);
        if (!await repository.TryAppendVersionAsync(next.Version, ct))
            return SolarFiguresDecision.Conflict;

        proposal.Approve(name, now, next.Version.Number);
        await repository.UpdateProposalAsync(proposal, ct);
        foreach (var other in (await repository.GetPendingProposalsAsync(ct)).Where(p => p.Target == proposal.Target))
        {
            other.Supersede(name, now, next.Version.Number);
            await repository.UpdateProposalAsync(other, ct);
        }

        reader.Use(next);
        await audit.RecordAsync(
            AuditAction.SolarProposalApproved, proposal.Id, $"Versión {next.Version.Number}: {next.Version.Change}", ct);
        return next.Version.Number;
    }
}

public sealed class RejectSolarProposalHandler(
    SolarFiguresWorkbench workbench, ISolarFigureRepository repository, ICurrentActor currentActor, IAuditTrail audit, TimeProvider clock)
    : ICommandHandler<RejectSolarProposalCommand, Unit>
{
    public async Task<Result<Unit>> HandleAsync(RejectSolarProposalCommand command, CancellationToken ct = default)
    {
        var actor = await currentActor.GetAsync(ct);
        if (actor.Kind != ActorKind.User || await workbench.NameOfAsync(actor) is not { } name)
            return SolarFiguresDecision.OnlyPeople;

        var proposal = await repository.GetProposalAsync(command.Id, ct);
        if (proposal is null)
            return Error.NotFound("La propuesta no existe.");
        if (proposal.Status != SolarProposalStatus.Pending)
            return Error.Conflict("Esta propuesta ya está resuelta.");

        proposal.Reject(name, clock.GetUtcNow().UtcDateTime, command.Note);
        await repository.UpdateProposalAsync(proposal, ct);
        await audit.RecordAsync(AuditAction.SolarProposalRejected, proposal.Id, proposal.Target.Id, ct);
        return Unit.Value;
    }
}

public sealed class SignSolarFiguresHandler(
    SolarFiguresWorkbench workbench, ISolarFigureRepository repository, ISolarFiguresReader reader, ICurrentActor currentActor,
    IAuditTrail audit, TimeProvider clock) : ICommandHandler<SignSolarFiguresCommand, int>
{
    public async Task<Result<int>> HandleAsync(SignSolarFiguresCommand command, CancellationToken ct = default)
    {
        var actor = await currentActor.GetAsync(ct);
        if (actor.Kind != ActorKind.User || await workbench.NameOfAsync(actor) is not { } name)
            return SolarFiguresDecision.OnlyPeople;
        if (!command.Confirmed)
            return Error.Validation("Confirma que has contrastado cada cifra con su fuente.", nameof(command.Confirmed));

        var current = await workbench.LatestAsync(ct);
        if (current.Version.Number != command.BaseNumber)
            return SolarFiguresDecision.Conflict;

        var signed = current.Version.Sign(name, clock.GetUtcNow().UtcDateTime, SolarCalendar.Today(clock));
        var next = new SolarFiguresSnapshot(signed, workbench.Compose(signed));
        if (!await repository.TryAppendVersionAsync(signed, ct))
            return SolarFiguresDecision.Conflict;

        reader.Use(next);
        await audit.RecordAsync(AuditAction.SolarFiguresSigned, signed.Id, $"Versión {signed.Number}", ct);
        return signed.Number;
    }
}

internal static class SolarFiguresDecision
{
    /// <summary>Ninguna cifra llega al público sin una persona detrás (ADR-013).</summary>
    public static Error OnlyPeople => Error.Forbidden("Solo una persona puede aprobar, rechazar o firmar las cifras.");

    public static Error Conflict => Error.Conflict(
        "Las cifras han cambiado mientras las revisabas. Recarga la página y vuelve a revisarlas.");
}
