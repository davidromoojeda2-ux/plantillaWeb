namespace Domain.Solar;

/// <summary>Batería: capacidad útil, potencia de carga y descarga, y rendimiento de ida y vuelta (0 a 1).</summary>
public sealed record Battery(double CapacityKwh, double PowerKw, double RoundTripEfficiency);

/// <summary>Energía de un mes en kWh. <c>Production = SelfConsumption + Surplus + BatteryLoss</c>.</summary>
public sealed record MonthEnergy(
    double Production, double SelfConsumption, double Surplus, double GridImport, double BatteryLoss);

/// <summary>Balance hora a hora de los días tipo de un mes.</summary>
public static class HourlyBalance
{
    public static MonthEnergy Month(
        IReadOnlyList<TypicalDay> days, double kwp, IReadOnlyList<double> hourlyConsumption, Battery? battery)
    {
        double production = 0, self = 0, surplus = 0, grid = 0, loss = 0;

        foreach (var day in days)
        {
            var result = battery is null
                ? RunDay(day.KwhPerKwp, kwp, hourlyConsumption, null, 0)
                : RunSteadyDay(day.KwhPerKwp, kwp, hourlyConsumption, battery);

            production += result.Production * day.Days;
            self += result.Self * day.Days;
            surplus += result.Surplus * day.Days;
            grid += result.Grid * day.Days;
            loss += result.Loss * day.Days;
        }

        return new MonthEnergy(production, self, surplus, grid, loss);
    }

    /// <summary>
    /// Día que empieza y acaba con la misma carga, para no crear ni perder energía entre días. Un día
    /// repetido acaba pasando por «vacía» o por «llena»: la segunda vuelta desde ese extremo ya es estable.
    /// </summary>
    private static DayResult RunSteadyDay(
        IReadOnlyList<double> production, double kwp, IReadOnlyList<double> consumption, Battery battery)
    {
        var fromEmpty = RunDay(production, kwp, consumption, battery, 0);
        var steady = RunDay(production, kwp, consumption, battery, fromEmpty.FinalCharge);
        if (Math.Abs(steady.FinalCharge - fromEmpty.FinalCharge) < 1e-9)
            return steady;

        var fromFull = RunDay(production, kwp, consumption, battery, battery.CapacityKwh);
        return RunDay(production, kwp, consumption, battery, fromFull.FinalCharge);
    }

    private static DayResult RunDay(
        IReadOnlyList<double> production, double kwp, IReadOnlyList<double> consumption, Battery? battery, double charge)
    {
        double produced = 0, self = 0, surplus = 0, grid = 0, loss = 0;

        for (var hour = 0; hour < SolarProduction.HoursPerDay; hour++)
        {
            var generated = production[hour] * kwp;
            var direct = Math.Min(generated, consumption[hour]);
            var excess = generated - direct;
            var deficit = consumption[hour] - direct;

            if (battery is not null)
            {
                var room = (battery.CapacityKwh - charge) / battery.RoundTripEfficiency;
                var charged = Math.Min(Math.Min(excess, battery.PowerKw), room);
                charge += charged * battery.RoundTripEfficiency;
                excess -= charged;
                loss += charged * (1 - battery.RoundTripEfficiency);

                var discharged = Math.Min(Math.Min(deficit, battery.PowerKw), charge);
                charge -= discharged;
                deficit -= discharged;
                direct += discharged;
            }

            produced += generated;
            self += direct;
            surplus += excess;
            grid += deficit;
        }

        return new DayResult(produced, self, surplus, grid, loss, charge);
    }

    private readonly record struct DayResult(
        double Production, double Self, double Surplus, double Grid, double Loss, double FinalCharge);
}
