using Application.DTOs;
using Application.Services;

namespace Application.PublicSite;

/// <summary>
/// Fachada de lectura del sitio público (plan, sección 3): lo único que usan las consultas de página.
/// Solo devuelve contenido visible para el público. Hoy se apoya en los servicios de la aplicación; con
/// el CMS como API (plan futuro) bastará otra implementación.
/// </summary>
public interface IPublicContentReader
{
    Task<List<ArticleResponseDto>> GetFeaturedArticlesAsync(int take, CancellationToken ct = default);

    Task<List<ArticleResponseDto>> GetMostReadArticlesAsync(int take, CancellationToken ct = default);

    Task<List<ArticleResponseDto>> GetMostReadArticlesByCategoryAsync(string categoryId, int take, CancellationToken ct = default);

    Task<(List<ArticleResponseDto> Items, long Total)> GetPublishedArticlesAsync(int page, int pageSize, ArticleListOrder order, CancellationToken ct = default);

    Task<(List<ArticleResponseDto> Items, long Total)> SearchArticlesAsync(string query, int page, int pageSize, CancellationToken ct = default);

    Task<(List<ArticleResponseDto> Items, long Total)> GetArticlesByCategoryAsync(string categoryId, int page, int pageSize, ArticleListOrder order, CancellationToken ct = default);

    /// <summary>Artículo publicado con ese slug; <c>null</c> si no existe o no está publicado.</summary>
    Task<ArticleResponseDto?> GetPublishedArticleAsync(string slug, CancellationToken ct = default);

    Task<List<ArticleResponseDto>> GetRecommendedArticlesAsync(string articleId, string? categoryId, int take, CancellationToken ct = default);

    Task<(ArticleResponseDto? Previous, ArticleResponseDto? Next)> GetAdjacentArticlesAsync(string articleId, DateTime? publishedAt, CancellationToken ct = default);

    /// <summary>Suma una lectura al artículo. Es la única escritura del lector.</summary>
    Task RegisterArticleViewAsync(string articleId, CancellationToken ct = default);

    Task<List<CommentResponseDto>> GetApprovedCommentsAsync(string articleId, CancellationToken ct = default);

    Task<List<CategoryResponseDto>> GetCategoriesAsync(CancellationToken ct = default);

    /// <summary>Artículos publicados por categoría principal, contando los de sus subcategorías.</summary>
    Task<Dictionary<string, long>> GetArticleCountsByCategoryAsync(CancellationToken ct = default);

    Task<CategoryResponseDto?> GetCategoryByIdAsync(string id, CancellationToken ct = default);

    Task<CategoryResponseDto?> GetCategoryBySlugAsync(string slug, CancellationToken ct = default);

    Task<AuthorDto?> GetAuthorAsync(string id, CancellationToken ct = default);

    Task<AuthorDto?> GetAuthorBySlugAsync(string slug, CancellationToken ct = default);

    Task<(List<ArticleResponseDto> Items, long Total)> GetArticlesByAuthorAsync(string authorId, int page, int pageSize, CancellationToken ct = default);

    Task<List<AuthorDto>> GetAuthorsWithPublishedArticlesAsync(CancellationToken ct = default);

    Task<PageResponseDto?> GetPageAsync(string slug, CancellationToken ct = default);

    Task<ImageMetadataResponseDto?> GetImageAsync(string id, CancellationToken ct = default);

    Task<Dictionary<string, ImageMetadataResponseDto>> GetImagesAsync(IEnumerable<string> ids, CancellationToken ct = default);

    Task<List<DocumentResponseDto>> GetDocumentsAsync(IEnumerable<string> ids, CancellationToken ct = default);

    /// <summary>Menú, pie, perfiles sociales, grupos de WhatsApp y redes para compartir. Se lee una vez por petición.</summary>
    Task<SiteChromeData> GetSiteChromeAsync(CancellationToken ct = default);
}
