using System.Globalization;
using Domain.Solar;

namespace Application.Solar.Presentation;

/// <summary>Frases y formatos del resultado. Reciben cifras ya redondeadas y no las vuelven a redondear.</summary>
public static class SolarTexts
{
    public const string SiteName = "unautonomo";

    public const string Disclaimer =
        "Es una estimación, no un presupuesto ni asesoramiento financiero. Antes de decidir, pide a un instalador un estudio de tu tejado.";

    /// <summary>Espacio duro: la cifra y su unidad no se separan en dos líneas.</summary>
    private const char Nbsp = ' ';

    private static readonly CultureInfo Spanish = CultureInfo.GetCultureInfo("es-ES");

    public static string Euros(decimal amount) => $"{amount.ToString("N0", Spanish)}{Nbsp}€";

    /// <summary>Importe que ha escrito el visitante: con céntimos solo si los tiene.</summary>
    public static string Amount(decimal amount) =>
        amount == decimal.Truncate(amount) ? Euros(amount) : $"{amount.ToString("N2", Spanish)}{Nbsp}€";

    public static string Number(double value, string unit) => $"{value.ToString("#,##0.##", Spanish)}{Nbsp}{unit}";

    public static string Date(DateOnly date) => date.ToString("d 'de' MMMM 'de' yyyy", Spanish);

    public static string ShortDate(DateOnly date) => date.ToString("dd/MM/yyyy", Spanish);

    public static string MonthName(int month) => Spanish.TextInfo.ToTitleCase(Spanish.DateTimeFormat.GetMonthName(month));

    public static string Range(decimal low, decimal high) => low == high ? Euros(low) : $"De {Euros(low)} a {Euros(high)}";

