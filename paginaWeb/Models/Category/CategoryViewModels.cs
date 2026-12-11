using Application.DTOs;
using Application.PublicSite;

namespace paginaWeb.Models.Category;

/// <summary>
/// Representa los datos requeridos para renderizar una tarjeta de artículo estándar
/// en el listado de categoría.
/// </summary>
public sealed record ArticleCardViewModel(
    ArticleResponseDto Article,
    string? ImageUrl,
    string CategoryName,
    string? ImageSrcSet = null,
    string? ImageObjectPosition = null)
{
    public static implicit operator (ArticleResponseDto Article, string? ImageUrl, string? CategoryName)(ArticleCardViewModel vm)
        => (vm.Article, vm.ImageUrl, vm.CategoryName);
}

/// <summary>
/// ViewModel fuertemente tipado para la vista de listado por categoría.
/// Soporta tanto categorías principales como subcategorías, proveyendo acceso
/// a la categoría padre, subcategoría actual y lista de subcategorías asociadas.
/// </summary>
public sealed record CategoryPageViewModel(
    CategoryResponseDto Category,
    int CurrentPage,
    int TotalPages,
    long TotalCount,
    IReadOnlyList<ArticleCardViewModel> Articles,
    CategoryResponseDto? ParentCategory = null,
    IReadOnlyList<CategoryResponseDto>? Subcategories = null,
    IReadOnlyList<ArticleCardViewModel>? MostRead = null,
    ArticleListOrder Order = ArticleListOrder.Newest,
    IReadOnlyList<CategoryResponseDto>? MainCategories = null);

/// <summary>
/// Orden del listado en la URL (<c>?orden=mas-leidos</c>). El orden por fecha es el de siempre y no
/// lleva parámetro; un valor desconocido se trata como ese orden.
/// </summary>
public static class ArticleListOrderQuery
{
    public const string Key = "orden";
    public const string MostRead = "mas-leidos";

    public static ArticleListOrder Parse(string? value) =>
        string.Equals(value, MostRead, StringComparison.OrdinalIgnoreCase) ? ArticleListOrder.MostRead : ArticleListOrder.Newest;

    public static string? ToQueryValue(this ArticleListOrder order) =>
        order == ArticleListOrder.MostRead ? MostRead : null;
}
