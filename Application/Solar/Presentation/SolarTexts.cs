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
        SolarWarning.SharedInstallation => "En un piso, la instalación suele ser compartida: necesitas el acuerdo de la comunidad y un reparto entre vecinos.",
        SolarWarning.BatteryNotWorthwhile => "Con estos datos la batería no compensa: a 25 años ganas más sin ella.",
        SolarWarning.NotRecovered => "Con estos datos, lo que ahorras no llega a pagar la instalación en 25 años.",
        SolarWarning.NoAidAvailable => "Hoy no hay ninguna ayuda vigente que podamos calcular para tu tipo de inmueble.",
        _ => throw new ArgumentOutOfRangeException(nameof(warning), warning, "Aviso sin texto.")
    };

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
}
