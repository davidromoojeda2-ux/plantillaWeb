using Application.Common;
using Application.DTOs;

namespace Application.PublicSite;

/// <summary>Listado de publicaciones, con su filtro y su orden, o resultados de búsqueda.</summary>
public sealed record PublicationsPageData(
    string Query,
    List<ArticleResponseDto> Items,
    long TotalCount,
    int CurrentPage,
    int PageSize,
    /// <summary>Nombre de cada categoría por identificador.</summary>
    Dictionary<string, string> CategoryNames,
    Dictionary<string, ImageMetadataResponseDto> Images,
    /// <summary>Artículos más leídos que se proponen cuando una búsqueda no encuentra nada.</summary>
    List<ArticleResponseDto> Suggestions,
    /// <summary>Categorías por las que se puede filtrar; vacío en una búsqueda.</summary>
    List<CategoryResponseDto> Categories,
    /// <summary>Categoría elegida; <c>null</c> si se ven todas.</summary>
    CategoryResponseDto? Category,
    ArticleListOrder Order)
{
    public int TotalPages => (int)Math.Ceiling((double)TotalCount / PageSize);
}

/// <summary>La búsqueda ordena por relevancia: no usa <paramref name="CategorySlug"/> ni <paramref name="Order"/>.</summary>
public sealed record GetPublicationsPageQuery(
    string? Query, int Page = 1, string? CategorySlug = null, ArticleListOrder Order = ArticleListOrder.Newest) : IQuery<PublicationsPageData>;

public sealed class GetPublicationsPageHandler(IPublicContentReader reader) : IQueryHandler<GetPublicationsPageQuery, PublicationsPageData>
{
    public const int PageSize = 9;
    public const int SuggestionCount = 4;

    public async Task<Result<PublicationsPageData>> HandleAsync(GetPublicationsPageQuery query, CancellationToken ct = default)
    {
        var text = query.Query?.Trim() ?? string.Empty;
        // ?page=0 o negativa llega de la URL: se trata como la primera en vez de pedir un salto negativo.
        var page = Math.Max(1, query.Page);
        var allCategories = await reader.GetCategoriesAsync(ct);
        var filters = text.Length == 0 ? await reader.GetMainCategoriesAsync(allCategories, ct) : [];
        var category = filters.FirstOrDefault(c => string.Equals(c.Slug, query.CategorySlug, StringComparison.OrdinalIgnoreCase));

        var (items, total) = text.Length > 0
            ? await reader.SearchArticlesAsync(text, page, PageSize, ct)
            : category is not null
                ? await reader.GetArticlesByCategoryAsync(category.Id, page, PageSize, query.Order, ct)
                : await reader.GetPublishedArticlesAsync(page, PageSize, query.Order, ct);

        var suggestions = text.Length > 0 && total == 0
            ? await reader.GetMostReadArticlesAsync(SuggestionCount, ct)
            : [];

        var categoryNames = allCategories.ToDictionary(c => c.Id, c => c.Name);
        var images = await reader.GetImagesAsync(
            items.Select(a => a.CoverImageId).Where(id => !string.IsNullOrEmpty(id))!, ct);

        return new PublicationsPageData(text, items, total, page, PageSize, categoryNames, images, suggestions, filters, category, query.Order);
    }
}
