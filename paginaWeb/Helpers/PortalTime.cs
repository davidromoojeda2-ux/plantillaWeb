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

    /// <summary>Convierte una fecha introducida en un campo <c>datetime-local</c> a UTC.</summary>
    public static DateTime ToUtc(DateTime portalValue) =>
        TimeZoneInfo.ConvertTimeToUtc(DateTime.SpecifyKind(portalValue, DateTimeKind.Unspecified), Zone);
}
