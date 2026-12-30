using Application.Common;
using Application.DTOs;
using Application.DTOs.ContentBlocks;
using Application.Interfaces;
using Application.Mappers;
using Application.Security;
using Application.Services;
using Domain.Common;
using Domain.Entities;

namespace Application.Agents;

// Lecturas para agentes. Los DTO son propios y mínimos: no exponen datos de visitantes ni de personas del admin.

public sealed record AgentArticleSummary(
    string Id, string Title, string Slug, string Status, string Summary, string? CategoryId, string? SubcategoryId,
    DateTime? PublishedAt, DateTime UpdatedAt);

public sealed record AgentArticlePage(IReadOnlyList<AgentArticleSummary> Items, long Total, int Page, int PageSize);

public sealed record AgentArticle(
    string Id, string Title, string Slug, string Status, string Summary, IReadOnlyList<ContentBlockDto> Blocks,
    string Author, string? CategoryId, string? SubcategoryId, IReadOnlyList<string> Tags, string? CoverImageId,
    string Origin, bool RequiresReview, DateTime? PublishedAt, DateTime? ScheduledAt, DateTime UpdatedAt,
    ExperienceMaterialDto? Experience = null, string? ExperienceNotice = null)
{
    public static AgentArticle From(ArticleResponseDto a) => new(
        a.Id, a.Title, a.Slug, a.Status, a.Summary, a.Blocks, a.Author, a.CategoryId, a.SubcategoryId, a.Tags,
        a.CoverImageId, a.Origin, a.RequiresReview, a.PublishedAt, a.ScheduledAt, a.UpdatedAt);
}

public sealed record AgentPage(string Title, string Slug, string Subtitle, IReadOnlyList<ContentBlockDto> Blocks, DateTime UpdatedAt);

public sealed record AgentCategory(string Id, string? ParentId, string Name, string Slug, string? Description, bool IsActive);

public sealed record AgentComment(string Id, string ArticleId, string Content, string Status, DateTime CreatedAt);

public sealed record AgentAutomationStatus(
    bool Enabled, bool Paused, bool IsRunning, int FrequencyMinutes, int PendingDecisions, string? LastRunStatus, int? LastRunArticles);

public sealed record SearchAgentArticlesQuery(string? Text, string? Status, int Page = 1, int PageSize = 20) : IQuery<AgentArticlePage>;

/// <summary>Busca por id o, si no tiene formato de id, por slug.</summary>
public sealed record GetAgentArticleQuery(string? IdOrSlug) : IQuery<AgentArticle>;

public sealed record GetAgentPageQuery(string? Slug) : IQuery<AgentPage>;

public sealed record ListAgentCategoriesQuery : IQuery<IReadOnlyList<AgentCategory>>;

public sealed record ListAgentCommentsQuery(string? Status, int Take = 50) : IQuery<IReadOnlyList<AgentComment>>;

public sealed record GetAgentAutomationStatusQuery : IQuery<AgentAutomationStatus>;

/// <summary>Audita una ruta o URL del sitio cuya base es <paramref name="SiteBaseUrl"/>.</summary>
public sealed record AuditSitePageQuery(string? Url, string? SiteBaseUrl) : IQuery<SeoPageAudit>;

internal sealed class SearchAgentArticlesHandler(IAgentArticleSearch search)
    : IQueryHandler<SearchAgentArticlesQuery, AgentArticlePage>
{
    private const int MaxPageSize = 50;

    public async Task<Result<AgentArticlePage>> HandleAsync(SearchAgentArticlesQuery query, CancellationToken ct = default)
    {
        ArticleStatus? status = null;
        if (!string.IsNullOrWhiteSpace(query.Status))
        {
            if (!Enum.TryParse<ArticleStatus>(query.Status.Trim(), ignoreCase: true, out var parsed) || !Enum.IsDefined(parsed))
                return Error.Validation($"Estado desconocido. Usa uno de: {string.Join(", ", Enum.GetNames<ArticleStatus>())}.", nameof(query.Status));
            status = parsed;
        }

        var page = Math.Clamp(query.Page, 1, 10_000);
        var pageSize = Math.Clamp(query.PageSize, 1, MaxPageSize);
        var text = string.IsNullOrWhiteSpace(query.Text) ? null : query.Text.Trim();

        var (items, total) = await search.SearchAsync(text, status, (page - 1) * pageSize, pageSize, ct);
        return new AgentArticlePage(
            items.Select(a => new AgentArticleSummary(
                a.Id, a.Title, a.Slug, a.Status.ToString(), a.Summary, a.CategoryId, a.SubcategoryId, a.PublishedAt, a.UpdatedAt)).ToList(),
            total, page, pageSize);
    }
}

