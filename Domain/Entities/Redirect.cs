using Domain.Common;
using Domain.Exceptions;

namespace Domain.Entities;

/// <summary>Redirección permanente de una dirección pública antigua a otra del propio sitio.</summary>
public class Redirect
{
    private const int MaxPathLength = 300;

    private static readonly string[] ReservedPrefixes =
        ["/admin", "/mcp", "/health", "/_blazor", "/_framework", "/sitemaps", "/sitemap.xml", "/robots.txt", "/ads.txt"];

    public string Id { get; private set; } = EntityId.New();

    /// <summary>Ruta de origen, en minúsculas y sin barra final.</summary>
    public string FromPath { get; private set; } = string.Empty;

    public string ToPath { get; private set; } = string.Empty;

    /// <summary>La creó el CMS al cambiar un slug.</summary>
    public bool Automatic { get; private set; }

    public DateTime CreatedAt { get; private set; }

    public long Hits { get; private set; }

    public DateTime? LastHitAt { get; private set; }

    public static Redirect Create(string? from, string? to, bool automatic, DateTime now)
    {
        var fromPath = Normalize(from)
            ?? throw new DomainValidationException("La dirección antigua debe ser una ruta del sitio, como /articulos/mi-articulo.", nameof(FromPath));
        var toPath = Normalize(to)
            ?? throw new DomainValidationException("El destino debe ser una ruta del propio sitio, como /articulos/mi-articulo. No se admiten otros dominios.", nameof(ToPath));

        if (fromPath == "/" || IsReserved(fromPath))
            throw new DomainValidationException("Esa dirección es del sistema y no se puede redirigir.", nameof(FromPath));
        if (IsReserved(toPath))
            throw new DomainValidationException("El destino debe ser una página pública.", nameof(ToPath));
        if (fromPath == toPath)
            throw new DomainValidationException("El origen y el destino son la misma dirección.", nameof(ToPath));

        return new Redirect { FromPath = fromPath, ToPath = toPath, Automatic = automatic, CreatedAt = now };
    }

    /// <summary>Forma canónica de una ruta del sitio, o <c>null</c> si no lo es.</summary>
    public static string? Normalize(string? path)
    {
        var value = path?.Trim() ?? string.Empty;
        if (value.Length is 0 or > MaxPathLength || value[0] != '/'
            || value.StartsWith("//", StringComparison.Ordinal)
            || value.Any(c => char.IsWhiteSpace(c) || char.IsControl(c) || c is '\\' or '?' or '#'))
            return null;

        var trimmed = value.TrimEnd('/').ToLowerInvariant();
        return trimmed.Length == 0 ? "/" : trimmed;
    }

    private static bool IsReserved(string path) =>
        ReservedPrefixes.Any(p => path == p || path.StartsWith(p + "/", StringComparison.Ordinal));
}
