using Application.Common;
using Application.Solar.Presentation;
using Domain.Solar;

namespace Application.Solar;

/// <summary>Informe en PDF. Solo recibe respuestas: las cifras se calculan aquí, nunca llegan del navegador.</summary>
/// <param name="CalculatorUrl">Dirección pública de la calculadora, que se imprime en cada página.</param>
public sealed record GenerateSolarReportQuery(EstimateSolarSavingsQuery Answers, string CalculatorUrl) : IQuery<SolarReportFile>;

public sealed record SolarReportFile(string Name, byte[] Content);

/// <summary>Dibuja el informe. No calcula ni redacta: todo le llega escrito.</summary>
public interface ISolarReportRenderer
{
    byte[] Render(SolarReportContent content);
}

/// <param name="IsPreview">Cifras sin firmar: se avisa en cada página.</param>
/// <param name="Review">Quién revisó las cifras y cuándo; nulo si nadie lo ha hecho.</param>
public sealed record SolarReportContent(
    SolarEstimateResponse Estimate,
    IReadOnlyList<SolarReportAnswer> Answers,
    IReadOnlyList<SolarReportAssumption> Assumptions,
    IReadOnlyList<string> InstallerQuestions,
    string IssuedOn,
    string ParametersVersion,
    string CalculatorUrl,
    bool IsPreview,
    string? Review);

public sealed record SolarReportAnswer(string Label, string Value);

/// <param name="CheckedOn">Fecha corta, en su propia columna; nula si el dato es del visitante.</param>
public sealed record SolarReportAssumption(string Label, string Value, string Source, string? SourceUrl, string? CheckedOn);

public sealed class GenerateSolarReportHandler(
    SolarCalculatorAvailability availability,
    IQueryHandler<EstimateSolarSavingsQuery, SolarEstimateDto> estimateSavings,
    ISolarReportRenderer renderer,
    TimeProvider clock) : IQueryHandler<GenerateSolarReportQuery, SolarReportFile>
{
    private static readonly string[] InstallerQuestions =
    [
        "¿Cuántos kWh al año producirá en mi tejado y qué pasa si produce menos?",
        "¿Qué incluye el precio: estructura, protecciones, legalización e IVA?",
        "¿Qué garantía tienen las placas, el inversor, la batería y la mano de obra?",
        "¿Quién tramita la compensación de excedentes y las ayudas?",
        "¿Qué mantenimiento necesita y cuánto cuesta al año?"
    ];

    public async Task<Result<SolarReportFile>> HandleAsync(GenerateSolarReportQuery query, CancellationToken ct = default)
    {
        var status = await availability.GetCurrentAsync(ct);
        if (!status.IsAvailable)
            return Error.NotFound("La calculadora no está disponible.");

        var result = await estimateSavings.HandleAsync(query.Answers, ct);
        if (result.IsFailure)
            return result.Error!;

        var estimate = result.Value;
        var today = SolarCalendar.Today(clock);
        var page = SolarEstimateResponse.From(estimate, query.Answers);
        // El informe es de un resultado concreto: sin batería, sus supuestos sobran.
        var battery = estimate.Proposals.Any(p => p.HasBattery);
        var content = new SolarReportContent(
            page,
            AnswersOf(query.Answers, estimate.Location),
            estimate.Assumptions.Zip(page.Assumptions, (a, shown) => (a.Id, Shown: new SolarReportAssumption(
                    shown.Label, shown.Value, a.ProvidedByVisitor ? shown.Source : a.SourceName ?? string.Empty, a.SourceUrl,
                    a.CheckedOn is { } checkedOn ? SolarTexts.ShortDate(checkedOn) : null)))
                .Where(a => battery || !SolarAssumptionIds.BatteryOnly.Contains(a.Id))
                .Select(a => a.Shown)
                .ToList(),
            InstallerQuestions,
            SolarTexts.Date(today),
            estimate.ParametersVersion,
            query.CalculatorUrl,
            status.IsPreview,
            status is { ReviewedBy: { } person, ReviewedOn: { } date } ? $"Cifras revisadas por {person} el {SolarTexts.Date(date)}." : null);

        return new SolarReportFile($"estimacion-solar-{today:yyyy-MM-dd}.pdf", renderer.Render(content));
    }

    private static List<SolarReportAnswer> AnswersOf(EstimateSolarSavingsQuery answers, SolarLocation location)
    {
        var list = new List<SolarReportAnswer>();

        Add("Tipo de inmueble", SolarTexts.Name(answers.Property));
        Add("Factura de luz al mes", answers.MonthlyBill is { } bill ? SolarTexts.Amount(bill) : null);
        Add("Consumo al año", answers.AnnualKwh is { } kwh ? SolarTexts.Number(kwh, "kWh") : null);
        Add("Cuándo gastas más", SolarTexts.Name(answers.Pattern));
        Add("Provincia", location.Province);
        Add("Inclinación del tejado", SolarTexts.Name(answers.Pitch));
        Add("Orientación", answers.Pitch != RoofPitch.Flat && answers.Orientation is { } orientation ? SolarTexts.Name(orientation) : null);
        Add("Batería", SolarTexts.Name(answers.Battery));
        Add("Potencia contratada", answers.ContractedKw is { } kw ? SolarTexts.Number((double)kw, "kW") : null);
        Add("Precio de la energía", answers.EnergyPrice is { } price ? SolarTexts.AssumptionValue(price, "€/kWh") : null);
        Add("Pago por excedentes", answers.SurplusPrice is { } surplus ? SolarTexts.AssumptionValue(surplus, "€/kWh") : null);
        Add("Superficie libre", answers.RoofAreaM2 is { } area ? SolarTexts.Number(area, "m²") : null);
        Add("Sombras", answers.ShadePercent > 0 ? SolarTexts.Number(answers.ShadePercent, "%") : null);
        Add("Número de placas", answers.Panels is { } panels ? SolarTexts.Number(panels, "placas") : null);
        Add("Presupuesto recibido", answers.Quote is { } quote ? SolarTexts.Amount(quote) : null);
        var battery = answers.Battery != BatteryChoice.Without;
        Add("Precio de la batería", battery && answers.BatteryCost is { } cost ? SolarTexts.Amount(cost) : null);
        Add("Capacidad útil de la batería", battery && answers.BatteryCapacityKwh is { } capacity ? SolarTexts.Number(capacity, "kWh") : null);
        Add("Requisitos de las ayudas", answers.MeetsAidRequirements ? "Los cumples" : null);
        return list;

        void Add(string label, string? value)
        {
            if (value is not null)
                list.Add(new SolarReportAnswer(label, value));
        }
    }
}
