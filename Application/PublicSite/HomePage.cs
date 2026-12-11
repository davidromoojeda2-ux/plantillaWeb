using Application.Common;
using Application.Configuration;
using Application.DTOs;

namespace Application.PublicSite;

/// <summary>Datos de la portada: destacados, últimos, más leídos, categorías con su recuento e imágenes de portada.</summary>
public sealed record HomePageData(
    List<ArticleResponseDto> Featured,
    List<ArticleResponseDto> MostRead,
    List<ArticleResponseDto> Recent,
    List<CategoryResponseDto> Categories,
    /// <summary>Artículos publicados por categoría principal.</summary>
    Dictionary<string, long> ArticleCounts,
    Dictionary<string, ImageMetadataResponseDto> Images);

public sealed record GetHomePageQuery : IQuery<HomePageData>;

public sealed class GetHomePageHandler(IPublicContentReader reader) : IQueryHandler<GetHomePageQuery, HomePageData>
{
    public const int MostReadCount = 4;
    /// <summary>1 destacada y 4 en la rejilla de «Lo último».</summary>
    public const int RecentCount = 5;

    public async Task<Result<HomePageData>> HandleAsync(GetHomePageQuery query, CancellationToken ct = default)
    {
        var featured = await reader.GetFeaturedArticlesAsync(ArticleDisplayLimits.HeroFeaturedLimit, ct);
        var mostRead = await reader.GetMostReadArticlesAsync(MostReadCount, ct);
        var (recent, _) = await reader.GetPublishedArticlesAsync(1, RecentCount, ArticleListOrder.Newest, ct);
        var categories = await reader.GetCategoriesAsync(ct);
        var articleCounts = await reader.GetArticleCountsByCategoryAsync(ct);
        var images = await reader.GetImagesAsync(
            recent.Concat(featured).Concat(mostRead)
                .Select(a => a.CoverImageId)
                .Where(id => !string.IsNullOrEmpty(id))!,
            ct);

        return new HomePageData(featured, mostRead, recent, categories, articleCounts, images);
    }
}
