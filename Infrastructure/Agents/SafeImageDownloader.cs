using System.Net;
using System.Net.Sockets;
using Application.Agents;
using Application.Common;
using Microsoft.Extensions.Logging;

namespace Infrastructure.Agents;

/// <summary>
/// Descarga imágenes para la biblioteca. La IP se comprueba al abrir la conexión (no antes), así que ni
/// una redirección ni un cambio de DNS pueden llevar la petición a una dirección interna.
/// </summary>
public sealed class SafeImageDownloader(HttpClient http, ILogger<SafeImageDownloader> logger) : IRemoteImageDownloader
{
    public const int MaxBytes = 10 * 1024 * 1024;
    private const int MaxRedirects = 3;

    private static readonly Error TooLarge = Error.Validation($"La imagen supera {MaxBytes / (1024 * 1024)} MB.");
    private static readonly Error Unreachable = Error.Validation("No se pudo descargar la imagen de esa dirección.");

    public static SocketsHttpHandler CreateHandler() => new()
    {
        AllowAutoRedirect = false,
        UseProxy = false,
        UseCookies = false,
        ConnectCallback = ConnectToPublicAddressAsync
    };

    public async Task<Result<RemoteImage>> DownloadAsync(Uri url, CancellationToken ct = default)
    {
        try
        {
            for (var hop = 0; hop <= MaxRedirects; hop++)
            {
                if (!url.IsAbsoluteUri || url.Scheme != Uri.UriSchemeHttps || url.UserInfo.Length > 0)
                    return Error.Validation("La imagen debe estar en una dirección https sin usuario ni contraseña.");

                using var response = await http.GetAsync(url, HttpCompletionOption.ResponseHeadersRead, ct);

                if ((int)response.StatusCode is >= 300 and < 400 && response.Headers.Location is { } location)
                {
                    url = new Uri(url, location);
                    continue;
                }

                if (!response.IsSuccessStatusCode)
                    return Error.Validation($"La dirección de la imagen respondió {(int)response.StatusCode}.");
                if (response.Content.Headers.ContentType?.MediaType?.StartsWith("image/", StringComparison.OrdinalIgnoreCase) != true)
                    return Error.Validation("La dirección no devuelve una imagen.");
                if (response.Content.Headers.ContentLength > MaxBytes)
                    return TooLarge;

                var content = await ReadLimitedAsync(response.Content, ct);
                return content is null ? TooLarge : new RemoteImage(content, FileNameOf(url));
            }

            return Error.Validation("La dirección de la imagen redirige demasiadas veces.");
        }
        catch (Exception ex) when (ex is HttpRequestException or IOException
                                   || (ex is OperationCanceledException && !ct.IsCancellationRequested))
        {
            // El mismo mensaje si la dirección es interna o si no responde: no sirve para explorar la red.
            logger.LogInformation(ex, "No se descargó la imagen de {Host}.", url.Host);
            return Unreachable;
        }
    }

    private static async Task<byte[]?> ReadLimitedAsync(HttpContent content, CancellationToken ct)
    {
        await using var source = await content.ReadAsStreamAsync(ct);
        using var buffer = new MemoryStream();
        var chunk = new byte[81920];
        int read;
        while ((read = await source.ReadAsync(chunk, ct)) > 0)
        {
            if (buffer.Length + read > MaxBytes) return null;
            buffer.Write(chunk, 0, read);
        }

        return buffer.ToArray();
    }

    private static string FileNameOf(Uri url)
    {
        var name = Path.GetFileName(Uri.UnescapeDataString(url.AbsolutePath));
        name = string.Concat(name.Select(c => char.IsLetterOrDigit(c) || c is '.' or '-' or '_' ? c : '-')).Trim('.', '-');
        return name.Length == 0 ? "imagen" : name[..Math.Min(name.Length, 120)];
    }

    private static async ValueTask<Stream> ConnectToPublicAddressAsync(SocketsHttpConnectionContext context, CancellationToken ct)
    {
        var addresses = await Dns.GetHostAddressesAsync(context.DnsEndPoint.Host, ct);
        var allowed = addresses.Where(PublicAddress.IsPublic).ToArray();
        if (allowed.Length == 0)
            throw new HttpRequestException("La dirección no es pública.");

        var socket = new Socket(SocketType.Stream, ProtocolType.Tcp) { NoDelay = true };
        try
        {
            await socket.ConnectAsync(allowed, context.DnsEndPoint.Port, ct);
            return new NetworkStream(socket, ownsSocket: true);
        }
        catch
        {
            socket.Dispose();
            throw;
        }
    }
}
