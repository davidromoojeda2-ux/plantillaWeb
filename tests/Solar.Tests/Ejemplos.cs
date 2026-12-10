using Domain.Solar;

namespace Solar.Tests;

/// <summary>Datos redondos para las pruebas: no dependen de los precios ni las curvas reales.</summary>
internal static class Ejemplos
{
    public static readonly ConsumptionProfile CurvaPlana = new(Enumerable.Repeat(1.0, 24).ToArray(), Enumerable.Repeat(1.0, 12).ToArray());

    /// <summary>Tres días por mes con sol de 9 a 17 h; 1.460 kWh por kWp al año.</summary>
    public static SolarProduction Produccion()
    {
        int[] dias = [31, 28, 31, 30, 31, 30, 31, 31, 30, 31, 30, 31];
        return new SolarProduction(dias
            .Select(d => (IReadOnlyList<TypicalDay>)new[] { 0.2, 0.5, 0.8 }.Select(v => new TypicalDay(d / 3.0, Sol(v))).ToList())
            .ToList());

        static double[] Sol(double kwh) => Enumerable.Range(0, 24).Select(h => h is >= 9 and < 17 ? kwh : 0).ToArray();
    }

    public static SolarParameters Parametros() => new()
    {
        EnergyPrice = 0.20m,
        SurplusPrice = 0.06m,
        FixedCostPerKwYear = 60m,
        DefaultContractedKw = 4m,
        InstallationFixedCost = 1000m,
        InstallationCostPerKwp = 1000m,
        BatteryCost = 4000m,
        Battery = new Battery(5, 2.5, 0.9),
        PanelKwp = 0.45,
        PanelAreaM2 = 2.5,
        MaxKwp = 15,
        MaxPanelsPerProperty = new Dictionary<PropertyType, int> { [PropertyType.Flat] = 4 },
        YearlyMaintenance = 30m,
        Degradation = 0.005m,
        InverterReplacementYear = 13,
        InverterReplacementCostPerKwp = 150m,
        BatteryReplacementYear = 13,
        BatteryReplacementCost = 3000m,
        Prudent = new ScenarioFactors(0.90, 0.85m, 1.15m),
        Favorable = new ScenarioFactors(1.05, 1.15m, 0.90m),
        Aids = [new SolarAid("irpf", "Deducción", 0.10m, 5000m, new DateOnly(2026, 1, 1), new DateOnly(2026, 12, 31), [PropertyType.House])]
    };

    public static SolarEstimateRequest Peticion() => new()
    {
        Property = PropertyType.House,
        AnnualKwh = 3600,
        Profile = CurvaPlana,
        Production = Produccion(),
        Battery = BatteryChoice.Without,
        Date = new DateOnly(2026, 12, 10)
    };
}
