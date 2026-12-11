using Application.Common;
using Application.DTOs;
using Application.Security;
using Application.Seo;
using Application.Services;

namespace Application.Dashboard;

/// <summary>
/// Resumen de la pantalla de inicio. <c>PendingComments</c> es <c>null</c> si el rol no modera comentarios y
/// <c>Seo</c>, si no puede editar todos los artículos.
/// </summary>
public sealed record DashboardDto(
    long PublishedArticles,
    int Categories,
    IReadOnlyList<ArticleResponseDto> RecentArticles,
    IReadOnlyList<CommentResponseDto>? PendingComments,
    SeoHealthSummary? Seo = null);

[NoPermissionRequired("Lo abre todo el panel; el handler exige sesión y solo incluye lo que el rol puede ver.")]
public sealed record GetDashboardQuery(Uri? BaseUri = null) : IQuery<DashboardDto>;

internal sealed class GetDashboardHandler(
    ICurrentActor currentActor,
    IArticleService articles,
    ICategoryService categories,
    ICommentService comments,
    SeoAnalysis seo) : IQueryHandler<GetDashboardQuery, DashboardDto>
{
    private const int Recent = 5;

    public async Task<Result<DashboardDto>> HandleAsync(GetDashboardQuery query, CancellationToken ct = default)
    {
        var actor = await currentActor.GetAsync(ct);
        if (actor.Kind == ActorKind.Anonymous) return Error.Forbidden();

        var (_, published) = await articles.GetPublishedAsync(1, 1);
        return new DashboardDto(
            published,
            (await categories.GetAllAsync()).Count,
            await articles.GetAllAdminAsync(1, Recent),
            // Los comentarios llevan datos de quien los escribe: solo los ve quien modera.
            actor.Can(Permission.CommentsModerate) ? await comments.GetPendingAsync() : null,
            actor.Can(Permission.ArticlesEditAll) ? (await seo.LoadAsync(query.BaseUri, ct: ct)).Overview().Summary : null);
    }
}
