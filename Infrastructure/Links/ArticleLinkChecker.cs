using System.Net;
using Application.DTOs;
using Application.Interfaces;
using Domain.ValueObjects;
using Infrastructure.Agents;
using Microsoft.Extensions.Logging;

namespace Infrastructure.Links;

/// <summary>
/// Comprueba enlaces con peticiones HEAD (y GET como respaldo) para detectar
/// recursos caídos, restringidos o que no responden. Los enlaces los escribe cualquiera, así que solo se visitan direcciones públicas:
/// ni un nombre que apunte a la red interna ni una redirección pueden llevar allí la petición.
/// </summary>
public sealed class ArticleLinkChecker : IArticleLinkChecker
{
    private const int MaxLinks = 40;
    private const int MaxConcurrency = 6;
    private const int MaxRedirects = 10;
    private static readonly TimeSpan MaxTime = TimeSpan.FromSeconds(10);

    private const string UserAgent = "Mozilla/5.0 (compatible; PlantillaWebLinkChecker/1.0)";

    private readonly HttpClient _http;
    private readonly ILogger<ArticleLinkChecker>? _logger;

    public ArticleLinkChecker(HttpClient http, ILogger<ArticleLinkChecker>? logger = null)
    {
        _http = http;
        _logger = logger;
    }

    /// <summary>
    /// Conexiones que solo llegan a direcciones públicas. Lo decide el proceso y no la petición: la dirección del sitio que recibe
    /// <see cref="CheckAsync"/> la dice el navegador, y las conexiones abiertas se comparten entre comprobaciones.
    /// </summary>
    public static SocketsHttpHandler CreateHandler(bool allowLoopback) => new()
    {
        AllowAutoRedirect = false, // se siguen aquí, mirando cada destino
        UseProxy = false,
        UseCookies = false,
        ConnectCallback = (context, ct) => PublicAddress.ConnectAsync(context.DnsEndPoint, allowLoopback, ct)
    };

    public async Task<IReadOnlyList<ArticleLinkCheckResult>> CheckAsync(
        IEnumerable<string> links, Uri baseUri, CancellationToken ct = default)
    {
        var urls = links
            .Select(link => Normalize(link, baseUri))
            .Where(url => url is not null)
            .Select(url => url!)
            .Distinct(StringComparer.Ordinal)
            .Take(MaxLinks)
            .ToList();

        if (urls.Count == 0) return [];

        using var gate = new SemaphoreSlim(MaxConcurrency);

        var tasks = urls.Select(async url =>
        {
            await gate.WaitAsync(ct).ConfigureAwait(false);
            try
            {
                return await CheckOneAsync(url, baseUri, ct).ConfigureAwait(false);
            }
            finally
            {
                gate.Release();
            }
        });

        return await Task.WhenAll(tasks).ConfigureAwait(false);
    }

    private async Task<ArticleLinkCheckResult> CheckOneAsync(string url, Uri baseUri, CancellationToken ct)
    {
        try
        {
            using var response = await SendAsync(HttpMethod.Head, url, baseUri, ct).ConfigureAwait(false);

            var code = (int)response.StatusCode;

            // Algunos servidores rechazan HEAD aunque el recurso exista.
            if (code is 400 or 403 or 405 or 429 or 501)
                return await CheckWithGetAsync(url, baseUri, ct).ConfigureAwait(false);

            return Map(url, response.StatusCode);
        }
        catch (OperationCanceledException) when (!ct.IsCancellationRequested)
        {
            return new ArticleLinkCheckResult(url, null, "sin-respuesta", "Tiempo de espera agotado");
        }
        catch (HttpRequestException ex)
        {
            _logger?.LogDebug(ex, "HEAD falló para {Url}; se reintenta con GET.", url);
            return await CheckWithGetAsync(url, baseUri, ct).ConfigureAwait(false);
        }
    }

    private async Task<ArticleLinkCheckResult> CheckWithGetAsync(string url, Uri baseUri, CancellationToken ct)
    {
        try
        {
            using var response = await SendAsync(HttpMethod.Get, url, baseUri, ct).ConfigureAwait(false);

            return Map(url, response.StatusCode);
        }
        catch (OperationCanceledException) when (!ct.IsCancellationRequested)
        {
            return new ArticleLinkCheckResult(url, null, "sin-respuesta", "Tiempo de espera agotado");
        }
        catch (HttpRequestException ex)
        {
            _logger?.LogDebug(ex, "No se pudo conectar con {Url}.", url);
            return new ArticleLinkCheckResult(url, null, "sin-respuesta", "No se pudo conectar");
        }
    }

