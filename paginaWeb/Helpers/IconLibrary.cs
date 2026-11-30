namespace paginaWeb.Helpers;

/// <summary>
/// Única fuente de los iconos SVG del sitio (24×24, trazo con currentColor).
/// La usan <c>Views/Shared/_SvgIcon.cshtml</c> (Razor) y <c>Components/Icon.razor</c> (Blazor);
/// cada uno solo aporta la etiqueta &lt;svg&gt; envolvente.
/// </summary>
public static class IconLibrary
{
    /// <summary>Grosor de trazo por defecto.</summary>
    public const string DefaultStroke = "1.8";

    // Iconos de trazo fino que se ven mejor algo más gruesos a tamaño pequeño.
    private static readonly HashSet<string> BoldIcons = ["check", "x", "plus", "home", "chevron-right", "arrow-short"];

    private static readonly Dictionary<string, string> Paths = new(StringComparer.Ordinal)
    {
        // ── Interfaz ──
        ["star"] = """<path stroke-linecap="round" stroke-linejoin="round" d="M11.48 3.499a.562.562 0 011.04 0l2.125 5.111a.563.563 0 00.475.345l5.518.442c.499.04.701.663.321.988l-4.204 3.602a.563.563 0 00-.182.557l1.285 5.385a.562.562 0 01-.84.61l-4.725-2.885a.563.563 0 00-.586 0L6.982 20.54a.562.562 0 01-.84-.61l1.285-5.386a.563.563 0 00-.182-.557l-4.204-3.602a.563.563 0 01.321-.988l5.518-.442a.563.563 0 00.475-.345L11.48 3.5z" />""",
        ["external"] = """<path stroke-linecap="round" stroke-linejoin="round" d="M13.5 6H5.25A2.25 2.25 0 003 8.25v10.5A2.25 2.25 0 005.25 21h10.5A2.25 2.25 0 0018 18.75V10.5m-10.5 6L21 3m0 0h-5.25M21 3v5.25" />""",
        ["edit"] = """<path stroke-linecap="round" stroke-linejoin="round" d="M16.862 4.487l1.687-1.688a1.875 1.875 0 112.652 2.652L10.582 16.07a4.5 4.5 0 01-1.897 1.13L6 18l.8-2.685a4.5 4.5 0 011.13-1.897l8.932-8.931zm0 0L19.5 7.125M18 14v4.75A2.25 2.25 0 0115.75 21H5.25A2.25 2.25 0 013 18.75V8.25A2.25 2.25 0 015.25 6H10" />""",
        ["trash"] = """<path stroke-linecap="round" stroke-linejoin="round" d="M14.74 9l-.346 9m-4.788 0L9.26 9m9.968-3.21c.342.052.682.107 1.022.166m-1.022-.165L18.16 19.673a2.25 2.25 0 01-2.244 2.077H8.084a2.25 2.25 0 01-2.244-2.077L4.772 5.79m14.456 0a48.108 48.108 0 00-3.478-.397m-12 .562c.34-.059.68-.114 1.022-.165m0 0a48.11 48.11 0 013.478-.397m7.5 0v-.916c0-1.18-.91-2.164-2.09-2.201a51.964 51.964 0 00-3.32 0c-1.18.037-2.09 1.022-2.09 2.201v.916m7.5 0a48.667 48.667 0 00-7.5 0" />""",
        ["check"] = """<path stroke-linecap="round" stroke-linejoin="round" d="M4.5 12.75l6 6 9-13.5" />""",
        ["x"] = """<path stroke-linecap="round" stroke-linejoin="round" d="M6 18L18 6M6 6l12 12" />""",
        ["warning"] = """<path stroke-linecap="round" stroke-linejoin="round" d="M12 9v3.75m-9.303 3.376c-.866 1.5.217 3.374 1.948 3.374h14.71c1.73 0 2.813-1.874 1.948-3.374L13.949 3.378c-.866-1.5-3.032-1.5-3.898 0L2.697 16.126zM12 15.75h.007v.008H12v-.008z" />""",
        ["arrow-right"] = """<path stroke-linecap="round" stroke-linejoin="round" d="M13.5 4.5L21 12m0 0l-7.5 7.5M21 12H3" />""",
        ["arrow-left"] = """<path stroke-linecap="round" stroke-linejoin="round" d="M10.5 19.5L3 12m0 0l7.5-7.5M3 12h18" />""",
        ["plus"] = """<path stroke-linecap="round" stroke-linejoin="round" d="M12 4.5v15m7.5-7.5h-15" />""",
        ["article"] = """<path stroke-linecap="round" stroke-linejoin="round" d="M19 20H5a2 2 0 01-2-2V6a2 2 0 012-2h10a2 2 0 012 2v1m2 13a2 2 0 01-2-2V7m2 13a2 2 0 002-2V9a2 2 0 00-2-2h-2m-4-3H9M7 16h6M7 8h6v4H7V8z" />""",
        ["arrow-up-right"] = """<line x1="7" y1="17" x2="17" y2="7" /><polyline points="7 7 17 7 17 17" />""",
        ["dot"] = """<circle cx="12" cy="12" r="4" fill="currentColor" stroke="none" />""",
        ["dot-outline"] = """<circle cx="12" cy="12" r="4" fill="none" stroke-width="2" />""",
        ["home"] = """<path stroke-linecap="round" stroke-linejoin="round" d="M3 12l9-9 9 9M5 10v10a1 1 0 001 1h4v-6h4v6h4a1 1 0 001-1V10" />""",
        ["chevron-right"] = """<path stroke-linecap="round" stroke-linejoin="round" d="M9 5l7 7-7 7" />""",
        ["arrow-short"] = """<path stroke-linecap="round" stroke-linejoin="round" d="M5 12h14M12 5l7 7-7 7" />""",

        // ── Temática de energía (ver CategoryTheme) ──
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
        ["clock"] = """<circle cx="12" cy="12" r="8.5" /><path stroke-linecap="round" stroke-linejoin="round" d="M12 7.5V12l3 2" />""",
        ["eye"] = """<path stroke-linecap="round" stroke-linejoin="round" d="M2 12s3.6-7 10-7 10 7 10 7-3.6 7-10 7S2 12 2 12z" /><circle cx="12" cy="12" r="3" />""",
        ["calendar"] = """<rect x="3.5" y="5" width="17" height="15.5" rx="2" /><path stroke-linecap="round" d="M3.5 10h17M8 3v4m8-4v4" />""",
    };

    /// <summary>Indica si existe un icono con ese nombre.</summary>
    public static bool Has(string? name) => name is not null && Paths.ContainsKey(name);

    /// <summary>Marcado interior del SVG (sin la etiqueta &lt;svg&gt;), o cadena vacía si no existe.</summary>
    public static string Markup(string? name) =>
        name is not null && Paths.TryGetValue(name, out var markup) ? markup : string.Empty;

    /// <summary>Grosor de trazo recomendado para el icono.</summary>
    public static string StrokeFor(string? name) =>
        name is not null && BoldIcons.Contains(name) ? "2" : DefaultStroke;
}
