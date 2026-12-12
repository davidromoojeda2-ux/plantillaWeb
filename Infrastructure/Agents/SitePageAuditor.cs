using System.Text.Json;
using AngleSharp.Dom;
using AngleSharp.Html.Parser;
using Application.Agents;
using Application.Common;
using Microsoft.Extensions.Logging;

namespace Infrastructure.Agents;

/// <summary>Comprueba el SEO del HTML servido por el propio sitio.</summary>
public sealed class SitePageAuditor(HttpClient http, ILogger<SitePageAuditor> logger) : ISitePageAuditor
{
    public const long MaxBytes = 5 * 1024 * 1024;
    public const string UserAgent = "unautonomo-seo-audit/1.0 (bot)";

    public async Task<Result<SeoPageAudit>> AuditAsync(Uri url, CancellationToken ct = default)
    {
        try
        {
            using var response = await http.GetAsync(url, ct);
            var status = (int)response.StatusCode;
            var redirect = response.Headers.Location is { } location ? new Uri(url, location).ToString() : null;

            if (!response.IsSuccessStatusCode || response.Content.Headers.ContentType?.MediaType != "text/html")
            {
                var detail = redirect is not null ? $"Redirige ({status})." : $"Respuesta {status}, sin HTML que analizar.";
                return new SeoPageAudit(url.ToString(), status, redirect, [new SeoCheck("respuesta", false, detail)]);
            }

            var html = await response.Content.ReadAsStringAsync(ct);
            return new SeoPageAudit(url.ToString(), status, null, Check(html, url));
        }
        catch (Exception ex) when (ex is HttpRequestException
                                   || (ex is OperationCanceledException && !ct.IsCancellationRequested))
        {
            logger.LogWarning(ex, "No se pudo auditar {Path}.", url.AbsolutePath);
            return Error.Failure("No se pudo descargar la página.");
        }
    }

    public static IReadOnlyList<SeoCheck> Check(string html, Uri url)
    {
        using var document = new HtmlParser().ParseDocument(html);

        var title = document.Title?.Trim() ?? string.Empty;
        var description = Meta(document, "name", "description");
        var robots = Meta(document, "name", "robots");
        var canonical = document.QuerySelector("link[rel='canonical']")?.GetAttribute("href");
        var h1 = document.QuerySelectorAll("h1").Length;
        var images = document.QuerySelectorAll("img");
        var withoutAlt = images.Count(i => !i.HasAttribute("alt"));
        var missingOg = new[] { "og:title", "og:description", "og:image" }
            .Where(p => Meta(document, "property", p).Length == 0).ToList();

        return
        [
            Range("título", title, 10, 65),
            Range("metadescripción", description, 70, 160),
            new("canonical", IsSamePage(canonical, url), canonical ?? "No tiene."),
            new("indexable", !robots.Contains("noindex", StringComparison.OrdinalIgnoreCase), robots.Length == 0 ? "Sin restricciones." : robots),
            new("h1", h1 == 1, $"{h1} encabezado(s) h1."),
            new("idioma", document.DocumentElement.GetAttribute("lang")?.StartsWith("es", StringComparison.OrdinalIgnoreCase) == true,
                document.DocumentElement.GetAttribute("lang") ?? "Sin atributo lang."),
            new("texto alternativo", withoutAlt == 0, $"{withoutAlt} de {images.Length} imágenes sin atributo alt."),
            new("open graph", missingOg.Count == 0, missingOg.Count == 0 ? "Completo." : $"Faltan: {string.Join(", ", missingOg)}."),
            JsonLd(document)
        ];
    }

    private static string Meta(IDocument document, string attribute, string value) =>
        document.QuerySelector($"meta[{attribute}='{value}']")?.GetAttribute("content")?.Trim() ?? string.Empty;

    private static SeoCheck Range(string name, string text, int min, int max) =>
        new(name, text.Length >= min && text.Length <= max, $"{text.Length} caracteres (recomendado {min}-{max}): {text}");

    private static bool IsSamePage(string? canonical, Uri url) =>
        Uri.TryCreate(canonical, UriKind.Absolute, out var parsed)
        && parsed.Host == url.Host
        && parsed.AbsolutePath.TrimEnd('/') == url.AbsolutePath.TrimEnd('/');

    private static SeoCheck JsonLd(IDocument document)
    {
        var scripts = document.QuerySelectorAll("script[type='application/ld+json']");
        foreach (var script in scripts)
        {
            try
            {
                using var _ = JsonDocument.Parse(script.TextContent);
            }
            catch (JsonException ex)
            {
                return new SeoCheck("json-ld", false, $"Hay un bloque que no es JSON válido: {ex.Message}");
            }
        }

        return new SeoCheck("json-ld", scripts.Length > 0, $"{scripts.Length} bloque(s).");
    }
}
