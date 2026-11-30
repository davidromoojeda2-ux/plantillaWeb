using System.Globalization;
using System.Text;

namespace paginaWeb.Helpers;

/// <summary>
/// Tema visual de una categoría (solar, baterías, eólica...). Se deduce del nombre o
/// del slug de la categoría, sin campos nuevos en la base de datos.
/// </summary>
/// <param name="Key">Clave del tema; se usa como modificador CSS <c>theme-{Key}</c>.</param>
/// <param name="Icon">Nombre del icono en <see cref="EnergyIcons"/>.</param>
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

/// <summary>
/// Iconos temáticos propios (24×24, trazo redondeado) compartidos por
/// <c>_SvgIcon.cshtml</c> y <c>Icon.razor</c>, para no duplicar los trazados.
/// </summary>
public static class EnergyIcons
{
    private static readonly Dictionary<string, string> Paths = new(StringComparer.Ordinal)
    {
        ["solar-panel"] = """<path stroke-linecap="round" stroke-linejoin="round" d="M6 5h15l-3 10H3L6 5zm-1.5 5h15M11 5l-3 10m8-10l-3 10M10.5 15v4m-3 0h6" />""",
        ["battery"] = """<rect x="2.5" y="7" width="16.5" height="10" rx="2" stroke-linejoin="round" /><path stroke-linecap="round" d="M21.5 10.5v3M6 10v4m3.5-4v4m3.5-4v4" />""",
        ["bolt"] = """<path stroke-linecap="round" stroke-linejoin="round" d="M13 2.5L4.5 13.5H12l-1 8 8.5-11H12l1-8z" />""",
        ["wind-turbine"] = """<circle cx="12" cy="9" r="1.6" /><path stroke-linecap="round" stroke-linejoin="round" d="M12 7.4V2.5m1.4 7.3l4.3 2.6m-7.1-2.6l-4.3 2.6M12 10.6V21m-3.5 0h7" />""",
        ["ev-car"] = """<path stroke-linecap="round" stroke-linejoin="round" d="M3 14l1.8-4.6A2 2 0 016.7 8h10.6a2 2 0 011.9 1.4L21 14v3.5a.5.5 0 01-.5.5H19M3 14v3.5a.5.5 0 00.5.5H5m-2-4h18M9 18h6M12.8 2.5L11 5h2.5l-1.8 2.5" /><circle cx="7" cy="18" r="2" /><circle cx="17" cy="18" r="2" />""",
        ["home-energy"] = """<path stroke-linecap="round" stroke-linejoin="round" d="M3 11l9-7.5 9 7.5M5 9.5V20h14V9.5M12.8 10.5L10.3 14.5h3.4l-2.5 4" />""",
        ["grid-tower"] = """<path stroke-linecap="round" stroke-linejoin="round" d="M8 21l4-18 4 18M5 7.5h14M6.5 12h11m-7.9 1.5L15 21m-.6-7.5L9 21" />""",
        ["leaf"] = """<path stroke-linecap="round" stroke-linejoin="round" d="M4.5 19.5C5.5 10.5 10.5 4.5 20 4c-.5 9.5-6.5 14.5-15.5 15.5zm0 0l8-8" />""",
        ["subsidy"] = """<circle cx="12" cy="12" r="8.5" /><path stroke-linecap="round" stroke-linejoin="round" d="M15 9a3.5 3.5 0 100 6M8 11h5m-5 2h5" />""",
        ["wrench"] = """<path stroke-linecap="round" stroke-linejoin="round" d="M14.7 6.3a4 4 0 00-5.2 5.2L3.6 17.4a1.9 1.9 0 002.7 2.7l5.9-5.9a4 4 0 005.2-5.2l-2.5 2.5-2.4-.4-.4-2.4 2.6-2.4z" />""",
        ["trend-up"] = """<path stroke-linecap="round" stroke-linejoin="round" d="M3.5 16.5l5-5 4 3.5 7.5-8m0 0h-4.5m4.5 0v4.5M3.5 20.5h17" />""",
        ["building"] = """<path stroke-linecap="round" stroke-linejoin="round" d="M4.5 20.5V8.5l7.5-4 7.5 4v12M3 20.5h18M10 20.5v-4h4v4M8.5 11h1.5m4 0h1.5m-7 2.8h1.5m4 0h1.5" />""",
        ["map-pin"] = """<path stroke-linecap="round" stroke-linejoin="round" d="M12 21s-6.5-5.7-6.5-11a6.5 6.5 0 0113 0c0 5.3-6.5 11-6.5 11z" /><circle cx="12" cy="10" r="2.3" />""",
        ["sun"] = """<circle cx="12" cy="12" r="4" /><path stroke-linecap="round" d="M12 2v2m0 16v2M4.9 4.9l1.4 1.4m11.4 11.4l1.4 1.4M2 12h2m16 0h2M4.9 19.1l1.4-1.4M17.7 6.3l1.4-1.4" />""",
        ["clock"] = """<circle cx="12" cy="12" r="8.5" /><path stroke-linecap="round" stroke-linejoin="round" d="M12 7.5V12l3 2" />""",
        ["eye"] = """<path stroke-linecap="round" stroke-linejoin="round" d="M2 12s3.6-7 10-7 10 7 10 7-3.6 7-10 7S2 12 2 12z" /><circle cx="12" cy="12" r="3" />""",
        ["calendar"] = """<rect x="3.5" y="5" width="17" height="15.5" rx="2" /><path stroke-linecap="round" d="M3.5 10h17M8 3v4m8-4v4" />""",
    };

    /// <summary>Indica si el nombre corresponde a un icono temático.</summary>
    public static bool Has(string? name) => name is not null && Paths.ContainsKey(name);

    /// <summary>Marcado interior del SVG (sin la etiqueta &lt;svg&gt;), o cadena vacía.</summary>
    public static string Markup(string? name) =>
        name is not null && Paths.TryGetValue(name, out var markup) ? markup : string.Empty;
}