    /// <summary>Pide la dirección y sigue sus redirecciones, todo en <see cref="MaxTime"/>. Si son demasiadas, devuelve la última.</summary>
    private async Task<HttpResponseMessage> SendAsync(HttpMethod method, string url, Uri baseUri, CancellationToken ct)
    {
        using var limit = CancellationTokenSource.CreateLinkedTokenSource(ct);
        limit.CancelAfter(MaxTime);

        var current = new Uri(url);
        for (var hop = 0; ; hop++)
        {
            using var request = new HttpRequestMessage(method, current);
            request.Headers.UserAgent.ParseAdd(UserAgent);
            var response = await _http.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, limit.Token).ConfigureAwait(false);

            if ((int)response.StatusCode is not (301 or 302 or 303 or 307 or 308) || response.Headers.Location is not { } location || hop == MaxRedirects)
                return response;

            if (!Uri.TryCreate(current, location, out var next)) return response;
            // De https a http no se sigue, como hace el propio HttpClient: el enlace responde y eso basta.
            if (current.Scheme == Uri.UriSchemeHttps && next.Scheme == Uri.UriSchemeHttp) return response;

            response.Dispose();
            if (next.Scheme is not ("http" or "https") || IsBlockedHost(next, baseUri))
                throw new HttpRequestException("La redirección no lleva a una dirección pública.");
            current = next;
        }
    }

    private static ArticleLinkCheckResult Map(string url, HttpStatusCode status)
    {
        var code = (int)status;

        if (code >= 200 && code < 300)
            return new ArticleLinkCheckResult(url, code, "ok", null);

        if (code >= 300 && code < 400)
            return new ArticleLinkCheckResult(url, code, "ok", "Redirección");

        if (code is 401 or 403 or 429)
            return new ArticleLinkCheckResult(url, code, "restringido", "Requiere autenticación o limita el acceso");

        if (code is 404 or 410)
            return new ArticleLinkCheckResult(url, code, "caido", "El recurso no existe");

        if (code >= 500)
            return new ArticleLinkCheckResult(url, code, "error-servidor", "Error del servidor");

        return new ArticleLinkCheckResult(url, code, "caido", $"HTTP {code}");
    }

    private static string? Normalize(string? link, Uri baseUri)
    {
        if (string.IsNullOrWhiteSpace(link)) return null;

        var raw = WebUtility.HtmlDecode(link.Trim());
        if (raw.StartsWith('#')) return null;

        if (raw.StartsWith("mailto:", StringComparison.OrdinalIgnoreCase) ||
            raw.StartsWith("tel:", StringComparison.OrdinalIgnoreCase) ||
            raw.StartsWith("javascript:", StringComparison.OrdinalIgnoreCase) ||
            raw.StartsWith("data:", StringComparison.OrdinalIgnoreCase) ||
            raw.StartsWith("ftp:", StringComparison.OrdinalIgnoreCase))
        {
            return null;
        }

        if (raw.StartsWith("//", StringComparison.Ordinal))
            raw = $"{baseUri.Scheme}:{raw}";
        else if (raw.StartsWith("~/", StringComparison.Ordinal))
            raw = raw[1..];

        if (!WebUri.TryCreateAbsolute(raw, out var uri) &&
            !Uri.TryCreate(baseUri, raw, out uri))
        {
            return null;
        }

        if (uri.Scheme is not ("http" or "https")) return null;

        // Evita comprobar hosts privados o loopback ajenos al propio sitio (SSRF).
        if (IsBlockedHost(uri, baseUri)) return null;

        var builder = new UriBuilder(uri) { Fragment = string.Empty };
        return builder.Uri.ToString();
    }

    // Solo para no enseñar esos enlaces como caídos. Lo que impide llegar a la red interna es CreateHandler, al conectar.
    private static bool IsBlockedHost(Uri uri, Uri baseUri)
    {
        try
        {
            return !IsSameServer(uri.IdnHost, uri.Port, baseUri)
                && (uri.IsLoopback || (IPAddress.TryParse(uri.IdnHost, out var address) && !PublicAddress.IsPublic(address)));
        }
        catch (UriFormatException)
        {
            return true; // un dominio que no se puede escribir en ASCII
        }
    }

    private static bool IsSameServer(string host, int port, Uri site) =>
        port == site.Port && string.Equals(host.Trim('[', ']'), site.IdnHost.Trim('[', ']'), StringComparison.OrdinalIgnoreCase);
}
