namespace paginaWeb.Helpers;

/// <summary>
/// Las fechas se guardan en UTC y el admin las muestra y las recibe en la hora del portal.
/// </summary>
public static class PortalTime
{
    public static readonly TimeZoneInfo Zone = Resolve();

    private static TimeZoneInfo Resolve()
    {
        foreach (var id in new[] { "America/Bogota", "SA Pacific Standard Time" })
        {
            try { return TimeZoneInfo.FindSystemTimeZoneById(id); }
            catch (TimeZoneNotFoundException) { }
            catch (InvalidTimeZoneException) { }
        }

        return TimeZoneInfo.Utc;
    }

    public static DateTime ToPortal(DateTime value)
    {
        var utc = value.Kind == DateTimeKind.Local
            ? value.ToUniversalTime()
            : DateTime.SpecifyKind(value, DateTimeKind.Utc);
        return TimeZoneInfo.ConvertTimeFromUtc(utc, Zone);
    }

    /// <summary>Fecha y hora del portal para mostrar en una pantalla, o una raya si no hay.</summary>
    public static string Display(DateTime? utc) =>
        utc is { } date ? ToPortal(date).ToString("dd/MM/yyyy HH:mm") : "—";

    /// <summary>Formato de un campo <c>datetime-local</c>.</summary>
    public const string InputFormat = "yyyy-MM-ddTHH:mm";

    /// <summary>Mañana a la hora indicada, en la hora del portal: la fecha que se propone al programar.</summary>
    public static DateTime TomorrowAt(int hour, DateTime nowUtc) => ToPortal(nowUtc).Date.AddDays(1).AddHours(hour);

    /// <summary>Lo que lleva un campo <c>datetime-local</c> para ese instante UTC; vacío si no hay fecha.</summary>
    public static string ToInput(DateTime? utc) => utc is { } date ? ToPortal(date).ToString(InputFormat, System.Globalization.CultureInfo.InvariantCulture) : string.Empty;

    /// <summary>Lee lo que escribió la persona en un campo <c>datetime-local</c> y lo pasa a UTC; <c>null</c> si está vacío o no es una fecha.</summary>
    public static DateTime? FromInput(string? text) =>
        DateTime.TryParse(text, System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.None, out var local)
            ? ToUtc(local)
            : null;

    /// <summary>Convierte una fecha introducida en un campo <c>datetime-local</c> a UTC.</summary>
    public static DateTime ToUtc(DateTime portalValue) =>
        TimeZoneInfo.ConvertTimeToUtc(DateTime.SpecifyKind(portalValue, DateTimeKind.Unspecified), Zone);
}
