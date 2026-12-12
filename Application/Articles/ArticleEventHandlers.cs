using Application.Common;
using Application.Realtime;
using Application.Services;
using Domain.Events;

namespace Application.Articles;

/// <summary>
/// Avisa al panel del admin en tiempo real e invalida el menú público cuando cambia un artículo.
/// Ambas acciones son idempotentes, así que un evento repetido por el outbox no causa daño.
/// </summary>
public sealed class ArticleChangeNotifier(IMenuService menu, ICmsChangePublisher? changes = null) :
    IDomainEventHandler<ArticleCreated>,
    IDomainEventHandler<ArticleUpdated>,
    IDomainEventHandler<ArticleDeleted>,
    IDomainEventHandler<ArticlePublished>,
    IDomainEventHandler<ArticleScheduled>,
    IDomainEventHandler<ArticleSentToReview>,
    IDomainEventHandler<ArticleApproved>
{
    public Task HandleAsync(ArticleCreated e, CancellationToken ct = default) => Notify(e.ArticleId, CmsChangeOperation.Created);

    public Task HandleAsync(ArticleUpdated e, CancellationToken ct = default) => Notify(e.ArticleId, CmsChangeOperation.Updated);

    public Task HandleAsync(ArticleDeleted e, CancellationToken ct = default) => Notify(e.ArticleId, CmsChangeOperation.Deleted);

    public Task HandleAsync(ArticlePublished e, CancellationToken ct = default) => Notify(e.ArticleId, CmsChangeOperation.Published);

    public Task HandleAsync(ArticleScheduled e, CancellationToken ct = default) => Notify(e.ArticleId, CmsChangeOperation.Updated);

    public Task HandleAsync(ArticleSentToReview e, CancellationToken ct = default) => Notify(e.ArticleId, CmsChangeOperation.Updated);

    public Task HandleAsync(ArticleApproved e, CancellationToken ct = default) => Notify(e.ArticleId, CmsChangeOperation.Updated);

    private Task Notify(string articleId, CmsChangeOperation operation)
    {
        changes?.Publish(CmsModule.Articles, articleId, operation);
        menu.InvalidateMenu();
        return Task.CompletedTask;
    }
}
