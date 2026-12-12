namespace Domain.Solar;

/// <summary>
/// Estimación de ahorro de una instalación solar. Función pura: las mismas respuestas, parámetros y datos
/// solares dan siempre el mismo resultado.
/// </summary>
public static class SolarEstimator
{
    /// <summary>
    /// Una propuesta, o dos (sin batería y con batería) si se pide comparar. Con un presupuesto que incluye la
    /// batería, la propuesta sin batería cuenta con el presupuesto menos la batería; si no llega al mínimo de un
    /// presupuesto, no hay con qué comparar y solo se devuelve la propuesta con batería.
    /// </summary>
    public static IReadOnlyList<SolarProposal> Estimate(SolarEstimateRequest request, SolarParameters parameters)
    {
        if (request.Battery == BatteryChoice.Without)
            return [Propose(request, parameters, battery: false)];

        var with = Propose(request, parameters, battery: true);
        var withoutRequest = request.Quote is { } quote
            ? request with { Quote = quote - BatteryCost(request, parameters) }
            : request;
        if (withoutRequest.Quote < SolarParameters.MinimumQuote)
            return [with];

        var without = Propose(withoutRequest, parameters, battery: false);
        with = with with { BatteryBreakEven = BreakEven(request, parameters, with, without) };
        if (with.Central.NetBenefit < without.Central.NetBenefit)
            with = with with { Warnings = with.Warnings.Append(SolarWarning.BatteryNotWorthwhile).ToHashSet() };

        return request.Battery == BatteryChoice.Compare ? [without, with] : [with];
    }

    private static SolarProposal Propose(SolarEstimateRequest request, SolarParameters parameters, bool battery)
    {
        var (panels, warnings) = ChoosePanels(request, parameters, battery);
        var central = Run(request, parameters, battery, panels, ScenarioFactors.Central);

        if (request.Property == PropertyType.Flat)
            warnings.Add(SolarWarning.SharedInstallation);
        if (central.Scenario.PaybackYears is null)
            warnings.Add(SolarWarning.NotRecovered);

        var aid = ApplyAids(request, parameters, battery, panels, central.Scenario);
        if (request.ClaimsAids && aid is null)
            warnings.Add(SolarWarning.NoAidAvailable);

        return new SolarProposal(
            battery,
            panels,
            panels * parameters.PanelKwp,
            Run(request, parameters, battery, panels, parameters.Prudent).Scenario,
            central.Scenario,
            Run(request, parameters, battery, panels, parameters.Favorable).Scenario,
            central.Months,
            central.Flow.Years,
            aid,
            warnings,
            Sensitivity(request, parameters, battery, panels),
            QuoteReference(request, parameters, battery, panels));
    }

    /// <summary>Número de placas con mayor beneficio neto; en empate, el menor.</summary>
    private static (int Panels, HashSet<SolarWarning> Warnings) ChoosePanels(
        SolarEstimateRequest request, SolarParameters parameters, bool battery)
    {
        if (request.Panels is { } chosen)
            return (chosen, []);

        var warnings = new HashSet<SolarWarning>();
        var panelKwh = request.Production.AnnualKwhPerKwp * (1 - request.ShadeLoss) * parameters.PanelKwp;
        var byConsumption = (int)Math.Min(int.MaxValue, Math.Floor(request.AnnualKwh / panelKwh));
        var limit = Math.Min(byConsumption, parameters.MaxPanels(request.Property));
        var roof = request.RoofAreaM2 is { } area ? parameters.PanelsThatFit(area) : int.MaxValue;

        if (limit < SolarParameters.MinPanels)
            return (SolarParameters.MinPanels, [SolarWarning.LowConsumption]);

        var best = Enumerable
            .Range(SolarParameters.MinPanels, Math.Max(1, Math.Min(limit, roof) - SolarParameters.MinPanels + 1))
            .Select(n => (Panels: n, Run(request, parameters, battery, n, ScenarioFactors.Central).Scenario.NetBenefit))
            .MaxBy(c => c.NetBenefit)
            .Panels;

        if (roof < limit && best == roof)
            warnings.Add(SolarWarning.RoofLimited);
        return (best, warnings);
    }

    private static (SolarScenario Scenario, IReadOnlyList<SolarMonth> Months, CashFlow Flow) Run(
        SolarEstimateRequest request, SolarParameters parameters, bool battery, int panels, ScenarioFactors factors)
    {
        var effectiveKwp = panels * parameters.PanelKwp * (1 - request.ShadeLoss) * factors.Production;
        var energyPrice = (request.EnergyPrice ?? parameters.EnergyPrice) * factors.Price * factors.EnergyPrice;
        var surplusPrice = (request.SurplusPrice ?? parameters.SurplusPrice) * factors.Price * factors.SurplusPrice;
        var storage = battery ? StorageOf(request, parameters) : null;

        var months = new SolarMonth[SolarProduction.MonthsPerYear];
        for (var month = 0; month < months.Length; month++)
        {
            var days = request.Production.Months[month];
            var consumption = request.Profile.DailyKwh(request.AnnualKwh, month);
            var energy = HourlyBalance.Month(days, effectiveKwp, consumption, storage);
            months[month] = new SolarMonth(
                energy.SelfConsumption + energy.GridImport,
                energy,
                MonthlySettlement.Settle(energy, energyPrice, surplusPrice));
        }

        var saving = months.Sum(m => m.Saving.Total);
        var investment = Investment(request, parameters, battery, panels, factors);
        var flow = CashFlow.Project(investment, saving, Assumptions(request, parameters, battery, panels));

        return (
            new SolarScenario(
                months.Sum(m => m.Energy.Production), months.Sum(m => m.Energy.SelfConsumption),
                investment, saving, flow.PaybackYears, flow.NetBenefit, flow.FirstPaybackYears, flow.SetbackYear),
            months,
            flow);
    }

