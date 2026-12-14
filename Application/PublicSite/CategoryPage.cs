using Application.Common;
using Application.DTOs;

namespace Application.PublicSite;

/// <summary>Página de una categoría o subcategoría con sus artículos publicados.</summary>
public sealed record CategoryPageData(
    CategoryResponseDto Category,
    CategoryResponseDto? ParentCategory,
    List<CategoryResponseDto> Subcategories,
    List<ArticleResponseDto> Articles,
    long TotalCount,
    int CurrentPage,
    int PageSize,
    Dictionary<string, ImageMetadataResponseDto> Images,
    /// <summary>Más leídos de la categoría; solo en la primera página.</summary>
    List<ArticleResponseDto> MostRead,
    ArticleListOrder Order)
{
    public int TotalPages => (int)Math.Ceiling((double)TotalCount / PageSize);
}

public sealed record GetCategoryPageQuery(string Slug, int Page = 1, ArticleListOrder Order = ArticleListOrder.Newest) : IQuery<CategoryPageData>;

public sealed class GetCategoryPageHandler(IPublicContentReader reader) : IQueryHandler<GetCategoryPageQuery, CategoryPageData>
{
    /// <summary>1 destacada (en el hero) + 9 en la rejilla de 3 columnas, que queda completa.</summary>
    public const int PageSize = 10;
    public const int MostReadCount = 4;

    public async Task<Result<CategoryPageData>> HandleAsync(GetCategoryPageQuery query, CancellationToken ct = default)
    {
        var category = await reader.GetCategoryBySlugAsync(query.Slug, ct);
        if (category is null)
            return Error.NotFound("La categoría no existe.");

        var allCategories = await reader.GetCategoriesAsync(ct);
        CategoryResponseDto? parentCategory = null;

        // Una subcategoría muestra a sus hermanas; una categoría raíz, a sus hijas.
        var siblingsOf = category.Id;
        if (!string.IsNullOrEmpty(category.ParentId))
        {
            parentCategory = allCategories.FirstOrDefault(c => c.Id == category.ParentId)
                             ?? await reader.GetCategoryByIdAsync(category.ParentId, ct);
            siblingsOf = category.ParentId;
        }

        var subcategories = allCategories
            .Where(c => c.ParentId == siblingsOf && c.IsActive)
            .OrderBy(c => c.Order)
            .ToList();

        // ?page=0 o negativa llega de la URL: se trata como la primera en vez de pedir un salto negativo.
        var page = Math.Max(1, query.Page);
        var (articles, total) = await reader.GetArticlesByCategoryAsync(category.Id, page, PageSize, query.Order, ct);
        var mostRead = page == 1
            ? await reader.GetMostReadArticlesByCategoryAsync(category.Id, MostReadCount, ct)
            : [];
        var images = await reader.GetImagesAsync(
            articles.Select(a => a.CoverImageId).Where(id => !string.IsNullOrEmpty(id))!, ct);

        return new CategoryPageData(category, parentCategory, subcategories, articles, total, page, PageSize, images, mostRead, query.Order);
    }
}
