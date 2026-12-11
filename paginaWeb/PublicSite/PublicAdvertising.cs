using System.Security.Cryptography;
using System.Text;
using Application.Advertising;
using Domain.Entities;

namespace paginaWeb.PublicSite;

/// <summary>Publicidad y etiquetas de la página en curso, ya filtradas por el interruptor de emergencia.</summary>
public sealed class PublicAdvertising(AdvertisingVersion version, bool testAds)
{
    public AdvertisingConfig Config => version.Config;
    public bool AdsEnabled => version.AdsEnabled;

    /// <summary>Fuera de producción los anuncios se piden en modo de prueba: no cuentan como impresiones.</summary>
    public bool TestAds { get; } = testAds;

    /// <summary>Marca del nonce, o <c>null</c> si la CSP está desactivada.</summary>
    public string? Nonce => Config.Csp == CspMode.Desactivada ? null : PublicCsp.NonceMarker;

    /// <summary>La página ha pintado alguna unidad. El marco se pinta después del contenido, así que ya lo sabe.</summary>
    public bool HasUnits { get; private set; }

    public bool LoadsAdSense => AdsEnabled && (Config.AdSenseOnAllPages || HasUnits);

    public IReadOnlyList<CustomScript> Scripts(bool inHead) =>
        Config.Scripts.Where(s => s.Active && s.InHead == inHead && (AdsEnabled || s.Consent != ScriptConsent.Publicidad)).ToList();

    /// <summary><c>ad-slots.js</c> pide los anuncios y carga los scripts de publicidad con consentimiento.</summary>
    public bool NeedsAdsScript =>
        AdsEnabled && (HasUnits || Config.Scripts.Any(s => s is { Active: true, Consent: ScriptConsent.Publicidad }));

    public IReadOnlyList<AdUnit> Units(AdPlacement placement) =>
        AdsEnabled ? Config.Units.Where(u => u.Active && u.Placement == placement).ToList() : [];

    public void MarkUnitsRendered() => HasUnits = true;

    /// <summary>Regiones como literal de JavaScript, 15 por línea.</summary>
    public string ConsentRegionsScript(string separator) =>
        string.Join("," + separator, Config.ConsentRegions.Chunk(15).Select(line => string.Join(", ", line.Select(r => $"'{r}'"))));
}

public static class PublicAdvertisingExtensions
{
    private static readonly object Key = new();

    /// <summary>Versión vigente. Se lee una vez: toda la petición usa la misma aunque alguien guarde a la vez.</summary>
    public static async ValueTask<AdvertisingVersion> GetAdvertisingAsync(this HttpContext context)
    {
        if (context.Items[Key] is AdvertisingVersion version) return version;

        version = await context.RequestServices.GetRequiredService<IAdvertisingReader>().GetCurrentAsync(context.RequestAborted);
        context.Items[Key] = version;
        return version;
    }
}

/// <summary>
/// Content-Security-Policy del sitio público. Las vistas escriben una marca y aquí se cambia por un nonce
/// nuevo en cada respuesta, también en las que salen de la caché de salida.
/// </summary>
public static class PublicCsp
{
    /// <summary>Aleatoria por proceso: quien escribe un comentario no puede adivinarla.</summary>
    public static readonly string NonceMarker = NewNonce();

    private static readonly byte[] Marker = Encoding.ASCII.GetBytes(NonceMarker);

    public static void UsePublicCsp(this WebApplication app) => app.Use(async (context, next) =>
    {
        if (!IsPublicPage(context) || (await context.GetAdvertisingAsync()).Config.Csp is var mode && mode == CspMode.Desactivada)
        {
            await next(context);
            return;
        }

        var body = context.Response.Body;
        using var buffer = new MemoryStream();
        context.Response.Body = buffer;
        try
        {
            await next(context);
        }
        finally
        {
            context.Response.Body = body;
        }

        // Solo con la marca: sin nonce en los scripts, la política dejaría la página sin JavaScript.
        var html = buffer.GetBuffer().AsMemory(0, (int)buffer.Length);
        var nonce = NewNonce();
        if (context.Response.ContentType?.StartsWith("text/html", StringComparison.OrdinalIgnoreCase) == true
            && ReplaceMarker(html.Span, nonce))
        {
            var header = mode == CspMode.Activa ? "Content-Security-Policy" : "Content-Security-Policy-Report-Only";
            context.Response.Headers[header] =
                $"script-src 'nonce-{nonce}' 'unsafe-inline' 'unsafe-eval' 'strict-dynamic' https: http:; object-src 'none'; base-uri 'none'";
        }

        if (html.Length > 0) await body.WriteAsync(html, context.RequestAborted);
    });

    private static bool IsPublicPage(HttpContext context) =>
        context.GetEndpoint()?.Metadata.GetMetadata<Microsoft.AspNetCore.Mvc.Controllers.ControllerActionDescriptor>() is { } action
        && !(action.RouteValues.TryGetValue("area", out var area) && !string.IsNullOrEmpty(area));

    /// <summary>Marca y nonce miden lo mismo: el largo de la respuesta no cambia.</summary>
    private static bool ReplaceMarker(Span<byte> html, string nonce)
    {
        var replaced = false;
        for (var at = html.IndexOf(Marker); at >= 0; at = html.IndexOf(Marker))
        {
            Encoding.ASCII.GetBytes(nonce, html[at..]);
            html = html[(at + Marker.Length)..];
            replaced = true;
        }

        return replaced;
    }

    // Hexadecimal: Razor no lo codifica al escribirlo en un atributo.
    private static string NewNonce() => Convert.ToHexString(RandomNumberGenerator.GetBytes(16));
}
