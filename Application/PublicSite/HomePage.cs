using Application.Common;
using Application.Configuration;
using Application.DTOs;

namespace Application.PublicSite;

/// <summary>Datos de la portada: destacados, últimos, más leídos, categorías e imágenes de portada.</summary>
public sealed record HomePageData(
    List<ArticleResponseDto> Featured,
    List<ArticleResponseDto> MostRead,
    List<ArticleResponseDto> Recent,
    long TotalPublished,
    List<CategoryResponseDto> Categories,
    Dictionary<string, ImageMetadataResponseDto> Images);

public sealed record GetHomePageQuery : IQuery<HomePageData>;

public sealed class GetHomePageHandler(IPublicContentReader reader) : IQueryHandler<GetHomePageQuery, HomePageData>
{
    public const int MostReadCount = 5;
    public const int RecentCount = 50;

    public async Task<Result<HomePageData>> HandleAsync(GetHomePageQuery query, CancellationToken ct = default)
    {
        var featured = await reader.GetFeaturedArticlesAsync(ArticleDisplayLimits.HeroFeaturedLimit, ct);
        var mostRead = await reader.GetMostReadArticlesAsync(MostReadCount, ct);
        var (recent, totalPublished) = await reader.GetPublishedArticlesAsync(1, RecentCount, ct);
        var categories = await reader.GetCategoriesAsync(ct);
        var images = await reader.GetImagesAsync(
            recent.Concat(featured).Concat(mostRead)
                .Select(a => a.CoverImageId)
                .Where(id => !string.IsNullOrEmpty(id))!,
            ct);

        return new HomePageData(featured, mostRead, recent, totalPublished, categories, images);
    }
}
