using Domain.Exceptions;

namespace Domain.Content;

/// <summary>Etiquetas de una imagen o de un documento de la biblioteca.</summary>
public static class MediaTags
{
    public const int MaxTags = 20;
    public const int MaxLength = 40;

    /// <summary>Recorta, pasa a minúsculas y quita las vacías y las repetidas, conservando el orden.</summary>
    public static List<string> Normalize(IEnumerable<string?>? tags)
    {
        var normalized = (tags ?? [])
            .Select(tag => (tag ?? string.Empty).Trim().ToLowerInvariant())
            .Where(tag => tag.Length > 0)
            .Distinct()
            .ToList();

        if (normalized.Any(tag => tag.Length > MaxLength))
            throw new DomainValidationException($"Cada etiqueta admite hasta {MaxLength} caracteres.", "Tags");
        if (normalized.Count > MaxTags)
            throw new DomainValidationException($"Puedes poner hasta {MaxTags} etiquetas.", "Tags");

        return normalized;
    }
}
