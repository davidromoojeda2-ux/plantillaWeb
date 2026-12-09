using Application.Content;
using Application.Configuration;
using Application.DTOs;
using Application.DTOs.Automation;
using Application.Exceptions;
using Application.Interfaces;
using Application.Mappers;
using Application.Realtime;
using Domain.Common;
using Domain.ContentBlocks;
using Domain.Exceptions;
using Microsoft.Extensions.Options;

namespace Application.Services;

public interface IArticleService
{
    Task<(List<ArticleResponseDto> Items, long Total)> GetPublishedAsync(int page = 1, int pageSize = 9);
    Task<List<ArticleResponseDto>> GetAllPublishedAsync();
    Task<(List<ArticleResponseDto> Items, long Total)> GetByCategoryAsync(string categoryId, int page = 1, int pageSize = 9);
    Task<(List<ArticleResponseDto> Items, long Total)> SearchAsync(string query, int page = 1, int pageSize = 9);
    Task<List<ArticleResponseDto>> GetFeaturedAsync(int take = ArticleDisplayLimits.HeroFeaturedLimit);
    Task<ArticleResponseDto?> GetBySlugAsync(string slug);
    Task<ArticleResponseDto?> GetByIdAsync(string id);
    Task<List<ArticleResponseDto>> GetAllAdminAsync(int page = 1, int pageSize = 50);
    Task<ArticleResponseDto> CreateAsync(ArticleDto dto);
    Task<ArticleResponseDto> UpdateAsync(string id, ArticleDto dto);
    Task<(bool Success, bool Featured, string? Error)> ToggleFeaturedAsync(string id);
    Task DeleteAsync(string id);
    Task IncrementViewCountAsync(string id);
    Task<List<ArticleResponseDto>> GetRecommendedAsync(string currentArticleId, string? categoryId, int take = 3);
    Task<List<ArticleResponseDto>> GetMostReadAsync(int take = 5);
    Task<List<InternalLinkCandidate>> GetInternalLinkCandidatesAsync(string query, int take = 5);
    Task<HashSet<string>> GetCategoriesWithPublishedArticlesAsync();
    Task<(ArticleResponseDto? Previous, ArticleResponseDto? Next)> GetAdjacentArticlesAsync(string currentArticleId, DateTime? publishedAt);
    Task<int> PublishScheduledAsync(DateTime now);
}

public class ArticleService : IArticleService
{
    private readonly IArticleRepository _repo;
    private readonly ICategoryRepository _categoryRepo;
    private readonly ContentBodySanitizer _contentSanitizer;
    private readonly ICmsChangePublisher? _changes;
    private readonly DocumentsOptions _documentsOptions;

    public ArticleService(
        IArticleRepository repo,
        ICategoryRepository categoryRepo,
        ContentBodySanitizer contentSanitizer,
        ICmsChangePublisher? changes = null,
        IOptions<DocumentsOptions>? documentsOptions = null)
    {
        _repo = repo;
        _categoryRepo = categoryRepo;
        _contentSanitizer = contentSanitizer;
        _changes = changes;
        _documentsOptions = documentsOptions?.Value ?? new DocumentsOptions();
    }

    public Task<HashSet<string>> GetCategoriesWithPublishedArticlesAsync() =>
        _repo.GetCategoriesWithPublishedArticlesAsync();

    public async Task<(List<ArticleResponseDto> Items, long Total)> GetPublishedAsync(int page = 1, int pageSize = 9)
    {
        var skip = (page - 1) * pageSize;
        var items = await _repo.GetPublishedAsync(skip, pageSize);
        var total = await _repo.CountPublishedAsync();
        return (ArticleMapper.ToDtoList(items), total);
    }

    public async Task<List<ArticleResponseDto>> GetAllPublishedAsync() =>
        ArticleMapper.ToDtoList(await _repo.GetAllPublishedAsync());

    public async Task<(List<ArticleResponseDto> Items, long Total)> GetByCategoryAsync(string categoryId, int page = 1, int pageSize = 9)
    {
        var skip = (page - 1) * pageSize;
        var items = await _repo.GetByCategoryAsync(categoryId, skip, pageSize);
        var total = await _repo.CountByCategoryAsync(categoryId);
        return (ArticleMapper.ToDtoList(items), total);
    }

    public async Task<(List<ArticleResponseDto> Items, long Total)> SearchAsync(string query, int page = 1, int pageSize = 9)
    {
        var skip = (page - 1) * pageSize;
        var items = await _repo.SearchAsync(query, skip, pageSize);
        var total = await _repo.CountSearchAsync(query);
        return (ArticleMapper.ToDtoList(items), total);
    }

