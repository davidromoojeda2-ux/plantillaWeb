using System.ComponentModel;
using System.Globalization;
using Application.Common;
using Application.Solar;
using Domain.Entities;
using Domain.Solar;
using Microsoft.AspNetCore.Authorization;
using ModelContextProtocol;
using ModelContextProtocol.Server;

namespace paginaWeb.Mcp;

public sealed record SolarFigureItem(
    string Id, string Label, decimal Value, string Unit, bool? VatIncluded, string Source, string? Url, string ConsultedOn,
    int ReviewEveryDays, bool Stale);

/// <param name="Percent">De 0 a 100.</param>
public sealed record SolarAidItem(
    string Id, string Name, decimal Percent, decimal MaxBase, string From, string Until, IReadOnlyList<string> Properties,
    string Source, string Url, string ConsultedOn);

/// <summary>Efecto en el ejemplo de la página: ahorro del primer año y años para recuperar la inversión (nulo si no se recupera).</summary>
public sealed record SolarImpactItem(
    string Example, decimal CurrentAnnualSaving, decimal ProposedAnnualSaving, double? CurrentPaybackYears, double? ProposedPaybackYears);

/// <param name="Status">pendiente, aprobada, rechazada o sustituida.</param>
public sealed record SolarProposalItem(
    string Id, string Target, string Field, string Label, string? Current, string Proposed, string Source, string Url,
    string ConsultedOn, string Reason, string Status, string ProposedBy, string? DecisionNote, SolarImpactItem? Impact,
    string? ImpactError, string ReviewPath);

public sealed record SolarFiguresResult(
    int Version, string ParametersVersion, bool Signed, string? SignedBy, string? SignedOn,
    IReadOnlyList<SolarFigureItem> Values, IReadOnlyList<SolarAidItem> Aids, IReadOnlyList<SolarProposalItem> Pending, string ReviewPath);

/// <param name="Kind">sin-firma, dato-antiguo, ayuda-vence, ayuda-vencida o propuestas-pendientes.</param>
public sealed record SolarWarningItem(string Kind, string? Target, string Message);

public sealed record SolarHealthResult(
    int Version, bool Signed, string Today, IReadOnlyList<SolarWarningItem> Warnings, int PendingProposals, string ReviewPath);

/// <summary>Leer y vigilar las cifras de la calculadora (ADR-013).</summary>
[McpServerToolType]
[Authorize(Policy = ApiScopes.SolarRead)]
public sealed class SolarReadTools
{
    [McpServerTool(Name = "solar_parameters_get", Title = "Ver las cifras de la calculadora", ReadOnly = true, OpenWorld = false)]
    [Description("Cifras vigentes de la calculadora solar: cada valor con su unidad, fuente y fecha de consulta; las ayudas con su vigencia; y las propuestas pendientes. Los importes llevan IVA.")]
    public static async Task<SolarFiguresResult> Get(
        IQueryHandler<GetSolarFiguresQuery, SolarFiguresOverview> handler, CancellationToken ct = default)
    {
        var overview = (await handler.HandleAsync(new GetSolarFiguresQuery(), ct)).Unwrap();
        return new SolarFiguresResult(
            overview.Version, overview.ParametersVersion, overview.IsReviewed, overview.ReviewedBy, SolarFiguresMcp.Date(overview.ReviewedOn),
            overview.Values.Select(v => new SolarFigureItem(
                v.Id, v.Label, v.Value, v.Unit, v.VatIncluded, v.Source, v.Url, SolarFiguresMcp.Date(v.ConsultedOn)!, v.ReviewEveryDays, v.IsStale)).ToList(),
            overview.Aids.Select(a => new SolarAidItem(
                a.Id, a.Name, a.Percent, a.MaxBase, SolarFiguresMcp.Date(a.From)!, SolarFiguresMcp.Date(a.Until)!,
                a.Properties.Select(SolarFiguresMcp.Property).ToList(), a.Source, a.Url, SolarFiguresMcp.Date(a.ConsultedOn)!)).ToList(),
            overview.Pending.Select(SolarFiguresMcp.Proposal).ToList(),
            SolarFiguresMcp.ReviewPath);
    }

    [McpServerTool(Name = "solar_parameters_health", Title = "Revisar los avisos de las cifras", ReadOnly = true, OpenWorld = false)]
    [Description("Avisos de las cifras de la calculadora: sin firma, datos consultados hace demasiado (60 días los precios de la luz, un año el resto), ayudas que vencen en 60 días o ya vencidas y propuestas pendientes. Úsalo para decidir qué comprobar.")]
    public static async Task<SolarHealthResult> Health(
        IQueryHandler<GetSolarFiguresQuery, SolarFiguresOverview> handler, CancellationToken ct = default)
    {
        var overview = (await handler.HandleAsync(new GetSolarFiguresQuery(), ct)).Unwrap();
        return new SolarHealthResult(
            overview.Version, overview.IsReviewed, SolarFiguresMcp.Date(overview.Today)!,
            overview.Warnings.Select(w => new SolarWarningItem(SolarFiguresMcp.Kind(w.Kind), w.TargetId, w.Message)).ToList(),
            overview.Pending.Count, SolarFiguresMcp.ReviewPath);
    }
}

