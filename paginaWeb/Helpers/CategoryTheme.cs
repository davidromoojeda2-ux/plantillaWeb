using System.Globalization;
using System.Text;

namespace paginaWeb.Helpers;

/// <summary>
/// Tema visual de una categoría (solar, baterías, eólica...). Se deduce del nombre o
/// del slug de la categoría, sin campos nuevos en la base de datos.
/// </summary>
/// <param name="Key">Clave del tema; se usa como modificador CSS <c>theme-{Key}</c>.</param>
/// <param name="Icon">Nombre del icono en <see cref="IconLibrary"/>.</param>
public sealed record CategoryTheme(string Key, string Icon)
{
    public static readonly CategoryTheme General = new("general", "bolt");

    /// <summary>Clase CSS que fija las variables de color del tema.</summary>
    public string CssClass => $"theme-{Key}";

    // El orden importa: gana la primera regla que coincide. Las reglas más específicas van
    // antes que "solar" porque casi todas las categorías del portal llevan "solar" en el nombre
    // (p. ej. "Baterías solares" debe resolverse como baterías).
    private static readonly (CategoryTheme Theme, string[] Prefixes)[] Rules =
    [
        (new("baterias", "battery"), ["bater", "almacen", "acumul", "litio"]),
        (new("ayudas", "subsidy"), ["ayuda", "subvenc", "bonific", "deducc", "incentiv"]),
        (new("region", "map-pin"), ["guia", "autonom", "provincia", "region", "municipio"]),
        (new("comunidad", "building"), ["comunidad", "comunidades", "vecino", "edificio"]),
        (new("instalacion", "wrench"), ["instalac", "mantenim", "reparac", "averia", "inversor"]),
        (new("ahorro", "trend-up"), ["ahorro", "rentab", "amortiz", "financ", "retorno"]),
        (new("eolica", "wind-turbine"), ["eolic", "viento", "aerogener", "minieolic"]),
        (new("movilidad", "ev-car"), ["movilidad", "vehicul", "coche", "electrolinera", "recarga", "moto"]),
        (new("hogar", "home-energy"), ["eficien", "hogar", "casa", "vivienda", "aislam", "climatiz", "aerotermi", "calefacc"]),
        (new("red", "grid-tower"), ["red", "redes", "tarifa", "factura", "luz", "electricidad", "mercado", "precio"]),
        (new("solar", "solar-panel"), ["solar", "fotovolt", "placa", "panel", "autoconsum", "sol"]),
        (new("sostenible", "leaf"), ["sosten", "renovabl", "ambient", "clima", "verde", "hidrogen", "biomasa"]),
    ];

    /// <summary>Resuelve el tema a partir de uno o varios textos (nombre, slug...).</summary>
    public static CategoryTheme Resolve(params string?[] sources)
    {
        var tokens = sources
            .Where(s => !string.IsNullOrWhiteSpace(s))
            .SelectMany(s => Tokenize(s!))
            .ToList();

        if (tokens.Count == 0)
            return General;

        foreach (var (theme, prefixes) in Rules)
        {
            if (tokens.Any(t => prefixes.Any(p => p.Length <= 3 ? t == p : t.StartsWith(p, StringComparison.Ordinal))))
                return theme;
        }

        return General;
    }

    private static IEnumerable<string> Tokenize(string text)
    {
        var normalized = text.Normalize(NormalizationForm.FormD);
        var sb = new StringBuilder(normalized.Length);
        foreach (var ch in normalized)
        {
            if (CharUnicodeInfo.GetUnicodeCategory(ch) == UnicodeCategory.NonSpacingMark)
                continue;
            sb.Append(char.IsLetterOrDigit(ch) ? char.ToLowerInvariant(ch) : ' ');
        }

        return sb.ToString().Split(' ', StringSplitOptions.RemoveEmptyEntries);
    }
}
