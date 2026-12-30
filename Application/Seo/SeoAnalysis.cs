using Application.Advertising;
using Application.DTOs;
using Application.DTOs.ContentBlocks;
using Application.Interfaces;
using Application.Mappers;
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
    IArticleRepository articles, IRedirectRepository redirects, IImageService images, TimeProvider clock,
    IAdvertisingReader? advertising = null)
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

        var ads = advertising is null ? null : await advertising.GetCurrentAsync(ct);
        return new SeoCorpus(published, graph, library, clock.GetUtcNow().UtcDateTime, ads);
    }
}

internal sealed class SeoCorpus(
    IReadOnlyList<Article> published, InternalLinkGraph graph, IReadOnlyDictionary<string, ImageMetadataResponseDto> library, DateTime now,
    AdvertisingVersion? ads)
{
    public IReadOnlyList<Article> Published => published;
    public InternalLinkGraph Graph => graph;
    public IReadOnlyDictionary<string, ImageMetadataResponseDto> Library => library;
    public DateTime Now => now;

    private readonly SummaryIndex _summaries = new(published);

    /// <summary>Los avisos de un contenido, incluidos los que dependen de los demás artículos y de los anuncios.</summary>
    /// <param name="articleId"><c>null</c> en un artículo nuevo.</param>
    public IReadOnlyList<SeoIssue> Check(SeoContent content, IReadOnlyList<ContentBlockDto> blocks, string? articleId) =>
        SeoRules.Check(content with
        {
            Repetition = _summaries.Find(articleId, content.Summary),
            LinkPlacement = InternalLinkPlacement.Check(
                blocks, graph.TargetOf, ads is null ? new HashSet<int>() : ArticleAdPositions.Of(blocks, ads))
        }, now);

    public SeoOverview Overview()
    {
        var rows = published
            .Select(article =>
            {
                var links = graph.Of(article);
                var issues = Check(
                    SeoContent.From(article, links, library), ContentBlockMapper.ToDtoList(article.Blocks), article.Id);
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