    public async Task<List<ArticleResponseDto>> GetFeaturedAsync(int take = ArticleDisplayLimits.HeroFeaturedLimit) =>
        ArticleMapper.ToDtoList(await _repo.GetFeaturedAsync(take));

    public async Task<ArticleResponseDto?> GetBySlugAsync(string slug)
    {
        var article = await _repo.GetBySlugAsync(slug);
        return article is not null ? ArticleMapper.ToDto(article) : null;
    }

    public async Task<ArticleResponseDto?> GetByIdAsync(string id)
    {
        var article = await _repo.GetByIdAsync(id);
        return article is not null ? ArticleMapper.ToDto(article) : null;
    }

    public async Task<List<ArticleResponseDto>> GetAllAdminAsync(int page = 1, int pageSize = 50) =>
        ArticleMapper.ToDtoList(await _repo.GetAllAsync((page - 1) * pageSize, pageSize));

    public async Task<ArticleResponseDto> CreateAsync(ArticleDto dto)
    {
        await EnforceCategoryIntegrityAsync(dto);

        var blocks = _contentSanitizer.Sanitize(dto.Blocks);
        EnforceDocumentLimit(dto.DocumentIds, blocks);
        var article = ArticleMapper.ToEntity(dto, blocks);
        ApplyDerivedFields(article);
        article.ValidarInvariantes();

        if (await _repo.SlugExistsAsync(article.Slug))
            throw new DuplicateSlugException(article.Slug);

        await _repo.InsertAsync(article);
        _changes?.Publish(CmsModule.Articles, article.Id, CmsChangeOperation.Created);
        return ArticleMapper.ToDto(article);
    }

    public async Task<ArticleResponseDto> UpdateAsync(string id, ArticleDto dto)
    {
        await EnforceCategoryIntegrityAsync(dto);

        var existing = await _repo.GetByIdAsync(id)
            ?? throw new NotFoundException("Artículo", id);

        var blocks = _contentSanitizer.Sanitize(dto.Blocks);
        EnforceDocumentLimit(dto.DocumentIds, blocks);
        ArticleMapper.ApplyUpdate(existing, dto, blocks);
        ApplyDerivedFields(existing);
        existing.ValidarInvariantes();

        if (await _repo.SlugExistsAsync(existing.Slug, id))
            throw new DuplicateSlugException(existing.Slug);

        await _repo.UpdateAsync(existing);
        _changes?.Publish(CmsModule.Articles, existing.Id, CmsChangeOperation.Updated);
        return ArticleMapper.ToDto(existing);
    }

    public async Task<(bool Success, bool Featured, string? Error)> ToggleFeaturedAsync(string id)
    {
        var article = await _repo.GetByIdAsync(id)
            ?? throw new NotFoundException("Artículo", id);

        var dto = ArticleMapper.ToEditDto(article);
        var willBeFeatured = !dto.Featured;

        if (willBeFeatured)
        {
            var hasImage = !string.IsNullOrWhiteSpace(dto.CoverImageId)
                           || !string.IsNullOrWhiteSpace(dto.CoverImageUrl)
                           || ContentImageResolver.HasImage(dto.Blocks);

            if (!hasImage)
                return (false, dto.Featured, "No se puede designar en el Hero: el artículo debe tener una imagen asignada.");

            var allAdmin = await _repo.GetAllAsync(0, 100);
            var currentFeatured = allAdmin.Count(a => a.Featured && a.Id != id);
            if (currentFeatured >= ArticleDisplayLimits.HeroFeaturedLimit)
                return (false, dto.Featured, $"Límite alcanzado: el Hero principal solo permite un máximo de {ArticleDisplayLimits.HeroFeaturedLimit} artículos destacados.");
        }

        dto.Featured = willBeFeatured;
        await UpdateAsync(id, dto);
        return (true, willBeFeatured, null);
    }

    private void EnforceDocumentLimit(
        IEnumerable<string>? documentIds,
        IEnumerable<ContentBlock>? blocks)
    {
        var normalizedIds = (documentIds ?? [])
            .Concat(blocks?.OfType<ContentDocumentBlock>().Select(block => block.DocumentId) ?? [])
            .Where(id => !string.IsNullOrWhiteSpace(id))
            .Select(id => id!.Trim())
            .Distinct()
            .ToList();

        if (normalizedIds.Count > _documentsOptions.MaxPerArticle)
        {
            throw new DomainValidationException(
                $"El artículo no puede tener más de {_documentsOptions.MaxPerArticle} documentos adjuntos.",
                nameof(ArticleDto.DocumentIds));
        }

        foreach (var documentId in normalizedIds)
        {
            if (!EntityId.IsValid(documentId))
            {
                throw new DomainValidationException(
                    "El identificador de documento adjunto no es válido.",
                    nameof(ArticleDto.DocumentIds));
            }
        }
    }

