using Application.Common;
using Application.Seo;
using Application.Services;
using Domain.Entities;

namespace Application.Agents;

public sealed record ArticleHealth(string Id, string Slug, string Title, IReadOnlyList<string> Issues);

public sealed record ContentHealthReport(
    int PublishedArticles, long InReview, int PendingComments, int ArticlesWithIssues, IReadOnlyList<ArticleHealth> Articles);

/// <summary>
/// Problemas editoriales de los artículos publicados y trabajo pendiente en el admin. Las reglas son las de
/// <see cref="SeoRules"/>. <paramref name="SiteBaseUrl"/> es la dirección del sitio, para reconocer los enlaces absolutos propios.
/// </summary>
public sealed record GetContentHealthQuery(int Take = 50, string? SiteBaseUrl = null) : IQuery<ContentHealthReport>;

internal sealed class GetContentHealthHandler(
    SeoAnalysis analysis,
    IAgentArticleSearch search,
    ICommentService comments) : IQueryHandler<GetContentHealthQuery, ContentHealthReport>
{
    public async Task<Result<ContentHealthReport>> HandleAsync(GetContentHealthQuery query, CancellationToken ct = default)
    {
        var baseUri = Uri.TryCreate(query.SiteBaseUrl, UriKind.Absolute, out var uri) && uri.Scheme is "http" or "https" ? uri : null;
        var overview = (await analysis.LoadAsync(baseUri, ct: ct)).Overview();
        var (_, inReview) = await search.SearchAsync(null, ArticleStatus.EnRevision, 0, 1, ct);
        var pending = await comments.GetPendingAsync();

        var withIssues = overview.Articles
            .Where(a => a.Issues.Count > 0)
            // Los peores primero: el recorte de «take» no puede dejar fuera a los que tienen errores.
            .OrderByDescending(a => a.Issues.Count(i => i.Severity == SeoSeverity.Error))
            .ThenByDescending(a => a.Issues.Count)
            .Select(a => new ArticleHealth(a.Id, a.Slug, a.Title, a.Issues.Select(i => i.Message).ToList()))
            .ToList();

        return new ContentHealthReport(
            overview.Summary.PublishedArticles, inReview, pending.Count, withIssues.Count,
            withIssues.Take(Math.Clamp(query.Take, 1, 200)).ToList());
    }
}