    public static (string Headline, string Note) Payback(SolarScenarioDto prudent, SolarScenarioDto central, SolarScenarioDto favorable) =>
        (prudent.PaybackYears, central.PaybackYears, favorable.PaybackYears) switch
        {
            ({ } slow, { } middle, { } fast) when slow == fast => (Years(middle), $"Caso central: {Years(middle)}"),
            ({ } slow, { } middle, { } fast) => (
                $"De {fast.ToString("0.#", Spanish)} a {Years(slow)}", $"Caso central: {Years(middle)}"),
            (null, { } middle, { } fast) => (
                $"Desde {Years(fast)}", $"Caso central: {Years(middle)}. En el peor caso no se recupera en {Horizon}."),
            (null, null, { } fast) => (
                "Solo en el mejor caso", $"En ese caso tardaría {Years(fast)}. En los demás no se recupera en {Horizon}."),
            _ => ("No se recupera", $"En {Horizon}, el ahorro no paga la instalación.")
        };

    public static string Warning(SolarWarning warning) => warning switch
    {
        SolarWarning.RoofLimited => "En la superficie que indicas no caben todas las placas que te convendrían.",
        SolarWarning.LowConsumption => "Gastas poca luz: con la instalación más pequeña ya te sobra buena parte de la energía.",
        SolarWarning.SharedInstallation =>
            "En un piso, la instalación suele ser de la comunidad: necesitas su acuerdo, y el precio y el reparto de la energía los fija ese proyecto. "
            + "Calculamos tu parte como si fuera solo tuya: tómalo como una aproximación.",
        SolarWarning.BatteryNotWorthwhile => "Con estos datos la batería no compensa: a 25 años ganas más sin ella.",
        SolarWarning.NotRecovered => "Con estos datos, lo que ahorras no llega a pagar la instalación en 25 años.",
        SolarWarning.NoAidAvailable => "Hoy no hay ninguna ayuda vigente que podamos calcular para tu tipo de inmueble.",
        _ => throw new ArgumentOutOfRangeException(nameof(warning), warning, "Aviso sin texto.")
    };

    /// <summary>
    /// Explica por qué la amortización es más tarde de lo que parece: un cambio de equipo vuelve a dejar el saldo
    /// en negativo. Mira primero el caso central, luego el prudente y luego el favorable.
    /// </summary>
    /// <param name="changeIn">Nombre del cambio de equipo de un año, si lo hay: «el cambio de inversor».</param>
    public static string? PaybackDelay(
        SolarScenarioDto prudent, SolarScenarioDto central, SolarScenarioDto favorable, Func<int, string?> changeIn)
    {
        var (name, scenario) = new[] { ("central", central), ("prudente", prudent), ("favorable", favorable) }
            .FirstOrDefault(s => s.Item2 is { SetbackYear: not null, FirstPaybackYears: not null } && s.Item2.FirstPaybackYears != s.Item2.PaybackYears);
        if (scenario is null)
            return null;

        var year = scenario.SetbackYear!.Value;
        var change = changeIn(year) ?? "un cambio de equipo";
        var end = scenario.PaybackYears is { } payback
            ? $"la recuperas del todo a los {Years(payback)}"
            : $"ya no la recuperas en {Horizon}";
        return $"En el caso {name} recuperarías la inversión a los {Years(scenario.FirstPaybackYears!.Value)}, "
            + $"pero {change} del año {year} te vuelve a dejar en negativo: {end}.";
    }

    public static string LeverName(SolarLever lever) => lever switch
    {
        SolarLever.EnergyPrice => "Precio de la luz",
        SolarLever.Production => "Producción de las placas",
        SolarLever.Investment => "Precio de la instalación",
        SolarLever.SurplusPrice => "Pago por excedentes",
        _ => throw Unnamed(lever)
    };

    /// <summary>Valor de un dato de «qué pesa más» en sus unidades.</summary>
    public static string LeverValue(SolarLever lever, decimal value) => lever switch
    {
        SolarLever.EnergyPrice or SolarLever.SurplusPrice => AssumptionValue(value, "€/kWh"),
        SolarLever.Production => $"{Number((double)value, "kWh")} al año",
        SolarLever.Investment => Euros(value),
        _ => throw Unnamed(lever)
    };

    /// <summary>Frase del dato que más mueve el resultado: cómo cambia la amortización, o el beneficio si no cambia.</summary>
    /// <param name="worseValue">El dato en el caso peor.</param>
    public static string Sensitivity(SolarLever lever, decimal worseValue, SolarScenarioDto central, SolarScenarioDto worse)
    {
        var name = lever switch
        {
            SolarLever.EnergyPrice => "el precio de la luz",
            SolarLever.Production => "la producción de las placas",
            SolarLever.Investment => "el precio de la instalación",
            _ => "el pago por excedentes"
        };
        var change = $"si {(lever == SolarLever.Investment ? "sube" : "baja")} un {Percent(SolarSensitivity.Change)} "
            + $"(a {LeverValue(lever, worseValue)})";
        var effect = (central.PaybackYears, worse.PaybackYears) switch
        {
            ({ } from, { } to) when from != to => $"la amortización pasa de {YearsFromTo(from, to)}",
            ({ }, null) => $"ya no recuperas la inversión en {Horizon}",
            _ => $"lo que ganas a 25 años pasa de {Euros(central.NetBenefit)} a {Euros(worse.NetBenefit)}"
        };
        return $"Lo que más pesa es {name}: {change}, {effect}.";
    }

    public const string SensitivityExplanation =
        "Cada fila cambia un solo dato un 20 % a peor y a mejor, con la misma instalación y el resto como en el caso central. "
        + "Están ordenados de más a menos efecto.";

    public static string PaybackShort(double? years) => years is { } value ? $"Se recupera en {Years(value)}" : "No se recupera";

    /// <summary>Precio de la batería con el que gana lo mismo que sin ella.</summary>
    public static string BatteryBreakEven(decimal breakEven, decimal batteryCost, bool providedByVisitor) => breakEven <= 0
        ? "Con estos datos, la batería no compensa a ningún precio: a 25 años, sin ella ganas más."
        : $"A 25 años, la batería compensa si cuesta menos de {Euros(breakEven)} instalada, IVA incluido; "
            + $"{(providedByVisitor ? "la tuya" : "la que hemos supuesto")} cuesta {Euros(batteryCost)}.";

    /// <summary>Precio por kWp del presupuesto, la referencia y si queda por debajo, dentro o por encima.</summary>
    public static (string Price, string Reference, string Verdict) Quote(
        decimal quote, double kwp, bool hasBattery, SolarQuoteReferenceDto reference)
    {
        var perKwp = reference.WithoutBattery > 0
            ? $" ({Euros(Math.Round(reference.WithoutBattery / (decimal)kwp))}/kWp{(hasBattery ? " sin contar la batería" : string.Empty)})"
            : string.Empty;
        var verdict = quote > reference.High
            ? "Está por encima: pide que te detallen qué incluye y compáralo con otro presupuesto."
            : quote < reference.Low
                ? "Está por debajo: comprueba que incluye la estructura, las protecciones, la legalización y el IVA."
                : "Está dentro de lo habitual.";
        return (
            $"Tu presupuesto: {Euros(quote)} por {Number(kwp, "kWp")}{perKwp}.",
            $"Nuestra referencia para esa instalación{(hasBattery ? ", con batería," : string.Empty)} va de {Euros(reference.Low)} a {Euros(reference.High)}.",
            verdict);
    }

    public static string AssumptionValue(decimal value, string unit) => unit switch
    {
        "año" => $"año{Nbsp}{value.ToString("0", Spanish)}",
        "€/kWh" => $"{value.ToString("0.00##", Spanish)}{Nbsp}{unit}",
        _ => $"{value.ToString("#,##0.##", Spanish)}{Nbsp}{unit}"
    };

    /// <summary>Las mismas palabras que las opciones de la página.</summary>
    public static string Name(PropertyType property) => property switch
    {
        PropertyType.House => "Casa",
        PropertyType.Flat => "Piso",
        PropertyType.Business => "Negocio",
        _ => throw Unnamed(property)
    };

    public static string Name(ConsumptionPattern pattern) => pattern switch
    {
        ConsumptionPattern.Daytime => "De día",
        ConsumptionPattern.Spread => "Repartido",
        ConsumptionPattern.Night => "Por la noche",
        _ => throw Unnamed(pattern)
    };

    public static string Name(RoofPitch pitch) => pitch switch
    {
        RoofPitch.Normal => "Inclinado",
        RoofPitch.Steep => "Muy inclinado",
        RoofPitch.Flat => "Plano o azotea",
        _ => throw Unnamed(pitch)
    };

    public static string Name(RoofOrientation orientation) => orientation switch
    {
        RoofOrientation.South => "Sur",
        RoofOrientation.SouthEast => "Sureste",
        RoofOrientation.SouthWest => "Suroeste",
        RoofOrientation.East => "Este",
        RoofOrientation.West => "Oeste",
        _ => throw Unnamed(orientation)
    };

    public static string Name(BatteryChoice battery) => battery switch
    {
        BatteryChoice.Without => "Sin batería",
        BatteryChoice.With => "Con batería",
        BatteryChoice.Compare => "Comparar las dos",
        _ => throw Unnamed(battery)
    };

    private static ArgumentOutOfRangeException Unnamed(Enum value) => new(nameof(value), value, "Opción sin texto.");

    private static string Horizon => $"{SolarParameters.HorizonYears}{Nbsp}años";

    private static string Years(double years) => $"{years.ToString("0.#", Spanish)}{Nbsp}{(years == 1 ? "año" : "años")}";

    private static string YearsFromTo(double from, double to) => $"{from.ToString("0.#", Spanish)} a {Years(to)}";

    private static string Percent(decimal share) => $"{(share * 100).ToString("0", Spanish)}{Nbsp}%";
}
