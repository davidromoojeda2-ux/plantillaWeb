using Application.Configuration;
using Application.DTOs;
using Application.Mappers;

namespace paginaWeb.Models.Home;

/// <summary>
/// Construye el <see cref="HomePageViewModel"/> a partir de los datos entregados por
/// los servicios de la aplicación en <c>HomeController.Index</c>.
/// </summary>
public static class HomePageViewModelFactory
{
    /// <summary>Entradas de la rejilla 2 × 2 que acompaña a la publicación más reciente.</summary>
    public const int LatestCount = 4;
    public const int GuideCount = 3;

    private const int CardImageWidth = 800;
    private const int CardImageHeight = 500; // relación 16:10

    public static HomePageViewModel Create(
        IReadOnlyList<ArticleResponseDto> recent,
        IReadOnlyList<ArticleResponseDto> featured,
        IReadOnlyList<CategoryResponseDto> allCategories,
        IReadOnlyDictionary<string, ImageMetadataResponseDto> images,
        Func<string, string> articleHref,
        string? publicationsHref = null,
        IReadOnlyList<ArticleResponseDto>? mostRead = null,
        IReadOnlyDictionary<string, long>? articleCounts = null)
    {
        var categoryNames = allCategories.ToDictionary(c => c.Id, c => c.Name);

        PostCardViewModel Card(ArticleResponseDto article, int? rank = null) => new(
            article.Title,
            article.Summary,
            CategoryName(article, categoryNames, "Actualidad"),
            article.PublishedAt,
            articleHref(article.Slug),
            ResolveImage(article, images),
            ViewCount: article.ViewCount,
            Rank: rank,
            ReadingMinutes: article.ReadingTimeMinutes);

        // Hero: primero los destacados y después los últimos, cuyas portadas se alternan de fondo.
        var hero = new HeroViewModel(
            Title: SiteBrand.Name,
            Subtitle: "Información completa para producir, almacenar y aprovechar tu propia energía y alcanzar la autonomía energética.",
            Images: featured.Concat(recent)
                .DistinctBy(a => a.Id)
                .Take(ArticleDisplayLimits.HeroFeaturedLimit)
                .Select(a => ResolveImage(a, images))
                .Where(img => img.HasUrl)
                .ToList());

        var latest = recent.Take(LatestCount + 1).ToList();
        var latestIds = latest.Select(a => a.Id).ToHashSet();

        // Guías esenciales: los destacados del equipo editorial, primero los que no están ya en «Lo último».
        var guides = featured
            .OrderBy(a => latestIds.Contains(a.Id))
            .Take(GuideCount)
            .Select(a => Card(a))
            .ToList();

        var topics = allCategories
            .Where(c => c.IsActive && string.IsNullOrEmpty(c.ParentId))
            .OrderBy(c => c.Order)
            .Select(c => new TopicViewModel(c.Name, c.Slug, articleCounts?.GetValueOrDefault(c.Id) ?? 0))
            .Where(t => t.ArticleCount > 0)
            .ToList();

        return new HomePageViewModel(
            Hero: hero,
            Lead: latest.Count > 0 ? Card(latest[0]) : null,
            Latest: latest.Skip(1).Select(a => Card(a)).ToList(),
            MostRead: (mostRead ?? []).Select((a, index) => Card(a, index + 1)).ToList(),
            Guides: guides,
            Topics: topics,
            PublicationsHref: publicationsHref);
    }

    private static string CategoryName(
        ArticleResponseDto article,
        IReadOnlyDictionary<string, string> categories,
        string fallback) =>
        article.CategoryId != null && categories.TryGetValue(article.CategoryId, out var name)
            ? name
            : fallback;

    /// <summary>Misma prioridad que la vista anterior: CoverImageUrl → variante optimizada.</summary>
    private static CardImage ResolveImage(
        ArticleResponseDto article,
        IReadOnlyDictionary<string, ImageMetadataResponseDto> images)
    {
        ImageMetadataResponseDto? cover = null;
        if (article.CoverImageId != null)
            images.TryGetValue(article.CoverImageId, out cover);

        var url = !string.IsNullOrWhiteSpace(article.CoverImageUrl)
            ? article.CoverImageUrl
            : ImageMapper.GetUrlForWidth(cover, CardImageWidth) ?? ImageMapper.GetBestUrl(cover);

        // Solo se adjunta srcset si la URL mostrada pertenece a las variantes registradas.
        var srcSet = ImageMapper.GetSrcSetForUrl(cover, url);

        var alt = !string.IsNullOrWhiteSpace(cover?.Alt) ? cover!.Alt : article.Title;

        return new CardImage(url, alt, CardImageWidth, CardImageHeight, srcSet, ImageMapper.GetObjectPosition(cover, url));
    }
}
