using System.Globalization;

namespace paginaWeb.Helpers;

/// <summary>
/// Cultura española fija para las fechas y los números del sitio público.
/// Los datos de es-ES cambian según el sistema: Windows abrevia «mar.» y el ICU de Linux «mar».
/// Aquí se fijan las abreviaturas y los separadores para que la página sea la misma en local, en CI y en producción.
/// </summary>
public static class SpanishFormat
{
    private static readonly string[] AbbreviatedMonths =
        ["ene.", "feb.", "mar.", "abr.", "may.", "jun.", "jul.", "ago.", "sept.", "oct.", "nov.", "dic.", ""];

    public static readonly CultureInfo Culture = Create();

    private static CultureInfo Create()
    {
        var culture = (CultureInfo)CultureInfo.GetCultureInfo("es-ES").Clone();
        culture.DateTimeFormat.AbbreviatedMonthNames = AbbreviatedMonths;
        culture.DateTimeFormat.AbbreviatedMonthGenitiveNames = AbbreviatedMonths;
        culture.NumberFormat.NumberGroupSeparator = ".";
        culture.NumberFormat.NumberDecimalSeparator = ",";
        return CultureInfo.ReadOnly(culture);
    }

    /// <summary>Fecha corta de las páginas públicas, por ejemplo «10 mar. 2025».</summary>
    public static string ShortDate(DateTime date) => date.ToString("dd MMM yyyy", Culture);

    /// <summary>Fecha corta con la hora, por ejemplo «10 mar. 2025, 14:05».</summary>
    public static string ShortDateTime(DateTime date) => date.ToString("dd MMM yyyy, HH:mm", Culture);

    /// <summary>Recuento con separador de miles, por ejemplo «1.234».</summary>
    public static string Count(long value) => value.ToString("N0", Culture);
}
