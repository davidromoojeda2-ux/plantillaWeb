using Application.DTOs;
using Application.Mappers;

namespace paginaWeb.Models.Home;

// ─── Tarjetas de publicación (Home, Categoría, Publicaciones) ─────────────────
// Son exclusivos de la capa de vista: no alteran DTOs, servicios ni la API.

/// <summary>Imagen de tarjeta con dimensiones explícitas para evitar saltos de layout (CLS).</summary>
public sealed record CardImage(
    string? Url, string Alt, int Width, int Height, string? SrcSet = null, string? ObjectPosition = null)
{
    public bool HasUrl => !string.IsNullOrWhiteSpace(Url);

    /// <summary>Valor del atributo <c>style</c>: solo existe si la imagen tiene punto focal.</summary>
    public string? PositionStyle => ObjectPosition is null ? null : $"object-position: {ObjectPosition}";
}

/// <summary>Tarjeta de la cuadrícula "Últimas publicaciones" y catálogo general de artículos.</summary>
public sealed record PostCardViewModel(
    string Title,
    string Excerpt,
    string Category,
    DateTime? PublishedAt,
    string Href,
    CardImage Image,
    long ViewCount = 0,
    int? Rank = null,
    int ReadingMinutes = 0)
{
    public static PostCardViewModel FromArticle(
        paginaWeb.Models.Category.ArticleCardViewModel item,
        string? href = null)
    {
        var slug = item.Article?.Slug ?? string.Empty;
        var finalHref = !string.IsNullOrWhiteSpace(href) ? href : $"/articulos/{slug}";
        var title = item.Article?.Title ?? "Publicación";
        var excerpt = item.Article?.Summary ?? string.Empty;
        var category = !string.IsNullOrWhiteSpace(item.CategoryName) ? item.CategoryName : "Actualidad";
        var imageUrl = !string.IsNullOrWhiteSpace(item.ImageUrl) ? item.ImageUrl : item.Article?.CoverImageUrl;

        return new PostCardViewModel(
            Title: title,
            Excerpt: excerpt,
            Category: category,
            PublishedAt: item.Article?.PublishedAt,
            Href: finalHref,
            Image: new CardImage(
                Url: imageUrl,
                Alt: title,
                Width: 800,
                Height: 500,
                SrcSet: item.ImageSrcSet,
                ObjectPosition: item.ImageObjectPosition),
            ViewCount: item.Article?.ViewCount ?? 0,
            ReadingMinutes: item.Article?.ReadingTimeMinutes ?? 0
        );
    }

    /// <summary>Tarjetas numeradas desde 1, en el orden recibido.</summary>
    public static List<PostCardViewModel> Ranked(
        IReadOnlyList<paginaWeb.Models.Category.ArticleCardViewModel>? items,
        Func<string, string?> href) =>
        (items ?? [])
            .Select((item, index) => FromArticle(item, href(item.Article.Slug)) with { Rank = index + 1 })
            .ToList();

    /// <summary>Tarjeta de un artículo relacionado, con su portada ya resuelta.</summary>
    public static PostCardViewModel FromRelated(
        ArticleResponseDto article,
        IReadOnlyDictionary<string, ImageMetadataResponseDto> images,
        string? categoryName,
        string? href)
    {
        var cover = article.CoverImageId is not null ? images.GetValueOrDefault(article.CoverImageId) : null;
        var url = ImageMapper.GetCardUrl(article, cover);
        return FromArticle(
            new paginaWeb.Models.Category.ArticleCardViewModel(
                article, url, categoryName ?? string.Empty, ImageMapper.GetSrcSetForUrl(cover, url),
                ImageMapper.GetObjectPosition(cover, url)),
            href);
    }
}