    /// <summary>
    /// Presupuesto del visitante tal cual; si no, la referencia por el factor de coste del escenario. El precio de
    /// la batería que da el visitante no se mueve con ese factor: lo sabe, no lo estimamos.
    /// </summary>
    private static decimal Investment(
        SolarEstimateRequest request, SolarParameters parameters, bool battery, int panels, ScenarioFactors factors)
    {
        if (request.Quote is { } quote)
            return quote;

        var batteryCost = !battery ? 0
            : request.BatteryCost ?? parameters.BatteryCost * factors.Cost;
        return InstallationCost(parameters, panels) * factors.Cost + batteryCost;
    }

    private static decimal InstallationCost(SolarParameters parameters, int panels) =>
        parameters.InstallationFixedCost + parameters.InstallationCostPerKwp * panels * (decimal)parameters.PanelKwp;

    private static decimal BatteryCost(SolarEstimateRequest request, SolarParameters parameters) =>
        request.BatteryCost ?? parameters.BatteryCost;

    /// <summary>Parte del precio de la batería que cuesta cambiarla.</summary>
    private static decimal BatteryReplacementShare(SolarParameters parameters) =>
        parameters.BatteryReplacementCost / parameters.BatteryCost;

    private static Battery StorageOf(SolarEstimateRequest request, SolarParameters parameters) =>
        request.BatteryCapacityKwh is { } capacity
            ? parameters.Battery with { CapacityKwh = capacity }
            : parameters.Battery;

    private static CashFlowAssumptions Assumptions(
        SolarEstimateRequest request, SolarParameters parameters, bool battery, int panels)
    {
        var inverter = new Replacement(
            parameters.InverterReplacementYear,
            parameters.InverterReplacementCostPerKwp * panels * (decimal)parameters.PanelKwp);
        var replacements = battery
            ? new[]
            {
                inverter,
                new Replacement(
                    parameters.BatteryReplacementYear,
                    BatteryCost(request, parameters) * BatteryReplacementShare(parameters))
            }
            : [inverter];

        return new CashFlowAssumptions(
            SolarParameters.HorizonYears, parameters.Degradation, parameters.YearlyMaintenance, replacements);
    }

    /// <summary>
    /// El beneficio a 25 años baja una vez y la parte del cambio por cada euro que sube la batería, así que el
    /// precio con el que empata con la propuesta sin batería sale directo.
    /// </summary>
    private static decimal BreakEven(
        SolarEstimateRequest request, SolarParameters parameters, SolarProposal with, SolarProposal without)
    {
        var price = BatteryCost(request, parameters)
            + (with.Central.NetBenefit - without.Central.NetBenefit) / (1 + BatteryReplacementShare(parameters));
        return Math.Max(0, Math.Floor(price / 10) * 10);
    }

    /// <summary>Caso central con cada dato un 20 % peor y mejor, de uno en uno y con la misma instalación.</summary>
    private static IReadOnlyList<SolarSensitivity> Sensitivity(
        SolarEstimateRequest request, SolarParameters parameters, bool battery, int panels)
    {
        const decimal down = 1 - SolarSensitivity.Change, up = 1 + SolarSensitivity.Change;
        var central = ScenarioFactors.Central;
        var levers = new List<(SolarLever Lever, ScenarioFactors Worse, ScenarioFactors Better)>
        {
            (SolarLever.EnergyPrice, central with { EnergyPrice = down }, central with { EnergyPrice = up }),
            (SolarLever.Production, central with { Production = (double)down }, central with { Production = (double)up }),
            (SolarLever.SurplusPrice, central with { SurplusPrice = down }, central with { SurplusPrice = up })
        };
        if (request.Quote is null)
            levers.Add((SolarLever.Investment, central with { Cost = up }, central with { Cost = down }));

        return levers
            .Select(l => new SolarSensitivity(
                l.Lever,
                Run(request, parameters, battery, panels, l.Worse).Scenario,
                Run(request, parameters, battery, panels, l.Better).Scenario))
            .OrderByDescending(s => s.Better.NetBenefit - s.Worse.NetBenefit)
            .ThenBy(s => s.Lever)
            .ToList();
    }

    /// <summary>Lo que costaría esa misma instalación según nuestra referencia, del coste favorable al prudente.</summary>
    private static SolarQuoteReference? QuoteReference(
        SolarEstimateRequest request, SolarParameters parameters, bool battery, int panels)
    {
        if (request.Quote is not { } quote)
            return null;

        var installation = InstallationCost(parameters, panels);
        decimal Reference(decimal factor) =>
            installation * factor + (!battery ? 0 : request.BatteryCost ?? parameters.BatteryCost * factor);

        return new SolarQuoteReference(
            Reference(parameters.Favorable.Cost),
            Reference(parameters.Prudent.Cost),
            battery ? quote - BatteryCost(request, parameters) : quote);
    }

    private static SolarAidResult? ApplyAids(
        SolarEstimateRequest request, SolarParameters parameters, bool battery, int panels, SolarScenario central)
    {
        if (!request.ClaimsAids)
            return null;

        var aids = parameters.Aids.Where(a => a.AppliesTo(request.Property, request.Date)).ToList();
        if (aids.Count == 0)
            return null;

        var amount = aids.Sum(a => a.AmountFor(central.Investment));
        var flow = CashFlow.Project(
            central.Investment - amount, central.AnnualSaving, Assumptions(request, parameters, battery, panels));
        return new SolarAidResult(aids, amount, flow.PaybackYears);
    }
}
