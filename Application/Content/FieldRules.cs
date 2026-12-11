using Application.Common;
using Application.DTOs;
using Application.Services;
using Domain.Content;
using Domain.Entities;

namespace Application.Content;

/// <summary>
/// Longitud de los textos y formato de la dirección de artículos y páginas. Con lo ya guardado solo se
/// comprueba lo que cambia: el contenido antiguo que no cumple se puede seguir editando.
/// </summary>
internal static class FieldRules
{
    public static Error? Article(ArticleDto dto, Article? stored) =>
        Text(dto.Title, "El título", nameof(ArticleDto.Title), ContentLimits.ArticleTitleMin, ContentLimits.ArticleTitleMax, stored?.Title)
        ?? Slug(dto.Slug, stored?.Slug)
        ?? Text(dto.Summary, "El resumen", nameof(ArticleDto.Summary), ContentLimits.ArticleSummaryMin, ContentLimits.ArticleSummaryMax, stored?.Summary);

    public static Error? Page(PageDto dto, PageResponseDto? stored) =>
        Text(dto.Title, "El título", nameof(PageDto.Title), ContentLimits.PageTitleMin, ContentLimits.PageTitleMax, stored?.Title)
        ?? Slug(dto.Slug, stored?.Slug)
        ?? Text(dto.Subtitle, "El subtítulo", nameof(PageDto.Subtitle), 0, ContentLimits.PageSubtitleMax, stored?.Subtitle);

    private static Error? Text(string? value, string label, string field, int min, int max, string? stored)
    {
        var text = value?.Trim() ?? string.Empty;
        if (stored is not null && text == stored) return null;

        if (text.Length == 0 && min > 0)
            return Error.Validation($"{label} es obligatorio.", field);
        if (text.Length > max || text.Length < min)
        {
            return Error.Validation(
                min > 0 ? $"{label} debe tener entre {min} y {max} caracteres." : $"{label} no puede superar los {max} caracteres.",
                field);
        }

        return null;
    }

    private static Error? Slug(string? value, string? stored)
    {
        var slug = value?.Trim() ?? string.Empty;
        if (stored is not null && slug.ToLowerInvariant() == stored) return null;

        const string field = nameof(ArticleDto.Slug);
        if (slug.Length == 0)
            return Error.Validation("La dirección es obligatoria.", field);
        if (slug.Length > ContentLimits.SlugMax)
            return Error.Validation($"La dirección no puede superar los {ContentLimits.SlugMax} caracteres.", field);
        if (!SlugGenerator.IsValid(slug))
            return Error.Validation("La dirección solo admite minúsculas, números y guiones simples: sin espacios, mayúsculas, tildes ni barras.", field);
        return null;
    }
}
