using Application.DTOs;
using Application.Interfaces;
using Application.Mappers;
using Application.Services;

namespace Application.PublicSite;

/// <summary>
/// Implementación actual del lector público sobre los servicios de lectura de la aplicación.
/// Se registra por petición: el marco del sitio (menú, pie y ajustes) se lee una sola vez aunque lo
/// pidan varios componentes.
/// </summary>
public sealed class PublicContentReader(
    IArticleService articles,
    ICategoryService categories,
    ICommentService comments,
    IPageService pages,
    IImageService images,
    IDocumentService documents,
    ISiteSettingsService settings,
    IMenuService menu,
    IAuthorRepository authors,
    IArticleRepository articleRepository) : IPublicContentReader
{
    private const string PublishedStatus = "Publicado";
    private const int FooterSections = 4;

    private Task<SiteChromeData>? _siteChrome;

    public Task<List<ArticleResponseDto>> GetFeaturedArticlesAsync(int take, CancellationToken ct = default) =>
        articles.GetFeaturedAsync(take);

    public Task<List<ArticleResponseDto>> GetMostReadArticlesAsync(int take, CancellationToken ct = default) =>
        articles.GetMostReadAsync(take);

    public Task<List<ArticleResponseDto>> GetMostReadArticlesByCategoryAsync(string categoryId, int take, CancellationToken ct = default) =>
        articles.GetMostReadByCategoryAsync(categoryId, take);

    public Task<(List<ArticleResponseDto> Items, long Total)> GetPublishedArticlesAsync(int page, int pageSize, ArticleListOrder order, CancellationToken ct = default) =>
        articles.GetPublishedAsync(page, pageSize, order);

    public Task<(List<ArticleResponseDto> Items, long Total)> SearchArticlesAsync(string query, int page, int pageSize, CancellationToken ct = default) =>
        articles.SearchAsync(query, page, pageSize);

    public Task<(List<ArticleResponseDto> Items, long Total)> GetArticlesByCategoryAsync(string categoryId, int page, int pageSize, ArticleListOrder order, CancellationToken ct = default) =>
        articles.GetByCategoryAsync(categoryId, page, pageSize, order);

    public async Task<ArticleResponseDto?> GetPublishedArticleAsync(string slug, CancellationToken ct = default)
    {
        var article = await articles.GetBySlugAsync(slug);
        return article is not null && string.Equals(article.Status, PublishedStatus, StringComparison.OrdinalIgnoreCase)
            ? article
            : null;
    }

    public Task<List<ArticleResponseDto>> GetRecommendedArticlesAsync(string articleId, string? categoryId, int take, CancellationToken ct = default) =>
        articles.GetRecommendedAsync(articleId, categoryId, take);

    public Task<(ArticleResponseDto? Previous, ArticleResponseDto? Next)> GetAdjacentArticlesAsync(string articleId, DateTime? publishedAt, CancellationToken ct = default) =>
        articles.GetAdjacentArticlesAsync(articleId, publishedAt);

    public Task RegisterArticleViewAsync(string articleId, CancellationToken ct = default) =>
        articles.IncrementViewCountAsync(articleId);

    public Task<List<CommentResponseDto>> GetApprovedCommentsAsync(string articleId, CancellationToken ct = default) =>
        comments.GetApprovedByArticleAsync(articleId);

    public Task<List<CategoryResponseDto>> GetCategoriesAsync(CancellationToken ct = default) =>
        categories.GetAllAsync();

    public Task<Dictionary<string, long>> GetArticleCountsByCategoryAsync(CancellationToken ct = default) =>
        categories.GetPublishedArticleCountsAsync();

    public Task<CategoryResponseDto?> GetCategoryByIdAsync(string id, CancellationToken ct = default) =>
        categories.GetByIdAsync(id);

    public Task<CategoryResponseDto?> GetCategoryBySlugAsync(string slug, CancellationToken ct = default) =>
        categories.GetBySlugAsync(slug);

    public async Task<AuthorDto?> GetAuthorAsync(string id, CancellationToken ct = default) =>
        await authors.GetByIdAsync(id, ct) is { } author ? AuthorMapper.ToDto(author) : null;

    public async Task<AuthorDto?> GetAuthorBySlugAsync(string slug, CancellationToken ct = default) =>
        await authors.GetBySlugAsync(slug, ct) is { } author ? AuthorMapper.ToDto(author) : null;

    public async Task<(List<ArticleResponseDto> Items, long Total)> GetArticlesByAuthorAsync(
        string authorId, int page, int pageSize, CancellationToken ct = default)
    {
        var (items, total) = await articleRepository.GetPublishedByAuthorAsync(authorId, (page - 1) * pageSize, pageSize, ct);
        return (ArticleMapper.ToDtoList(items), total);
    }

    public async Task<List<AuthorDto>> GetAuthorsWithPublishedArticlesAsync(CancellationToken ct = default)
    {
        var counts = await articleRepository.CountByAuthorAsync(ct, Domain.Entities.ArticleStatus.Publicado);
        return (await authors.GetAllAsync(ct)).Where(a => counts.ContainsKey(a.Id)).Select(AuthorMapper.ToDto).ToList();
    }

    public Task<PageResponseDto?> GetPageAsync(string slug, CancellationToken ct = default) =>
        pages.GetBySlugAsync(slug);

    public Task<ImageMetadataResponseDto?> GetImageAsync(string id, CancellationToken ct = default) =>
        images.GetByIdAsync(id);

    public Task<Dictionary<string, ImageMetadataResponseDto>> GetImagesAsync(IEnumerable<string> ids, CancellationToken ct = default) =>
        images.GetVariantsDictAsync(ids);

    public Task<List<DocumentResponseDto>> GetDocumentsAsync(IEnumerable<string> ids, CancellationToken ct = default) =>
        documents.GetByIdsAsync(ids, ct);

    public Task<SiteChromeData> GetSiteChromeAsync(CancellationToken ct = default) =>
        _siteChrome ??= LoadSiteChromeAsync();

    private async Task<SiteChromeData> LoadSiteChromeAsync()
    {
        var menuItems = await menu.GetMenuAsync();
        var footerSections = await categories.GetFooterSectionsAsync(FooterSections);
        var footerPages = await pages.GetFooterPagesAsync();
        var siteSettings = await settings.GetAsync();

        return new SiteChromeData(
            Menu: menuItems ?? [],
            FooterSections: footerSections,
            FooterPages: footerPages,
            SocialProfiles: siteSettings.SocialProfiles
                .Where(p => p.Active && !string.IsNullOrWhiteSpace(p.Url))
                .OrderBy(p => p.Order)
                .ToList(),
            WhatsAppGroups: siteSettings.WhatsAppGroups
                .Where(g => g.Active && !string.IsNullOrWhiteSpace(g.Url))
                .OrderBy(g => g.Order)
                .ToList(),
            ShareNetworks: siteSettings.EnabledShareNetworks);
    }
}