internal sealed class GetAgentArticleHandler(IArticleRepository articles, ICurrentActor currentActor) : IQueryHandler<GetAgentArticleQuery, AgentArticle>
{
    public async Task<Result<AgentArticle>> HandleAsync(GetAgentArticleQuery query, CancellationToken ct = default)
    {
        var key = query.IdOrSlug?.Trim() ?? string.Empty;
        var article = key.Length == 0 ? null
            : EntityId.IsValid(key) ? await articles.GetByIdAsync(key)
            : await articles.GetBySlugAsync(key);

        if (article is null)
            return Error.NotFound("El artículo no existe.");

        var result = AgentArticle.From(ArticleMapper.ToDto(article));

        // El material puede llevar datos de otras personas y quien lee es una IA: solo si puede editar el artículo y el caso se puede usar.
        var actor = await currentActor.GetAsync(ct);
        if (article.Experience is not { } material || !actor.Can(Permission.ArticlesWrite)
            || article.Status is not (ArticleStatus.Borrador or ArticleStatus.EnRevision))
            return result;

        return material.UnusableReason is { } reason
            ? result with { ExperienceNotice = $"Hay un caso guardado que no se puede usar todavía. {reason}" }
            : result with { Experience = ExperienceMapper.ToDto(material) };
    }
}

internal sealed class GetAgentPageHandler(IPageService pages) : IQueryHandler<GetAgentPageQuery, AgentPage>
{
    public async Task<Result<AgentPage>> HandleAsync(GetAgentPageQuery query, CancellationToken ct = default)
    {
        var page = string.IsNullOrWhiteSpace(query.Slug) ? null : await pages.GetBySlugAsync(query.Slug.Trim());
        if (page is not null)
            return new AgentPage(page.Title, page.Slug, page.Subtitle, page.Blocks, page.UpdatedAt);

        var available = (await pages.GetAllAsync()).Select(p => p.Slug);
        return Error.NotFound($"La página no existe. Disponibles: {string.Join(", ", available)}.");
    }
}

internal sealed class ListAgentCategoriesHandler(ICategoryService categories)
    : IQueryHandler<ListAgentCategoriesQuery, IReadOnlyList<AgentCategory>>
{
    public async Task<Result<IReadOnlyList<AgentCategory>>> HandleAsync(ListAgentCategoriesQuery query, CancellationToken ct = default) =>
        (await categories.GetAllAsync())
            .Select(c => new AgentCategory(c.Id, c.ParentId, c.Name, c.Slug, c.Description, c.IsActive))
            .ToList();
}

internal sealed class ListAgentCommentsHandler(ICommentService comments)
    : IQueryHandler<ListAgentCommentsQuery, IReadOnlyList<AgentComment>>
{
    private static readonly string[] Statuses = ["pendiente", "aprobado", "rechazado", "todos"];

    public async Task<Result<IReadOnlyList<AgentComment>>> HandleAsync(ListAgentCommentsQuery query, CancellationToken ct = default)
    {
        var status = string.IsNullOrWhiteSpace(query.Status) ? "pendiente" : query.Status.Trim().ToLowerInvariant();
        if (!Statuses.Contains(status))
            return Error.Validation($"Estado desconocido. Usa uno de: {string.Join(", ", Statuses)}.", nameof(query.Status));

        return (await comments.GetByStatusAsync(status))
            .OrderByDescending(c => c.CreatedAt)
            .Take(Math.Clamp(query.Take, 1, 200))
            .Select(c => new AgentComment(c.Id, c.ArticleId, c.Content, c.Status, c.CreatedAt))
            .ToList();
    }
}

internal sealed class GetAgentAutomationStatusHandler(IAutomationService automation)
    : IQueryHandler<GetAgentAutomationStatusQuery, AgentAutomationStatus>
{
    public async Task<Result<AgentAutomationStatus>> HandleAsync(GetAgentAutomationStatusQuery query, CancellationToken ct = default)
    {
        // Solo el estado: los ajustes guardan claves de proveedores y no salen de aquí.
        var settings = await automation.GetSettingsAsync();
        var status = await automation.GetStatusAsync();
        return new AgentAutomationStatus(
            settings.Enabled, status.Paused, status.IsRunning, status.FrequencyMinutes, status.PendingDecisionsCount,
            status.LastRun?.Status, status.LastRun?.GeneratedCount);
    }
}

internal sealed class AuditSitePageHandler(ISitePageAuditor auditor) : IQueryHandler<AuditSitePageQuery, SeoPageAudit>
{
    private static readonly string[] PrivatePaths = ["/admin", "/mcp", "/_blazor"];

    public async Task<Result<SeoPageAudit>> HandleAsync(AuditSitePageQuery query, CancellationToken ct = default)
    {
        // La base sale de la configuración, nunca de la cabecera Host, que controla quien llama.
        if (!Uri.TryCreate(query.SiteBaseUrl, UriKind.Absolute, out var site) || site.Scheme is not ("http" or "https"))
            return Error.Failure("El sitio no tiene configurada su dirección pública (Site:BaseUrl).");

        if (string.IsNullOrWhiteSpace(query.Url) || !Uri.TryCreate(site, query.Url.Trim(), out var url))
            return Error.Validation("La URL no es válida.", nameof(query.Url));

        if (url.Scheme != site.Scheme || url.Host != site.Host || url.Port != site.Port || url.UserInfo.Length > 0)
            return Error.Validation($"Solo se pueden auditar páginas de {site.Host}.", nameof(query.Url));

        var path = Uri.UnescapeDataString(url.AbsolutePath);
        if (PrivatePaths.Any(p => path.Equals(p, StringComparison.OrdinalIgnoreCase)
                                  || path.StartsWith(p + "/", StringComparison.OrdinalIgnoreCase)))
            return Error.Validation("Esa ruta no es una página pública.", nameof(query.Url));

        return await auditor.AuditAsync(url, ct);
    }
}
