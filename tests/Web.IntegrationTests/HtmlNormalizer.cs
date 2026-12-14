using System.Text.RegularExpressions;

namespace Web.IntegrationTests;

/// <summary>
/// Quita del HTML lo que cambia entre ejecuciones sin que cambie el marcado: huellas de
/// recursos estáticos, tokens antiforgery y el año en curso del pie.
/// </summary>
public static partial class HtmlNormalizer
{
    public static string Normalize(string html)
    {
        html = VersionQuery().Replace(html, "?v={huella}");
        html = CompiledScriptVersion().Replace(html, "${path}");
        html = Fingerprint().Replace(html, "${name}.{huella}.${ext}");
        html = AntiforgeryToken().Replace(html, "${prefix}{token}");
        html = CopyrightYear().Replace(html, "${prefix}{año}");
        return html.Replace("\r\n", "\n");
    }

    [GeneratedRegex(@"\?v=[A-Za-z0-9_\-]+")]
    private static partial Regex VersionQuery();

    // Los scripts de js/dist solo llevan versión si están compilados, y las pruebas no los necesitan:
    // en local suelen faltar y en el CI se compilan antes de las pruebas.
    [GeneratedRegex(@"(?<path>/js/dist/[\w/\-]+\.js)\?v=\{huella\}")]
    private static partial Regex CompiledScriptVersion();

    // Recursos con huella de MapStaticAssets, por ejemplo site.ab12cd34ef.css
    [GeneratedRegex(@"(?<name>[\w\-]+)\.[a-z0-9]{10}\.(?<ext>css|js|svg|png|webp|ico)\b")]
    private static partial Regex Fingerprint();

    [GeneratedRegex(@"(?<prefix>name=""__RequestVerificationToken""[^>]*?value="")[^""]+")]
    private static partial Regex AntiforgeryToken();

    [GeneratedRegex(@"(?<prefix>©\s*(?:<[^>]+>\s*)?)\d{4}")]
    private static partial Regex CopyrightYear();
}