/// <summary>Proponer cifras. Nunca las aprueba ni las firma: eso lo hace una persona en el admin (ADR-013).</summary>
[McpServerToolType]
[Authorize(Policy = ApiScopes.SolarPropose)]
public sealed class SolarProposeTools
{
    [McpServerTool(Name = "solar_parameters_propose", Title = "Proponer una cifra de la calculadora", Destructive = false, OpenWorld = false)]
    [Description("Propone un dato nuevo con su fuente. Queda «En revisión» y no cambia la calculadora: una persona lo aprueba o lo rechaza en el admin. Para poner al día solo la fuente, propón el mismo valor con una consulta más reciente. Devuelve el efecto en el ejemplo de la página.")]
    public static async Task<SolarProposalItem> Propose(
        ICommandHandler<ProposeSolarFigureCommand, SolarProposalView> handler,
        [Description("Id del parámetro (como precioEnergia) o de la ayuda (como irpf-autoconsumo-vivienda), tal como los da solar_parameters_get.")] string target,
        [Description("valor para un parámetro; porcentaje, baseMaxima, desde o hasta para una ayuda.")] string field,
        [Description("De dónde sale el dato: organismo y documento, en pocas palabras.")] string source,
        [Description("Dirección https de la fuente.")] string url,
        [Description("Día en que consultaste la fuente, AAAA-MM-DD.")] string consultedOn,
        [Description("Por qué cambia, en una o dos frases.")] string reason,
        [Description("Valor nuevo para valor, porcentaje (de 0 a 100) o baseMaxima (€). Los importes llevan IVA.")] decimal? value = null,
        [Description("Fecha nueva para desde o hasta, AAAA-MM-DD.")] string? date = null,
        CancellationToken ct = default)
    {
        var command = new ProposeSolarFigureCommand(
            target, SolarFiguresMcp.Field(field), value, SolarFiguresMcp.ParseDate(date, nameof(date)), source, url,
            SolarFiguresMcp.ParseDate(consultedOn, nameof(consultedOn)), reason);
        return SolarFiguresMcp.Proposal((await handler.HandleAsync(command, ct)).Unwrap());
    }
}

internal static class SolarFiguresMcp
{
    public const string ReviewPath = "/admin/calculadora";

    private static readonly Dictionary<string, SolarFigureField> Fields = new(StringComparer.OrdinalIgnoreCase)
    {
        ["valor"] = SolarFigureField.Value,
        ["porcentaje"] = SolarFigureField.AidPercent,
        ["baseMaxima"] = SolarFigureField.AidMaxBase,
        ["desde"] = SolarFigureField.AidFrom,
        ["hasta"] = SolarFigureField.AidUntil
    };

    public static SolarFigureField Field(string? name) =>
        name is not null && Fields.TryGetValue(name.Trim(), out var field)
            ? field
            : throw new McpException("field debe ser valor, porcentaje, baseMaxima, desde o hasta.");

    public static string FieldName(SolarFigureField field) => Fields.First(f => f.Value == field).Key;

    public static DateOnly? ParseDate(string? value, string name) =>
        string.IsNullOrWhiteSpace(value) ? null
        : DateOnly.TryParseExact(value.Trim(), "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var date) ? date
        : throw new McpException($"{name} debe ser una fecha AAAA-MM-DD.");

    public static string? Date(DateOnly? date) => date?.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

    public static string Property(PropertyType property) => property switch
    {
        PropertyType.House => "casa",
        PropertyType.Flat => "piso",
        _ => "negocio"
    };

    public static string Kind(SolarFiguresWarningKind kind) => kind switch
    {
        SolarFiguresWarningKind.Unsigned => "sin-firma",
        SolarFiguresWarningKind.StaleSource => "dato-antiguo",
        SolarFiguresWarningKind.AidEnding => "ayuda-vence",
        SolarFiguresWarningKind.AidExpired => "ayuda-vencida",
        _ => "propuestas-pendientes"
    };

    public static SolarProposalItem Proposal(SolarProposalView p) => new(
        p.Id, p.TargetId, FieldName(p.Field), p.TargetLabel, Shown(p.CurrentNumber, p.CurrentDate), Shown(p.Number, p.Date)!,
        p.Source, p.Url, Date(p.ConsultedOn)!, p.Reason, Status(p.Status), p.ProposedBy, p.DecisionNote,
        p.Impact is { } impact
            ? new SolarImpactItem(
                SolarCalculatorExample.Description, impact.CurrentAnnualSaving, impact.ProposedAnnualSaving,
                impact.CurrentPaybackYears, impact.ProposedPaybackYears)
            : null,
        p.ImpactError, ReviewPath);

    private static string? Shown(decimal? number, DateOnly? date) =>
        date is not null ? Date(date) : number?.ToString(CultureInfo.InvariantCulture);

    private static string Status(SolarProposalStatus status) => status switch
    {
        SolarProposalStatus.Pending => "pendiente",
        SolarProposalStatus.Approved => "aprobada",
        SolarProposalStatus.Rejected => "rechazada",
        _ => "sustituida"
    };
}
