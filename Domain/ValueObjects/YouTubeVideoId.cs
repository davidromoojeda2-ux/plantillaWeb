using System.Text.RegularExpressions;

namespace Domain.ValueObjects;

/// <summary>Identificador de un vídeo de YouTube, sacado de él mismo o de cualquiera de sus direcciones.</summary>
public static partial class YouTubeVideoId
{
    private static readonly HashSet<string> Hosts = new(StringComparer.OrdinalIgnoreCase)
    {
        "youtube.com", "www.youtube.com", "m.youtube.com", "music.youtube.com", "youtube-nocookie.com", "www.youtube-nocookie.com"
    };

    /// <summary>Devuelve <c>null</c> si el texto no identifica un vídeo.</summary>
    public static string? Parse(string? value)
    {
        var text = value?.Trim() ?? string.Empty;
        if (IdPattern().IsMatch(text)) return text;
        if (!Uri.TryCreate(text, UriKind.Absolute, out var uri) || uri.Scheme is not ("https" or "http")) return null;

        var path = uri.AbsolutePath.Split('/', StringSplitOptions.RemoveEmptyEntries);
        var id = path switch
        {
            [var first, ..] when uri.Host.Equals("youtu.be", StringComparison.OrdinalIgnoreCase) => first,
            _ when !Hosts.Contains(uri.Host) => null,
            ["watch"] => WatchPattern().Match(uri.Query) is { Success: true } match ? match.Groups[1].Value : null,
            ["embed" or "shorts" or "live" or "v", var second, ..] => second,
            _ => null
        };
        return id is not null && IdPattern().IsMatch(id) ? id : null;
    }

    [GeneratedRegex(@"^[A-Za-z0-9_-]{11}\z")] private static partial Regex IdPattern();
    [GeneratedRegex(@"[?&]v=([^&]+)")] private static partial Regex WatchPattern();
}