    private static void ApplyDerivedFields(Domain.Entities.Article article)
    {
        article.SearchText = article.BuildSearchText();
        article.ReadingTimeMinutes = Domain.Entities.Article.EstimateReadingTime(article.SearchText);
    }

    private async Task EnforceCategoryIntegrityAsync(ArticleDto dto)
    {
        if (!string.IsNullOrWhiteSpace(dto.SubcategoryId))
        {
            var subcat = await _categoryRepo.GetByIdAsync(dto.SubcategoryId.Trim());
            if (subcat != null)
            {
                if (!string.IsNullOrWhiteSpace(subcat.ParentId))
                {
                    dto.CategoryId = subcat.ParentId;
                    dto.SubcategoryId = subcat.Id;
                }
                else
                {
                    dto.CategoryId = subcat.Id;
                    dto.SubcategoryId = null;
                }
            }
        }
        else if (!string.IsNullOrWhiteSpace(dto.CategoryId))
        {
            var cat = await _categoryRepo.GetByIdAsync(dto.CategoryId.Trim());
            if (cat != null)
            {
                if (!string.IsNullOrWhiteSpace(cat.ParentId))
                {
                    dto.CategoryId = cat.ParentId;
                    dto.SubcategoryId = cat.Id;
                }
                else
                {
                    dto.CategoryId = cat.Id;
                    dto.SubcategoryId = null;
                }
            }
        }
    }

    public async Task DeleteAsync(string id)
    {
        _ = await _repo.GetByIdAsync(id)
            ?? throw new NotFoundException("Artículo", id);
        await _repo.DeleteAsync(id);
        _changes?.Publish(CmsModule.Articles, id, CmsChangeOperation.Deleted);
    }

    public Task IncrementViewCountAsync(string id) => _repo.IncrementViewCountAsync(id);

    public async Task<List<ArticleResponseDto>> GetRecommendedAsync(string currentArticleId, string? categoryId, int take = 3)
    {
        var items = await _repo.GetRecommendedAsync(currentArticleId, categoryId, take);
        return ArticleMapper.ToDtoList(items);
    }

    public async Task<List<ArticleResponseDto>> GetMostReadAsync(int take = 5)
    {
        var items = await _repo.GetMostReadAsync(take);
        return ArticleMapper.ToDtoList(items);
    }

    /// <summary>
    /// Devuelve hasta <paramref name="take"/> artículos publicados relacionados con la consulta
    /// para ofrecer enlaces internos reales. Si la búsqueda no devuelve resultados, usa los recientes.
    /// </summary>
    public async Task<List<InternalLinkCandidate>> GetInternalLinkCandidatesAsync(string query, int take = 5)
    {
        try
        {
            var items = await _repo.SearchAsync(query, 0, take);
            var candidates = items
                .Where(a => !string.IsNullOrWhiteSpace(a.Slug))
                .Select(a => new InternalLinkCandidate { Title = a.Title, Slug = a.Slug })
                .ToList();
            if (candidates.Count > 0) return candidates;
        }
        catch
        {
            // La búsqueda de texto puede no estar disponible; se usa el fallback.
        }

        var recent = await _repo.GetPublishedAsync(0, take);
        return recent
            .Where(a => !string.IsNullOrWhiteSpace(a.Slug))
            .Select(a => new InternalLinkCandidate { Title = a.Title, Slug = a.Slug })
            .ToList();
    }

    public async Task<(ArticleResponseDto? Previous, ArticleResponseDto? Next)> GetAdjacentArticlesAsync(string currentArticleId, DateTime? publishedAt)
    {
        var (prev, next) = await _repo.GetAdjacentArticlesAsync(currentArticleId, publishedAt);
        return (prev != null ? ArticleMapper.ToDto(prev) : null,
                next != null ? ArticleMapper.ToDto(next) : null);
    }

    /// <summary>Publica los artículos programados cuya fecha ya venció. Devuelve la cantidad publicada.</summary>
    public async Task<int> PublishScheduledAsync(DateTime now)
    {
        var due = await _repo.GetScheduledToPublishAsync(now);
        foreach (var article in due)
        {
            article.Publicar();
            await _repo.UpdateAsync(article);
            _changes?.Publish(CmsModule.Articles, article.Id, CmsChangeOperation.Published);
        }

        return due.Count;
    }
}
