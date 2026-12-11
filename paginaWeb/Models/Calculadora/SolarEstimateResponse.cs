using Application.Solar;

namespace paginaWeb.Models.Calculadora;

/// <summary>
/// Resultado listo para pintar: los textos ya llevan formato español y las series de los gráficos van
/// como números. Su copia en TypeScript es <c>Scripts/calculadora/contract.ts</c>.
/// </summary>
public sealed record SolarEstimateResponse(
    string Intro,
    IReadOnlyList<SolarProposalResponse> Proposals,
    IReadOnlyList<SolarAssumptionResponse> Assumptions,
    string Attribution,
    string AttributionUrl,
    string Disclaimer,
    string Summary)
{
    public static SolarEstimateResponse From(SolarEstimateDto estimate, EstimateSolarSavingsQuery answers)
    {
        var intro = $"Para un consumo de {SolarTexts.Number(estimate.AnnualKwh, "kWh")} al año en {estimate.Location.Province}. "
            + $"El sol se calcula en {estimate.Location.Town}, que representa a toda la provincia.";
        var proposals = estimate.Proposals.Select(p => SolarProposalResponse.From(p, estimate, answers)).ToList();

        return new SolarEstimateResponse(
            intro,
            proposals,
            estimate.Assumptions.Select(SolarAssumptionResponse.From).ToList(),
            estimate.ProductionSource.Attribution,
            estimate.ProductionSource.Url,
            SolarTexts.Disclaimer,
            SummaryOf(intro, proposals));
    }

    /// <summary>Texto de «Copiar resumen».</summary>
    private static string SummaryOf(string intro, IEnumerable<SolarProposalResponse> proposals) => string.Join("\n\n",
    [
        $"Estimación solar de {SiteBrand.Name}\n{intro}",
        .. proposals.Select(p => string.Join('\n',
            $"{p.Title}: {p.Panels} ({p.Size})",
            $"Inversión: {p.Investment}. {p.InvestmentNote}",
            $"Ahorro al año: {p.Saving}. {p.SavingNote}",
            $"Amortización: {p.Payback}. {p.PaybackNote}")),
        SolarTexts.Disclaimer
    ]);
}

public sealed record SolarProposalResponse(
    string Title,
    bool HasBattery,
    string Size,
    string Panels,
    string Investment,
    string InvestmentNote,
    string Saving,
    string SavingNote,
    string Payback,
    string PaybackNote,
    string Coverage,
    int CoveragePercent,
    SolarAidResponse? Aid,
    IReadOnlyList<string> Warnings,
    IReadOnlyList<SolarMonthResponse> Months,
    IReadOnlyList<SolarYearResponse> Years)
{
    public static SolarProposalResponse From(SolarProposalDto proposal, SolarEstimateDto estimate, EstimateSolarSavingsQuery answers)
    {
        var (payback, paybackNote) = SolarTexts.Payback(proposal.Prudent, proposal.Central, proposal.Favorable);
        var coverage = (int)Math.Round(proposal.Central.SelfConsumptionKwh / estimate.AnnualKwh * 100);

        return new SolarProposalResponse(
            proposal.HasBattery ? "Con batería" : "Sin batería",
            proposal.HasBattery,
            SolarTexts.Number(proposal.Kwp, "kWp"),
            SolarTexts.Number(proposal.Panels, "placas"),
            SolarTexts.Euros(proposal.Central.Investment),
            answers.Quote is null ? "IVA incluido, antes de ayudas" : "Dato tuyo: el presupuesto que has recibido",
            SolarTexts.Range(proposal.Prudent.AnnualSaving, proposal.Favorable.AnnualSaving),
            $"Caso central: {SolarTexts.Euros(proposal.Central.AnnualSaving)} al año",
            payback,
            paybackNote,
            $"Cubrirías con el sol el {SolarTexts.Number(coverage, "%")} de tu consumo",
            coverage,
            proposal.Aid is { } aid ? SolarAidResponse.From(aid) : null,
            proposal.Warnings.Select(SolarTexts.Warning).ToList(),
            proposal.Months.Select(SolarMonthResponse.From).ToList(),
            SolarYearResponse.From(proposal, estimate.Assumptions));
    }
}

public sealed record SolarAidResponse(string Name, string Amount, string Payback, string Validity)
{
    public static SolarAidResponse From(SolarAidDto aid) => new(
        string.Join(" y ", aid.Names),
        $"Hasta {SolarTexts.Euros(aid.Amount)}",
        aid.PaybackYears is { } years
            ? $"Con la ayuda, el caso central se recupera en {SolarTexts.Number(years, "años")}."
            : "Ni con la ayuda se recupera la inversión en el caso central.",
        $"Vigente hasta el {SolarTexts.Date(aid.ValidUntil)}. Comprueba los requisitos antes de contar con ella.");
}

public sealed record SolarMonthResponse(string Name, double Production, double Consumption, string ProductionText, string ConsumptionText)
{
    public static SolarMonthResponse From(SolarMonthDto month) => new(
        SolarTexts.MonthName(month.Month),
        month.ProductionKwh,
        month.ConsumptionKwh,
        SolarTexts.Number(month.ProductionKwh, "kWh"),
        SolarTexts.Number(month.ConsumptionKwh, "kWh"));
}

/// <param name="Note">Cambio de equipo pagado ese año: explica las caídas del saldo.</param>
public sealed record SolarYearResponse(int Year, decimal Balance, string BalanceText, string? Note)
{
    /// <summary>Empieza en el año 0, recién pagada la instalación.</summary>
    public static IReadOnlyList<SolarYearResponse> From(SolarProposalDto proposal, IReadOnlyList<SolarAssumption> assumptions)
    {
        var inverter = YearOf(SolarAssumptionIds.InverterReplacementYear);
        var battery = proposal.HasBattery ? YearOf(SolarAssumptionIds.BatteryReplacementYear) : null;

        return
        [
            At(0, -proposal.Central.Investment, "Pagas la instalación"),
            .. proposal.Years.Select(y => At(y.Year, y.Balance, NoteOf(y.Year)))
        ];

        static SolarYearResponse At(int year, decimal balance, string? note) => new(year, balance, SolarTexts.Euros(balance), note);

        int? YearOf(string id) => (int?)assumptions.FirstOrDefault(a => a.Id == id)?.Value;

        string? NoteOf(int year) => (year == inverter, year == battery) switch
        {
            (true, true) => "Cambio de inversor y batería",
            (true, false) => "Cambio de inversor",
            (false, true) => "Cambio de batería",
            _ => null
        };
    }
}

public sealed record SolarAssumptionResponse(string Label, string Value, string Source, string? SourceUrl)
{
    public static SolarAssumptionResponse From(SolarAssumption assumption) => new(
        assumption.Label,
        SolarTexts.AssumptionValue(assumption.Value, assumption.Unit) + (assumption.VatIncluded is true ? ", IVA incluido" : string.Empty),
        assumption.ProvidedByVisitor
            ? "Dato tuyo"
            : assumption.CheckedOn is { } checkedOn ? $"{assumption.SourceName}. Consultado el {SolarTexts.Date(checkedOn)}" : assumption.SourceName ?? string.Empty,
        assumption.SourceUrl);
}
