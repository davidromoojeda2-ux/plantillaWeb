using Application.DTOs;
using Application.Interfaces;
using Domain.ContentBlocks;
using Domain.Entities;

namespace Application.Seo;

public sealed record SeoArticleRow(
    string Id, string Slug, string Title, DateTime UpdatedAt, int OutgoingLinks, int IncomingLinks, IReadOnlyList<SeoIssue> Issues);

/// <summary>Cuántos artículos tienen cada tipo de aviso.</summary>
public sealed record SeoIssueCount(SeoIssueType Type, int Articles);

public sealed record SeoHealthSummary(
    int PublishedArticles, int ArticlesWithIssues, int ArticlesWithErrors, IReadOnlyList<SeoIssueCount> ByType);

/// <summary>Todos los artículos publicados con sus avisos, del más reciente al más antiguo.</summary>
public sealed record SeoOverview(IReadOnlyList<SeoArticleRow> Articles, SeoHealthSummary Summary);

/// <summary>Carga una vez los artículos publicados, las redirecciones y las imágenes que usan.</summary>
internal sealed class SeoAnalysis(
    IArticleRepository articles, IRedirectRepository redirects, IImageService images, TimeProvider clock)
{
    public async Task<SeoCorpus> LoadAsync(
        Uri? baseUri, IEnumerable<string?>? extraImageIds = null, CancellationToken ct = default)
    {
        var published = await articles.GetAllPublishedAsync();
        var graph = new InternalLinkGraph(published, await redirects.GetAllAsync(ct), baseUri);

        var ids = published
            .SelectMany(a => a.Blocks.OfType<ContentImageBlock>().Select(i => i.ImageId).Append(a.CoverImageId))
            .Concat(extraImageIds ?? [])
            .OfType<string>()
            .Where(id => !string.IsNullOrWhiteSpace(id))
            .Distinct()
            .ToList();
        var library = await images.GetVariantsDictAsync(ids);

        return new SeoCorpus(published, graph, library, clock.GetUtcNow().UtcDateTime);
    }
}

internal sealed class SeoCorpus(
    IReadOnlyList<Article> published, InternalLinkGraph graph, IReadOnlyDictionary<string, ImageMetadataResponseDto> library, DateTime now)
{
    public IReadOnlyList<Article> Published => published;
    public InternalLinkGraph Graph => graph;
    public IReadOnlyDictionary<string, ImageMetadataResponseDto> Library => library;
    public DateTime Now => now;

    public SeoOverview Overview()
    {
        var rows = published
            .Select(article =>
            {
                var links = graph.Of(article);
                var issues = SeoRules.Check(SeoContent.From(article, links, library), now);
                return new SeoArticleRow(article.Id, article.Slug, article.Title, article.UpdatedAt,
                    links.Outgoing.Count, links.Incoming ?? 0, issues);
            })
            .ToList();

        var byType = SeoRules.Types
            .Select(type => new SeoIssueCount(type, rows.Count(r => r.Issues.Any(i => i.Code == type.Code))))
            .Where(c => c.Articles > 0)
            .ToList();

        return new SeoOverview(rows, new SeoHealthSummary(
            rows.Count,
            rows.Count(r => r.Issues.Count > 0),
            rows.Count(r => r.Issues.Any(i => i.Severity == SeoSeverity.Error)),
            byType));
    }
}
