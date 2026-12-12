using Application.Common;
using Domain.Solar;

namespace Application.Solar;

/// <summary>
/// Respuestas del visitante. Hace falta la factura o los kWh, no los dos. No se guardan ni se registran.
/// </summary>
public sealed record EstimateSolarSavingsQuery : IQuery<SolarEstimateDto>
{
    public required PropertyType Property { get; init; }

    /// <summary>Factura media mensual con impuestos.</summary>
    public decimal? MonthlyBill { get; init; }
    public double? AnnualKwh { get; init; }
    public required ConsumptionPattern Pattern { get; init; }

    public required string LocationId { get; init; }
    public required RoofPitch Pitch { get; init; }

    /// <summary>Obligatoria salvo en cubierta plana.</summary>
    public RoofOrientation? Orientation { get; init; }
    public required BatteryChoice Battery { get; init; }

    public decimal? ContractedKw { get; init; }
    public decimal? EnergyPrice { get; init; }
    public decimal? SurplusPrice { get; init; }
    public double? RoofAreaM2 { get; init; }
    public double ShadePercent { get; init; }
    public int? Panels { get; init; }
    public decimal? Quote { get; init; }
    public bool MeetsAidRequirements { get; init; }

    /// <summary>Precio de la batería instalada, con IVA. Solo cuenta si hay batería.</summary>
    public decimal? BatteryCost { get; init; }

    /// <summary>Capacidad útil de la batería. Exige su precio.</summary>
    public double? BatteryCapacityKwh { get; init; }
}

/// <summary>El día en la península: decide qué ayudas siguen vigentes y fecha el informe.</summary>
internal static class SolarCalendar
{
    private static readonly TimeZoneInfo Madrid = TimeZoneInfo.FindSystemTimeZoneById("Europe/Madrid");

    public static DateOnly Today(TimeProvider clock) =>
        DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(clock.GetUtcNow(), Madrid).DateTime);
}

