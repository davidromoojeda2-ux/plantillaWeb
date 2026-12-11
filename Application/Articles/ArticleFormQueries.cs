using Application.Authors;
using Application.Common;
using Application.Configuration;
using Application.DTOs;
using Application.Interfaces;
using Application.Mappers;
using Application.Security;
using Application.Services;
using Domain.Entities;
using Microsoft.Extensions.Options;

namespace Application.Articles;

/// <summary>Qué puede hacer quien abre el formulario; el formulario enseña solo eso y los casos de uso lo vuelven a comprobar.</summary>
public sealed record ArticleFormPermissions(
    bool CanPublish, bool CanApprove, bool CanWrite, bool CanManageCategories, bool CanUploadMedia, bool CanManageMedia);

/// <summary>Listas y límites del formulario, iguales para crear y para editar.</summary>
public sealed record ArticleFormOptions(
    IReadOnlyList<CategoryResponseDto> Categories,
    IReadOnlyList<AuthorOption> Authors,
    int MaxDocuments,
    ArticleFormPermissions Permissions);

/// <summary>
/// Revisión humana: lo que propuso la automatización y quién revisó. <paramref name="SuggestedDecision"/> y
/// <paramref name="SuggestedScheduledAt"/> (UTC) solo se ofrecen como punto de partida: la persona elige.
/// </summary>
public sealed record ArticleReview(
    bool GeneratedByAi,
    bool RequiresReview,
    DateTime? ProposedPublishAt,
    bool PublishOnApproval,
    string? ReviewedBy,
    DateTime? ReviewedAt,
    ApprovalDecision SuggestedDecision,
    DateTime SuggestedScheduledAt);

/// <summary>El artículo con todo lo que pinta su formulario. <paramref name="VersionStamp"/> es el <c>ExpectedUpdatedAt</c> al guardar.</summary>
public sealed record ArticleForEdit(
    ArticleResponseDto Article,
    ArticleReview Review,
    IReadOnlyList<DocumentResponseDto> Documents,
    ArticleFormOptions Options,
    DateTime VersionStamp);

/// <summary>Valores iniciales del formulario de un artículo nuevo.</summary>
public sealed record ArticleFormDefaults(ArticleDto Article, ArticleFormOptions Options);

/// <summary>Abre el artículo para editarlo. <c>NotFound</c> si no existe y <c>Forbidden</c> si esa persona no puede editarlo.</summary>
public sealed record GetArticleForEditQuery(string Id) : IQuery<ArticleForEdit>;

[RequiresPermission(Permission.ArticlesWrite)]
public sealed record GetArticleFormDefaultsQuery : IQuery<ArticleFormDefaults>;

internal sealed class ArticleFormOptionsProvider(
    ICategoryService categories,
    IQueryHandler<GetAuthorOptionsQuery, IReadOnlyList<AuthorOption>> authors,
    IOptions<DocumentsOptions> documents)
{
    public async Task<ArticleFormOptions> GetAsync(Actor actor, string? currentAuthorId, CancellationToken ct)
    {
        var allCategories = (await categories.GetAllAsync()).OrderBy(c => c.Order).ToList();
        var authorOptions = await authors.HandleAsync(new GetAuthorOptionsQuery(currentAuthorId), ct);
        return new ArticleFormOptions(
            allCategories,
            authorOptions.IsSuccess ? authorOptions.Value : [],
            documents.Value.MaxPerArticle,
            new ArticleFormPermissions(
                actor.Can(Permission.ArticlesPublish),
                actor.Can(Permission.ArticlesApprove),
                actor.Can(Permission.ArticlesWrite),
                actor.Can(Permission.CategoriesManage),
                actor.Can(Permission.MediaUpload),
                actor.Can(Permission.MediaManage)));
    }
}

internal sealed class GetArticleForEditHandler(
    IArticleService articles,
    IDocumentService documents,
    ArticleFormOptionsProvider options,
    ICurrentActor currentActor,
    TimeProvider clock) : IQueryHandler<GetArticleForEditQuery, ArticleForEdit>
{
    private static readonly TimeZoneInfo Madrid = TimeZoneInfo.FindSystemTimeZoneById("Europe/Madrid");

    public async Task<Result<ArticleForEdit>> HandleAsync(GetArticleForEditQuery query, CancellationToken ct = default)
    {
        var article = await articles.GetByIdAsync(query.Id);
        if (article is null)
            return Error.NotFound("El artículo no existe.");

        var actor = await currentActor.GetAsync(ct);
        if (!ArticleAccess.CanEdit(actor, article.Status, article.CreatedById, article.PublishedAt))
            return ArticleAccess.EditDenied;

        var attached = (await documents.GetByIdsAsync(article.DocumentIds, ct)).ToDictionary(d => d.Id);
        return new ArticleForEdit(
            article,
            ReviewOf(article, clock.GetUtcNow().UtcDateTime),
            [.. article.DocumentIds.Where(attached.ContainsKey).Select(id => attached[id])],
            await options.GetAsync(actor, article.AuthorId, ct),
            article.UpdatedAt);
    }

    /// <summary>
    /// Con una fecha propuesta que aún no pasó, programar; si la automatización habría publicado ya, publicar; si no,
    /// dejar como borrador. Sin propuesta futura la fecha sugerida es mañana a las 9:00, hora de Madrid.
    /// </summary>
    private static ArticleReview ReviewOf(ArticleResponseDto article, DateTime now)
    {
        var upcoming = article.ProposedPublishAt is { } proposed && proposed > now;
        var tomorrowAt9 = TimeZoneInfo.ConvertTimeToUtc(
            DateTime.SpecifyKind(TimeZoneInfo.ConvertTimeFromUtc(now, Madrid).Date.AddDays(1).AddHours(9), DateTimeKind.Unspecified), Madrid);

        return new ArticleReview(
            string.Equals(article.Origin, nameof(ArticleOrigin.Ia), StringComparison.OrdinalIgnoreCase),
            article.RequiresReview,
            article.ProposedPublishAt,
            article.PublishOnApproval,
            article.ReviewedBy,
            article.ReviewedAt,
            upcoming ? ApprovalDecision.Schedule : article.PublishOnApproval ? ApprovalDecision.Publish : ApprovalDecision.KeepDraft,
            upcoming ? article.ProposedPublishAt!.Value : tomorrowAt9);
    }
}

internal sealed class GetArticleFormDefaultsHandler(
    ArticleFormOptionsProvider options,
    IAdminUserRepository users,
    ICurrentActor currentActor) : IQueryHandler<GetArticleFormDefaultsQuery, ArticleFormDefaults>
{
    public async Task<Result<ArticleFormDefaults>> HandleAsync(GetArticleFormDefaultsQuery query, CancellationToken ct = default)
    {
        var actor = await currentActor.GetAsync(ct);
        var formOptions = await options.GetAsync(actor, null, ct);

        // Quien no puede publicar empieza por un borrador y lo envía a revisión.
        var article = new ArticleDto { Status = formOptions.Permissions.CanPublish ? nameof(ArticleStatus.Publicado) : nameof(ArticleStatus.Borrador) };

        // Si quien escribe tiene un autor con su nombre, se propone; si no, elige.
        if (actor is { Kind: ActorKind.User, Id: { } userId } && await users.GetByIdAsync(userId) is { } user)
        {
            article.AuthorId = formOptions.Authors.FirstOrDefault(
                a => a.IsActive && string.Equals(a.Name, user.DisplayName, StringComparison.OrdinalIgnoreCase))?.Id;
        }

        return new ArticleFormDefaults(article, formOptions);
    }
}
