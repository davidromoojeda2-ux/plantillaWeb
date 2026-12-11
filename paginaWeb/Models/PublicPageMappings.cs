using Application.DTOs;
using Application.Mappers;
using Application.PublicSite;
using Application.Solar;
using Application.Solar.Presentation;
using paginaWeb.Models.Calculadora;
using paginaWeb.Models.Autores;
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
            MostRead: data.MostRead.Select(article => Card(article, data.Images, categoryName)).ToList(),
            Order: data.Order,
            MainCategories: data.MainCategories);
    }

    public static PublicacionesPageViewModel ToViewModel(this PublicationsPageData data) =>
        new(
            Query: data.Query,
            CurrentPage: data.CurrentPage,
            TotalPages: data.TotalPages,
            TotalCount: data.TotalCount,
            Items: Cards(data.Items, data.Images, data.CategoryNames),
            Suggestions: Cards(data.Suggestions, data.Images, data.CategoryNames),
            Categories: data.Categories,
            Category: data.Category,
            Order: data.Order);

    public static AuthorPageViewModel ToViewModel(this AuthorPageData data) =>
        new(
            Author: data.Author,
            CurrentPage: data.CurrentPage,
            TotalPages: data.TotalPages,
            TotalCount: data.TotalCount,
            Articles: Cards(data.Articles, data.Images, data.CategoryNames));

    public static CalculatorPageViewModel ToViewModel(this SolarCalculatorPageData data) =>
        new(
            data.Status,
            data.Locations,
            data.ExampleAnswers,
            SolarEstimateResponse.From(data.Example, data.ExampleAnswers),
            data.Related is { } related
                ? related.Articles.Select(a => Card(a, related.Images, related.CategoryName)).ToList()
                : []);

    private static List<ArticleCardViewModel> Cards(
        IEnumerable<ArticleResponseDto> articles,
        IReadOnlyDictionary<string, ImageMetadataResponseDto> images,
        IReadOnlyDictionary<string, string> categoryNames) =>
        articles
            .Select(article => Card(
                article,
                images,
                article.CategoryId != null && categoryNames.TryGetValue(article.CategoryId, out var name) ? name : "General"))
            .ToList();

    private static ArticleCardViewModel Card(
        ArticleResponseDto article,
        IReadOnlyDictionary<string, ImageMetadataResponseDto> images,
        string categoryName)
    {
        var cover = article.CoverImageId != null && images.TryGetValue(article.CoverImageId, out var image) ? image : null;
        var imageUrl = ImageMapper.GetCardUrl(article, cover);
        return new ArticleCardViewModel(
            article, imageUrl, categoryName,
            ImageMapper.GetSrcSetForUrl(cover, imageUrl),
            ImageMapper.GetObjectPosition(cover, imageUrl));
    }
}