public sealed class EstimateSolarSavingsHandler(
    ISolarProductionCatalog catalog, ISolarParametersSource parametersSource, TimeProvider clock)
    : IQueryHandler<EstimateSolarSavingsQuery, SolarEstimateDto>
{
    private const double MinAnnualKwh = 500;
    private const double MaxAnnualKwh = 50_000;

    public async Task<Result<SolarEstimateDto>> HandleAsync(EstimateSolarSavingsQuery query, CancellationToken ct = default) =>
        Estimate(query, await parametersSource.GetAsync(ct), catalog, SolarCalendar.Today(clock));

    /// <summary>Estimación con unas cifras concretas: las vigentes o las de una propuesta (ADR-013).</summary>
    internal static Result<SolarEstimateDto> Estimate(
        EstimateSolarSavingsQuery query, SolarParameterSet parameterSet, ISolarProductionCatalog catalog, DateOnly today)
    {
        var parameters = parameterSet.Values;

        if (Validate(query, parameters) is { } error)
            return error;

        var surface = query.Pitch == RoofPitch.Flat
            ? RoofSurface.FlatRoof
            : new RoofSurface(query.Pitch, query.Orientation!.Value);
        var location = catalog.Locations.FirstOrDefault(l => l.Id == query.LocationId);
        if (location is null || catalog.Find(location.Id, surface) is not { } production)
            return Invalid("Elige una provincia de la lista.", nameof(query.LocationId));

        var annualKwh = query.AnnualKwh ?? AnnualConsumption.FromMonthlyBill(
            query.MonthlyBill!.Value,
            parameters.FixedCostPerKwYear * (query.ContractedKw ?? parameters.DefaultContractedKw),
            query.EnergyPrice ?? parameters.EnergyPrice);
        if (annualKwh < MinAnnualKwh)
            return Invalid(
                "Con esa factura casi todo es parte fija. Revisa el importe o indica los kWh al año.", nameof(query.MonthlyBill));
        if (annualKwh > MaxAnnualKwh)
            return Invalid("El consumo supera lo que admite la calculadora.", nameof(query.MonthlyBill));

        var proposals = SolarEstimator.Estimate(
            new SolarEstimateRequest
            {
                Property = query.Property,
                AnnualKwh = annualKwh,
                Profile = parameterSet.Profiles[query.Pattern],
                Production = production,
                Battery = query.Battery,
                Date = today,
                ShadeLoss = query.ShadePercent / 100,
                RoofAreaM2 = query.RoofAreaM2,
                Panels = query.Panels,
                Quote = query.Quote,
                EnergyPrice = query.EnergyPrice,
                SurplusPrice = query.SurplusPrice,
                ClaimsAids = query.MeetsAidRequirements,
                BatteryCost = HasBattery(query) ? query.BatteryCost : null,
                BatteryCapacityKwh = HasBattery(query) ? query.BatteryCapacityKwh : null
            },
            parameters);

        return new SolarEstimateDto(
            SolarRounding.Kwh(annualKwh),
            location,
            proposals.Select(p => ToDto(p, query, parameters)).ToList(),
            parameterSet.Assumptions.Select(a => WithVisitorValue(a, query, parameters)).ToList(),
            catalog.Source,
            parameterSet.Version,
            parameterSet.IsReviewed);
    }

    private static Error? Validate(EstimateSolarSavingsQuery query, SolarParameters parameters)
    {
        if (!Enum.IsDefined(query.Property))
            return Invalid("Elige un tipo de inmueble.", nameof(query.Property));
        if (!Enum.IsDefined(query.Pattern))
            return Invalid("Elige cuándo gastas más electricidad.", nameof(query.Pattern));
        if (!Enum.IsDefined(query.Pitch))
            return Invalid("Elige la inclinación del tejado.", nameof(query.Pitch));
        if (query.Orientation is { } orientation ? !Enum.IsDefined(orientation) : query.Pitch != RoofPitch.Flat)
            return Invalid("Elige la orientación del tejado.", nameof(query.Orientation));
        if (!Enum.IsDefined(query.Battery))
            return Invalid("Elige una opción de batería.", nameof(query.Battery));

        if (query.MonthlyBill is null && query.AnnualKwh is null)
            return Invalid("Indica tu factura mensual o los kWh al año.", nameof(query.MonthlyBill));
        if (query.MonthlyBill is not null && query.AnnualKwh is not null)
            return Invalid("Indica la factura o los kWh, no los dos.", nameof(query.AnnualKwh));
        if (query.MonthlyBill is < 15 or > 1_000)
            return Invalid("La factura debe estar entre 15 € y 1.000 € al mes.", nameof(query.MonthlyBill));
        if (OutOfRange(query.AnnualKwh, MinAnnualKwh, MaxAnnualKwh))
            return Invalid("El consumo debe estar entre 500 y 50.000 kWh al año.", nameof(query.AnnualKwh));

        if (query.ContractedKw is < 1 or > 15)
            return Invalid("La potencia contratada debe estar entre 1 y 15 kW.", nameof(query.ContractedKw));
        if (query.EnergyPrice is < 0.05m or > 0.60m)
            return Invalid("El precio de la energía debe estar entre 0,05 y 0,60 €/kWh.", nameof(query.EnergyPrice));
        if (query.SurplusPrice is < 0 or > 0.30m)
            return Invalid("El pago por excedentes debe estar entre 0 y 0,30 €/kWh.", nameof(query.SurplusPrice));
        if (OutOfRange(query.ShadePercent, 0, 50))
            return Invalid("Las sombras deben estar entre el 0 % y el 50 %.", nameof(query.ShadePercent));

        if (OutOfRange(query.RoofAreaM2, 0, 1_000)
            || query.RoofAreaM2 is { } area && parameters.PanelsThatFit(area) < SolarParameters.MinPanels)
            return Invalid("En esa superficie no caben dos placas.", nameof(query.RoofAreaM2));

        if (query.Panels is { } panels)
        {
            if (panels < SolarParameters.MinPanels || panels > parameters.MaxPanels(query.Property))
                return Invalid(
                    $"El número de placas debe estar entre {SolarParameters.MinPanels} y {parameters.MaxPanels(query.Property)}.",
                    nameof(query.Panels));
            if (query.RoofAreaM2 is { } roof && panels > parameters.PanelsThatFit(roof))
                return Invalid("Esas placas no caben en la superficie indicada.", nameof(query.Panels));
        }

        if (query.Quote is not null)
        {
            if (query.Battery == BatteryChoice.Compare)
                return Invalid("Para usar tu presupuesto, elige con batería o sin batería.", nameof(query.Quote));
            if (query.Quote is < 500 or > 60_000)
                return Invalid("El presupuesto debe estar entre 500 € y 60.000 €.", nameof(query.Quote));
            if (query.Panels is null)
                return Invalid("Indica cuántas placas incluye tu presupuesto.", nameof(query.Panels));
        }

        if (!HasBattery(query))
            return null;
        if (query.BatteryCost is < 500 or > 20_000)
            return Invalid("El precio de la batería debe estar entre 500 € y 20.000 €.", nameof(query.BatteryCost));
        if (OutOfRange(query.BatteryCapacityKwh, 1, 30))
            return Invalid("La capacidad útil debe estar entre 1 y 30 kWh.", nameof(query.BatteryCapacityKwh));
        if (query.BatteryCapacityKwh is not null && query.BatteryCost is null)
            return Invalid("Indica también cuánto cuesta esa batería.", nameof(query.BatteryCost));
        if (query.BatteryCost >= query.Quote)
            return Invalid("La batería no puede costar lo mismo o más que todo el presupuesto.", nameof(query.BatteryCost));

        return null;
    }

    /// <summary>Con «Sin batería», el precio y la capacidad de la batería no se usan ni se validan.</summary>
    private static bool HasBattery(EstimateSolarSavingsQuery query) => query.Battery != BatteryChoice.Without;

    /// <summary>También rechaza NaN, que no cumple ninguna comparación.</summary>
    private static bool OutOfRange(double? value, double min, double max) =>
        value is { } number && !(number >= min && number <= max);

    private static Error Invalid(string message, string field) => Error.Validation(message, field);

    private static SolarAssumption WithVisitorValue(
        SolarAssumption assumption, EstimateSolarSavingsQuery query, SolarParameters parameters)
    {
        var battery = HasBattery(query);
        if (assumption.Id == SolarAssumptionIds.BatteryReplacementCost && battery && query.BatteryCost is { } cost)
            return assumption with
            {
                Value = Math.Round(parameters.BatteryReplacementCost * cost / parameters.BatteryCost, MidpointRounding.AwayFromZero),
                SourceName = "Proporcional al precio de la batería que has indicado",
                SourceUrl = null,
                CheckedOn = null
            };

        var value = assumption.Id switch
        {
            SolarAssumptionIds.EnergyPrice => query.EnergyPrice,
            SolarAssumptionIds.SurplusPrice => query.SurplusPrice,
            SolarAssumptionIds.ContractedKw => query.ContractedKw,
            SolarAssumptionIds.BatteryCost when battery => query.BatteryCost,
            SolarAssumptionIds.BatteryCapacity when battery => (decimal?)query.BatteryCapacityKwh,
            _ => null
        };
        return value is { } provided
            ? assumption with { Value = provided, ProvidedByVisitor = true, SourceName = null, SourceUrl = null, CheckedOn = null }
            : assumption;
    }

    private static SolarProposalDto ToDto(SolarProposal proposal, EstimateSolarSavingsQuery query, SolarParameters parameters) => new(
        proposal.HasBattery,
        proposal.Panels,
        Math.Round(proposal.Kwp, 2),
        ToDto(proposal.Prudent),
        ToDto(proposal.Central),
        ToDto(proposal.Favorable),
        proposal.Months.Select((month, index) => new SolarMonthDto(
            index + 1,
            SolarRounding.Kwh(month.ConsumptionKwh),
            SolarRounding.Kwh(month.Energy.Production),
            SolarRounding.Kwh(month.Energy.SelfConsumption),
            SolarRounding.Kwh(month.Energy.Surplus),
            SolarRounding.Kwh(month.Energy.GridImport),
            SolarRounding.Money(month.Saving.Total))).ToList(),
        proposal.Years.Select(year => year with
        {
            Net = SolarRounding.Money(year.Net),
            Balance = SolarRounding.Money(year.Balance)
        }).ToList(),
        proposal.Aid is { } aid
            ? new SolarAidDto(
                aid.Aids.Select(a => a.Name).ToList(), SolarRounding.Money(aid.Amount),
                SolarRounding.Years(aid.PaybackYears), aid.Aids.Min(a => a.ValidUntil))
            : null,
        proposal.Warnings.Order().ToList(),
        proposal.Sensitivity.Select(s => ToDto(s, LeverValue(s.Lever, proposal, query, parameters))).ToList(),
        proposal.QuoteReference is { } reference
            ? new SolarQuoteReferenceDto(
                SolarRounding.Saving(reference.Low), SolarRounding.Saving(reference.High), SolarRounding.Money(reference.WithoutBattery))
            : null,
        proposal.HasBattery ? query.BatteryCost ?? parameters.BatteryCost : null,
        proposal.BatteryBreakEven);

    private static SolarSensitivityDto ToDto(SolarSensitivity sensitivity, decimal value)
    {
        var (down, up) = (1 - SolarSensitivity.Change, 1 + SolarSensitivity.Change);
        var (worse, better) = sensitivity.Lever == SolarLever.Investment ? (up, down) : (down, up);
        return new SolarSensitivityDto(
            sensitivity.Lever, value, Round(value * worse), Round(value * better), ToDto(sensitivity.Worse), ToDto(sensitivity.Better));

        decimal Round(decimal amount) => sensitivity.Lever switch
        {
            SolarLever.Production => Math.Round(amount, MidpointRounding.AwayFromZero),
            SolarLever.Investment => SolarRounding.Money(amount),
            _ => Math.Round(amount, 4, MidpointRounding.AwayFromZero)
        };
    }

    /// <summary>Valor del caso central del dato que se mueve, en sus unidades: €/kWh, kWh al año o euros.</summary>
    private static decimal LeverValue(
        SolarLever lever, SolarProposal proposal, EstimateSolarSavingsQuery query, SolarParameters parameters) => lever switch
    {
        SolarLever.EnergyPrice => query.EnergyPrice ?? parameters.EnergyPrice,
        SolarLever.SurplusPrice => query.SurplusPrice ?? parameters.SurplusPrice,
        SolarLever.Production => (decimal)SolarRounding.Kwh(proposal.Central.ProductionKwh),
        SolarLever.Investment => SolarRounding.Money(proposal.Central.Investment),
        _ => throw new ArgumentOutOfRangeException(nameof(lever), lever, "Dato sin valor.")
    };

    private static SolarScenarioDto ToDto(SolarScenario scenario) => new(
        SolarRounding.Kwh(scenario.ProductionKwh),
        SolarRounding.Kwh(scenario.SelfConsumptionKwh),
        SolarRounding.Money(scenario.Investment),
        SolarRounding.Saving(scenario.AnnualSaving),
        SolarRounding.Years(scenario.PaybackYears),
        SolarRounding.Saving(scenario.NetBenefit),
        SolarRounding.Years(scenario.FirstPaybackYears),
        scenario.SetbackYear);
}
