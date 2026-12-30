using Application.Articles;
using Application.Common;
using Application.DTOs.ContentBlocks;
using Application.Interfaces;
using Application.Security;
using Domain.Content;
using Domain.Entities;

namespace Application.Seo;

/// <summary>Lo que hay en el formulario de artículo, sin guardar. Viene del navegador: el caso de uso lo acota.</summary>
public sealed record ArticleSeoDraft(
    string? Title,
    string? Summary,
    string? Slug,
    string? CategoryId,
    string? CoverImageId,
    string? CoverImageUrl,
    IReadOnlyList<ContentBlockDto>? Blocks = null,
    IReadOnlyList<string>? Tags = null);

public sealed record ArticleSeoReview(
    IReadOnlyList<SeoIssue> Issues, IReadOnlyList<InternalLinkSuggestion> Suggestions, int Words, InternalLinks Links);

/// <summary>Los artículos publicados con sus avisos, los más graves primero. <c>BaseUri</c> es la dirección del sitio, para reconocer los enlaces absolutos propios.</summary>
[RequiresPermission(Permission.ArticlesEditAll)]
public sealed record GetSeoOverviewQuery(Uri? BaseUri = null) : IQuery<SeoOverview>;

/// <summary>Revisa un artículo tal como está en pantalla. <c>ArticleId</c> es <c>null</c> en uno nuevo.</summary>
[NoPermissionRequired("Lo abre el formulario de artículo; el handler exige sesión y poder editar ese artículo.")]
public sealed record ReviewArticleSeoQuery(string? ArticleId, ArticleSeoDraft Draft, Uri? BaseUri = null) : IQuery<ArticleSeoReview>;

internal sealed class GetSeoOverviewHandler(SeoAnalysis analysis) : IQueryHandler<GetSeoOverviewQuery, SeoOverview>
{
    public async Task<Result<SeoOverview>> HandleAsync(GetSeoOverviewQuery query, CancellationToken ct = default)
    {
        var overview = (await analysis.LoadAsync(query.BaseUri, ct: ct)).Overview();
        return overview with
        {
            Articles = overview.Articles
                .OrderByDescending(r => r.Issues.Count(i => i.Severity == SeoSeverity.Error))
                .ThenByDescending(r => r.Issues.Count)
                .ThenBy(r => r.Title, StringComparer.CurrentCulture)
                .ToList()
        };
    }
}

internal sealed class ReviewArticleSeoHandler(
    ICurrentActor currentActor, IArticleRepository articles, SeoAnalysis analysis)
    : IQueryHandler<ReviewArticleSeoQuery, ArticleSeoReview>
{
    private const int MaxTags = 30;
    private const int Suggested = 5;

    public async Task<Result<ArticleSeoReview>> HandleAsync(ReviewArticleSeoQuery query, CancellationToken ct = default)
    {
        var actor = await currentActor.GetAsync(ct);
        if (actor.Kind == ActorKind.Anonymous) return Error.Forbidden();

        Article? article = null;
        if (query.ArticleId is null)
        {
            if (!actor.Can(Permission.ArticlesWrite)) return ArticleAccess.EditDenied;
        }
        else
        {
            article = await articles.GetByIdAsync(query.ArticleId);
            if (article is null) return Error.NotFound("El artículo no existe.");
            if (!ArticleAccess.CanEdit(actor, article)) return ArticleAccess.EditDenied;
        }

        var draft = query.Draft;
        var blocks = draft.Blocks ?? [];
        var tags = draft.Tags ?? [];
        if (Limits(draft, blocks, tags) is { } tooBig) return tooBig;

        var images = blocks.OfType<ContentImageBlockDto>().Select(i => i.ImageId).Append(draft.CoverImageId);
        var corpus = await analysis.LoadAsync(query.BaseUri, images, ct);

        var slug = draft.Slug?.Trim();
        var links = corpus.Graph.Of(blocks, article?.Id, slug);
        var updatedAt = article?.Status == ArticleStatus.Publicado ? article.UpdatedAt : (DateTime?)null;
        var content = SeoContent.From(draft, blocks, updatedAt, links, corpus.Library);
        var target = new LinkSuggestionTarget(content.Title, tags, draft.CategoryId, article?.Id, slug);

        return new ArticleSeoReview(
            corpus.Check(content, blocks, article?.Id),
            InternalLinkSuggestions.For(target, corpus.Published, links.Outgoing, Suggested),
            content.WordCount,
            links);
    }

    private static Error? Limits(ArticleSeoDraft draft, IReadOnlyList<ContentBlockDto> blocks, IReadOnlyList<string> tags)
    {
        if ((draft.Title?.Length ?? 0) > 250) return Error.Validation("El título es demasiado largo.", "Title");
        if ((draft.Summary?.Length ?? 0) > 500) return Error.Validation("El resumen es demasiado largo.", "Summary");
        if ((draft.Slug?.Length ?? 0) > 200) return Error.Validation("La dirección es demasiado larga.", "Slug");
        if (blocks.Count > ContentLimits.MaxBlocks) return Error.Validation("El artículo tiene demasiados bloques.", "Blocks");
        if (tags.Count > MaxTags) return Error.Validation("Hay demasiadas etiquetas.", "Tags");
        return null;
    }
}
