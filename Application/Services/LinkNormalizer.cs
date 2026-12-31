using System.Net;
using System.Text.RegularExpressions;
using Domain.ValueObjects;

namespace Application.Services;

/// <summary>
/// Guarda como ruta relativa los enlaces absolutos al propio sitio: a su dirección pública (con o sin <c>www</c>) o a
/// un servidor local (<c>localhost</c>…), que es como quedan cuando se escriben desde el entorno de desarrollo. Así no
/// dependen del dominio ni del entorno. Los enlaces externos, las anclas y los <c>mailto:</c> no cambian.
/// </summary>
public static class LinkNormalizer
{
    private static readonly Regex HrefInAnchor = new(
        "(<a\\b[^>]*?\\bhref\\s*=\\s*)(?:\"([^\"]*)\"|'([^']*)')",
        RegexOptions.IgnoreCase | RegexOptions.NonBacktracking);

    /// <summary>Normaliza el <c>href</c> de cada enlace de un fragmento HTML.</summary>
    /// <param name="site">Dirección pública del sitio; sin ella solo se normalizan los servidores locales.</param>
    public static string? NormalizeHtml(string? html, Uri? site)
    {
        if (string.IsNullOrWhiteSpace(html) || !html.Contains("href", StringComparison.OrdinalIgnoreCase)) return html;

        return HrefInAnchor.Replace(html, match =>
        {
            var quote = match.Groups[2].Success ? '"' : '\'';
            var value = match.Groups[2].Success ? match.Groups[2].Value : match.Groups[3].Value;
            var decoded = WebUtility.HtmlDecode(value);
            var normalized = NormalizeUrl(decoded, site);
            return ReferenceEquals(normalized, decoded) || normalized == decoded
                ? match.Value
                : $"{match.Groups[1].Value}{quote}{WebUtility.HtmlEncode(normalized)}{quote}";
        });
    }

    /// <summary>Normaliza una dirección suelta, como la de un botón o la fuente de una cita.</summary>
    public static string? NormalizeUrl(string? url, Uri? site)
    {
        if (string.IsNullOrWhiteSpace(url)) return url;

        var trimmed = url.Trim();
        if (!WebUri.TryCreateAbsolute(trimmed, out var uri) || uri.Scheme is not ("http" or "https")) return url;
        if (!ArticleFormValidator.IsInternalLink(trimmed, site)) return url;

        return uri.PathAndQuery + uri.Fragment;
    }

    /// <summary>Lee la dirección pública configurada; <c>null</c> si falta o no es http(s).</summary>
    public static Uri? ParseSite(string? configured) =>
        WebUri.TryCreateAbsolute(configured, out var site) && site.Scheme is "http" or "https" ? site : null;
}
