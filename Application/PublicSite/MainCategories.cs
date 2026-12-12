using Application.DTOs;

namespace Application.PublicSite;

/// <summary>Categorías principales que se ofrecen como filtro de Publicaciones.</summary>
public static class MainCategories
{
    /// <summary>Principales activas con artículos publicados, en su orden.</summary>
    public static async Task<List<CategoryResponseDto>> GetMainCategoriesAsync(
        this IPublicContentReader reader, IEnumerable<CategoryResponseDto> categories, CancellationToken ct = default)
    {
        var counts = await reader.GetArticleCountsByCategoryAsync(ct);
        return categories
            .Where(c => string.IsNullOrEmpty(c.ParentId) && c.IsActive && counts.GetValueOrDefault(c.Id) > 0)
            .OrderBy(c => c.Order)
            .ToList();
    }
}
