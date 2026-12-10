using Application.DTOs;
using Application.Mappers;
using Application.PublicSite;
using paginaWeb.Models.Category;
using paginaWeb.Models.Publicaciones;

namespace paginaWeb.Models;

/// <summary>Convierte los datos de las consultas de página en los modelos de las vistas de listados.</summary>
public static class PublicPageMappings
{
    public static CategoryPageViewModel ToViewModel(this CategoryPageData data)
    {
        var categoryName = data.ParentCategory is not null
            ? $"{data.ParentCategory.Name} • {data.Category.Name}"
            : data.Category.Name;

        return new CategoryPageViewModel(
            Category: data.Category,
            CurrentPage: data.CurrentPage,
            TotalPages: data.TotalPages,
            TotalCount: data.TotalCount,
            Articles: data.Articles.Select(article => Card(article, data.Images, categoryName)).ToList(),
            ParentCategory: data.ParentCategory,
            Subcategories: data.Subcategories,
            MostRead: data.MostRead.Select(article => Card(article, data.Images, categoryName)).ToList());
    }

    public static PublicacionesPageViewModel ToViewModel(this PublicationsPageData data) =>
        new(
            Query: data.Query,
            CurrentPage: data.CurrentPage,
            TotalPages: data.TotalPages,
            TotalCount: data.TotalCount,
            Items: Cards(data.Items, data),
            Suggestions: Cards(data.Suggestions, data));

    private static List<ArticleCardViewModel> Cards(IEnumerable<ArticleResponseDto> articles, PublicationsPageData data) =>
        articles
            .Select(article => Card(
                article,
                data.Images,
                article.CategoryId != null && data.CategoryNames.TryGetValue(article.CategoryId, out var name) ? name : "General"))
            .ToList();

    private static ArticleCardViewModel Card(
        ArticleResponseDto article,
        IReadOnlyDictionary<string, ImageMetadataResponseDto> images,
        string categoryName)
    {
        var cover = article.CoverImageId != null && images.TryGetValue(article.CoverImageId, out var image) ? image : null;
        var imageUrl = ImageMapper.GetCardUrl(article, cover);
        return new ArticleCardViewModel(article, imageUrl, categoryName, ImageMapper.GetSrcSetForUrl(cover, imageUrl));
    }
}
