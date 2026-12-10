namespace Domain.Solar;

/// <summary>
/// Estimación de ahorro de una instalación solar. Función pura: las mismas respuestas, parámetros y datos
/// solares dan siempre el mismo resultado.
/// </summary>
public static class SolarEstimator
{
    /// <summary>Una propuesta, o dos (sin batería y con batería) si se pide comparar.</summary>
    public static IReadOnlyList<SolarProposal> Estimate(SolarEstimateRequest request, SolarParameters parameters)
    {
        var without = Propose(request, parameters, battery: false);
        if (request.Battery == BatteryChoice.Without)
            return [without];

        var with = Propose(request, parameters, battery: true);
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

        return new SolarProposal(
            battery,
            panels,
            panels * parameters.PanelKwp,
            Run(request, parameters, battery, panels, parameters.Prudent).Scenario,
            central.Scenario,
            Run(request, parameters, battery, panels, parameters.Favorable).Scenario,
            central.Months,
            central.Flow.Years,
            ApplyAids(request, parameters, battery, panels, central.Scenario),
            warnings);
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
        var energyPrice = (request.EnergyPrice ?? parameters.EnergyPrice) * factors.Price;
        var surplusPrice = (request.SurplusPrice ?? parameters.SurplusPrice) * factors.Price;

        var months = new SolarMonth[SolarProduction.MonthsPerYear];
        for (var month = 0; month < months.Length; month++)
        {
            var days = request.Production.Months[month];
            var consumption = request.Profile.DailyKwh(request.AnnualKwh, month);
            var energy = HourlyBalance.Month(days, effectiveKwp, consumption, battery ? parameters.Battery : null);
            months[month] = new SolarMonth(
                energy.SelfConsumption + energy.GridImport,
                energy,
                MonthlySettlement.Settle(energy, energyPrice, surplusPrice));
        }

        var saving = months.Sum(m => m.Saving.Total);
        var investment = Investment(request, parameters, battery, panels, factors);
        var flow = CashFlow.Project(investment, saving, Assumptions(parameters, battery, panels));

        return (
            new SolarScenario(
                months.Sum(m => m.Energy.Production), months.Sum(m => m.Energy.SelfConsumption),
                investment, saving, flow.PaybackYears, flow.NetBenefit),
            months,
            flow);
    }

    private static decimal Investment(
        SolarEstimateRequest request, SolarParameters parameters, bool battery, int panels, ScenarioFactors factors)
    {
        if (request.Quote is { } quote)
            return quote;

        var installation = parameters.InstallationFixedCost
            + parameters.InstallationCostPerKwp * panels * (decimal)parameters.PanelKwp;
        return (installation + (battery ? parameters.BatteryCost : 0)) * factors.Cost;
    }

    private static CashFlowAssumptions Assumptions(SolarParameters parameters, bool battery, int panels)
    {
        var inverter = new Replacement(
            parameters.InverterReplacementYear,
            parameters.InverterReplacementCostPerKwp * panels * (decimal)parameters.PanelKwp);
        var replacements = battery
            ? new[] { inverter, new Replacement(parameters.BatteryReplacementYear, parameters.BatteryReplacementCost) }
            : [inverter];

        return new CashFlowAssumptions(
            SolarParameters.HorizonYears, parameters.Degradation, parameters.YearlyMaintenance, replacements);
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
            central.Investment - amount, central.AnnualSaving, Assumptions(parameters, battery, panels));
        return new SolarAidResult(aids, amount, flow.PaybackYears);
    }
}
