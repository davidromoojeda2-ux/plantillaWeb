using Application.Common;
using Application.Interfaces;
using Application.Services;
using Domain.ContentBlocks;
using Domain.Entities;

namespace Application.Agents;

public sealed record ArticleHealth(string Id, string Slug, string Title, IReadOnlyList<string> Issues);

public sealed record ContentHealthReport(
    int PublishedArticles, long InReview, int PendingComments, int ArticlesWithIssues, IReadOnlyList<ArticleHealth> Articles);

/// <summary>Problemas editoriales de los artículos publicados y trabajo pendiente en el admin.</summary>
public sealed record GetContentHealthQuery(int Take = 50) : IQuery<ContentHealthReport>;

internal sealed class GetContentHealthHandler(
    IArticleRepository articles,
    IAgentArticleSearch search,
    ICommentService comments,
    TimeProvider clock) : IQueryHandler<GetContentHealthQuery, ContentHealthReport>
{
    private const int MinSummary = 70;
    private const int MaxSummary = 160;
    private const int MaxTitle = 65;
    private const int MinWords = 300;
    private const int StaleMonths = 12;

    public async Task<Result<ContentHealthReport>> HandleAsync(GetContentHealthQuery query, CancellationToken ct = default)
    {
        var published = await articles.GetAllPublishedAsync();
        var (_, inReview) = await search.SearchAsync(null, ArticleStatus.EnRevision, 0, 1, ct);
        var pending = await comments.GetPendingAsync();
        var staleBefore = clock.GetUtcNow().UtcDateTime.AddMonths(-StaleMonths);

        var withIssues = published
            .Select(a => new ArticleHealth(a.Id, a.Slug, a.Title, FindIssues(a, staleBefore)))
            .Where(a => a.Issues.Count > 0)
            .OrderByDescending(a => a.Issues.Count)
            .ToList();

        return new ContentHealthReport(
            published.Count, inReview, pending.Count, withIssues.Count,
            withIssues.Take(Math.Clamp(query.Take, 1, 200)).ToList());
    }

    internal static List<string> FindIssues(Article article, DateTime staleBefore)
    {
        var issues = new List<string>();
        var images = article.Blocks.OfType<ContentImageBlock>().ToList();

        if (article.Title.Length > MaxTitle)
            issues.Add($"Título de {article.Title.Length} caracteres: Google puede cortarlo (máximo recomendado {MaxTitle}).");
        if (article.Summary.Length is < MinSummary or > MaxSummary)
            issues.Add($"Resumen de {article.Summary.Length} caracteres (recomendado entre {MinSummary} y {MaxSummary}).");
        if (article.CoverImageId is null && article.CoverImageUrl is null && images.Count == 0)
            issues.Add("Sin imágenes.");
        if (images.Any(i => string.IsNullOrWhiteSpace(i.Alt.Value)))
            issues.Add("Tiene imágenes sin texto alternativo.");
        if (article.CategoryId is null)
            issues.Add("Sin categoría.");
        if (!article.Blocks.OfType<ContentHeadingBlock>().Any())
            issues.Add("Sin subtítulos.");

        var words = article.SearchText.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries).Length;
        if (words < MinWords)
            issues.Add($"Texto corto: {words} palabras.");
        if (article.UpdatedAt < staleBefore)
            issues.Add($"Sin actualizar desde hace más de {StaleMonths} meses.");

        return issues;
    }
}
