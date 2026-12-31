using Application.Articles;
using Application.Configuration;
using Application.DTOs;
using Application.DTOs.Automation;
using Application.Interfaces;
using Application.Mappers;
using Application.PublicSite;
using Application.Security;
using Domain.Entities;

namespace Application.Services;

public interface IArticleService
{
    Task<(List<ArticleResponseDto> Items, long Total)> GetPublishedAsync(int page = 1, int pageSize = 9, ArticleListOrder order = ArticleListOrder.Newest);
    Task<List<ArticleResponseDto>> GetAllPublishedAsync();
    Task<(List<ArticleResponseDto> Items, long Total)> GetByCategoryAsync(string categoryId, int page = 1, int pageSize = 9, ArticleListOrder order = ArticleListOrder.Newest);
    Task<(List<ArticleResponseDto> Items, long Total)> SearchAsync(string query, int page = 1, int pageSize = 9);
    Task<List<ArticleResponseDto>> GetFeaturedAsync(int take = ArticleDisplayLimits.HeroFeaturedLimit);
    Task<ArticleResponseDto?> GetBySlugAsync(string slug);
    Task<ArticleResponseDto?> GetByIdAsync(string id);

    /// <summary>Material de experiencia del artículo. Va aparte porque es privado: el artículo que devuelve este servicio también lo leen las páginas públicas. Solo lo da a quien puede editar el artículo; si no, <c>null</c>.</summary>
    Task<ExperienceMaterialDto?> GetExperienceAsync(string id, Actor actor);
    Task<List<ArticleResponseDto>> GetAllAdminAsync(int page = 1, int pageSize = 50);
    Task IncrementViewCountAsync(string id);
    Task<List<ArticleResponseDto>> GetRecommendedAsync(string currentArticleId, string? categoryId, int take = 3);
    Task<List<ArticleResponseDto>> GetMostReadAsync(int take = 5);
    Task<List<ArticleResponseDto>> GetMostReadByCategoryAsync(string categoryId, int take);
    Task<List<InternalLinkCandidate>> GetInternalLinkCandidatesAsync(string query, int take = 5, string? excludeArticleId = null);
    Task<HashSet<string>> GetCategoriesWithPublishedArticlesAsync();
    Task<(ArticleResponseDto? Previous, ArticleResponseDto? Next)> GetAdjacentArticlesAsync(string currentArticleId, DateTime? publishedAt);
}

/// <summary>
/// Lecturas de artículos para el sitio público y el admin. Las escrituras son casos de uso
/// (<c>Application/Articles</c>).
/// </summary>
public class ArticleService(IArticleRepository repo) : IArticleService
{
    private readonly IArticleRepository _repo = repo;

    public Task<HashSet<string>> GetCategoriesWithPublishedArticlesAsync() =>
        _repo.GetCategoriesWithPublishedArticlesAsync();

    public async Task<(List<ArticleResponseDto> Items, long Total)> GetPublishedAsync(int page = 1, int pageSize = 9, ArticleListOrder order = ArticleListOrder.Newest)
    {
        var skip = (page - 1) * pageSize;
        var items = await _repo.GetPublishedAsync(skip, pageSize, order);
        var total = await _repo.CountPublishedAsync();
        return (ArticleMapper.ToDtoList(items), total);
    }

    public async Task<List<ArticleResponseDto>> GetAllPublishedAsync() =>
        ArticleMapper.ToDtoList(await _repo.GetAllPublishedAsync());

    public async Task<(List<ArticleResponseDto> Items, long Total)> GetByCategoryAsync(string categoryId, int page = 1, int pageSize = 9, ArticleListOrder order = ArticleListOrder.Newest)
    {
        var skip = (page - 1) * pageSize;
        var items = await _repo.GetByCategoryAsync(categoryId, skip, pageSize, order);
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

    public async Task<ExperienceMaterialDto?> GetExperienceAsync(string id, Actor actor) =>
        await _repo.GetByIdAsync(id) is { } article && ArticleAccess.CanEdit(actor, article) ? ExperienceMapper.ToDto(article.Experience) : null;

    public async Task<List<ArticleResponseDto>> GetAllAdminAsync(int page = 1, int pageSize = 50) =>
        ArticleMapper.ToDtoList(await _repo.GetAllAsync((page - 1) * pageSize, pageSize));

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

    public async Task<List<ArticleResponseDto>> GetMostReadByCategoryAsync(string categoryId, int take)
    {
        var items = await _repo.GetMostReadByCategoryAsync(categoryId, take);
        return ArticleMapper.ToDtoList(items);
    }

    /// <summary>
    /// Devuelve hasta <paramref name="take"/> artículos publicados relacionados con la consulta
    /// para ofrecer enlaces internos reales. Si la búsqueda no devuelve resultados, usa los recientes.
    /// Con <paramref name="excludeArticleId"/> no incluye ese artículo: no puede enlazarse a sí mismo.
    /// </summary>
    public async Task<List<InternalLinkCandidate>> GetInternalLinkCandidatesAsync(
        string query, int take = 5, string? excludeArticleId = null)
    {
        // Se pide uno más por si el propio artículo está entre los resultados.
        var requested = excludeArticleId is null ? take : take + 1;

        List<InternalLinkCandidate> Candidates(IEnumerable<Article> items) => items
            .Where(a => !string.IsNullOrWhiteSpace(a.Slug) && a.Id != excludeArticleId)
            .Take(take)
            .Select(a => new InternalLinkCandidate { Title = a.Title, Slug = a.Slug })
            .ToList();

        try
        {
            var candidates = Candidates(await _repo.SearchAsync(query, 0, requested));
            if (candidates.Count > 0) return candidates;
        }
        catch
        {
            // La búsqueda de texto puede no estar disponible; se usa el fallback.
        }

        return Candidates(await _repo.GetPublishedAsync(0, requested));
    }

    public async Task<(ArticleResponseDto? Previous, ArticleResponseDto? Next)> GetAdjacentArticlesAsync(string currentArticleId, DateTime? publishedAt)
    {
        var (prev, next) = await _repo.GetAdjacentArticlesAsync(currentArticleId, publishedAt);
        return (prev != null ? ArticleMapper.ToDto(prev) : null,
                next != null ? ArticleMapper.ToDto(next) : null);
    }
}
