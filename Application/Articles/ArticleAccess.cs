using Application.Common;
using Application.Security;
using Domain.Entities;

namespace Application.Articles;

/// <summary>Permisos que dependen del artículo: de quién es y en qué estado está.</summary>
public static class ArticleAccess
{
    internal static readonly Error EditDenied = Error.Forbidden("No puedes editar este artículo.");

    private static readonly Error PublishDenied =
        Error.Forbidden("No tienes permiso para publicar ni programar. Envíalo a revisión para que alguien lo publique.");

    public static bool CanEdit(Actor actor, string status, string? createdById, DateTime? publishedAt)
    {
        if (actor.Can(Permission.ArticlesEditAll)) return true;
        if (!Enum.TryParse<ArticleStatus>(status, out var current)) return false;
        if (actor.Can(Permission.ArticlesApprove) && current == ArticleStatus.EnRevision) return true;

        return actor is { Kind: ActorKind.User, Id: not null }
            && actor.Can(Permission.ArticlesWrite)
            && createdById == actor.Id
            && publishedAt is null
            && current is ArticleStatus.Borrador or ArticleStatus.EnRevision;
    }

    internal static bool CanEdit(Actor actor, Article article) =>
        CanEdit(actor, article.Status.ToString(), article.CreatedById, article.PublishedAt);

    /// <summary>Publicar, programar o retirar algo público exige el permiso de publicación.</summary>
    internal static Error? CheckTransition(Actor actor, ArticleStatus from, ArticleStatus to) =>
        from != to && (IsPublic(from) || IsPublic(to)) && !actor.Can(Permission.ArticlesPublish) ? PublishDenied : null;

    private static bool IsPublic(ArticleStatus status) => status is ArticleStatus.Publicado or ArticleStatus.Programado;
}
