using Domain.Content;

namespace Domain.ValueObjects;

/// <summary>
/// URL validada para recursos editoriales. Solo admite rutas relativas al sitio
/// o URLs absolutas HTTPS; la allowlist de hosts se aplica en aplicación.
/// </summary>
public sealed class SafeUrl
{
    public string Value { get; private set; } = string.Empty;

    public string? Host { get; private set; }

    public bool IsRelative { get; private set; }

    private SafeUrl()
    {
    }

    private SafeUrl(string value, string? host, bool isRelative)
    {
        Value = value;
        Host = host;
        IsRelative = isRelative;
    }

    public static SafeUrl CreateImageUrl(string? value, int maxLength = ContentLimits.MaxUrlLength) =>
        Create(value, maxLength, "de la imagen");

    public static SafeUrl CreateLinkUrl(string? value, int maxLength = ContentLimits.MaxUrlLength) =>
        Create(value, maxLength, "del enlace");

    private static SafeUrl Create(string? value, int maxLength, string what)
    {
        var candidate = (value ?? string.Empty).Trim();
        if (candidate.Length == 0)
            throw new ArgumentException($"La URL {what} es obligatoria.");

        if (candidate.Length > maxLength)
            throw new ArgumentException($"La URL supera el máximo de {maxLength} caracteres.");

        if (candidate.StartsWith("//", StringComparison.Ordinal) || candidate.Contains('\\'))
            throw new ArgumentException($"La URL {what} no es válida.");

        if (candidate.StartsWith('/'))
        {
            return new SafeUrl(candidate, null, true);
        }

        if (!Uri.TryCreate(candidate, UriKind.Absolute, out var uri))
            throw new ArgumentException($"La URL {what} no es válida.");

        if (uri.Scheme is not "https")
            throw new ArgumentException($"La URL {what} debe usar https.");

        if (string.IsNullOrWhiteSpace(uri.Host) || !string.IsNullOrEmpty(uri.UserInfo))
            throw new ArgumentException($"La URL {what} no es válida.");

        return new SafeUrl(uri.ToString(), uri.Host, false);
    }
}
