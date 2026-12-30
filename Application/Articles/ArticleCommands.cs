using Application.Common;
using Application.Content;
using Application.DTOs;
using Application.History;
using Application.Interfaces;
using Application.Mappers;
using Application.Redirects;
using Application.Security;
using Domain.Content;
using Domain.Entities;
using Domain.Events;
using Domain.Exceptions;
using Microsoft.Extensions.Logging;

namespace Application.Articles;

/// <summary>Publicación que la automatización habría aplicado a un artículo generado con IA.</summary>
public sealed record AiProposal(DateTime? ProposedPublishAt, bool PublishOnApproval);

/// <summary>Crea un artículo. Con <paramref name="GeneratedByAi"/> queda en revisión y el estado del DTO se ignora.</summary>
[RequiresPermission(Permission.ArticlesWrite)]
public sealed record CreateArticleCommand(ArticleDto Article, AiProposal? GeneratedByAi = null) : ICommand<ArticleResponseDto>;

/// <summary>
/// Reemplaza el contenido del artículo. Con <paramref name="ExpectedUpdatedAt"/> (la marca de versión con la que se
/// abrió) falla con <c>Conflict</c> en el campo <see cref="StaleField"/> si el artículo cambió desde entonces; sin ella
/// guarda encima, como el worker, MCP y el historial.
/// </summary>
[NoPermissionRequired("Depende de quién creó el artículo y de su estado: lo comprueba el handler con ArticleAccess.")]
public sealed record UpdateArticleCommand(
    string Id, ArticleDto Article, VersionToRestore? Restore = null, DateTime? ExpectedUpdatedAt = null)
    : ICommand<ArticleResponseDto>
{
    public const string StaleField = "UpdatedAt";
}

/// <summary>Versión de la que sale el contenido. Con <paramref name="NeedsReview"/> el artículo vuelve a revisión.</summary>
public sealed record VersionToRestore(int Number, bool NeedsReview);

[RequiresPermission(Permission.ArticlesDelete)]
public sealed record DeleteArticleCommand(string Id) : ICommand<Unit>;

/// <summary>Marca o desmarca el artículo como destacado del Hero. Devuelve el nuevo valor.</summary>
[RequiresPermission(Permission.ArticlesPublish)]
public sealed record ToggleFeaturedArticleCommand(string Id) : ICommand<bool>;

public enum ApprovalDecision
{
    Publish,
    Schedule,
    KeepDraft
}

/// <summary>
/// Aprobación humana de un artículo generado con IA, con la publicación que decida la persona. Quien revisa es quien
/// ejecuta el comando; sin <paramref name="Decision"/> no se aprueba ni se publica. Con <paramref name="ExpectedUpdatedAt"/>
/// (la marca de versión del texto que se revisó) falla con <c>Conflict</c> si el artículo cambió desde entonces.
/// </summary>
[RequiresPermission(Permission.ArticlesApprove)]
public sealed record ApproveArticleCommand(
    string Id, ApprovalDecision? Decision, DateTime? ScheduledAt = null, DateTime? ExpectedUpdatedAt = null)
    : ICommand<ArticleResponseDto>
{
    public const string DecisionField = "Decision";
}

/// <summary>Publica los artículos programados cuya fecha ya llegó. Devuelve cuántos se publicaron.</summary>
[RequiresPermission(Permission.ArticlesPublish)]
public sealed record PublishScheduledArticlesCommand : ICommand<int>;

internal static class ArticleAudit
{
    /// <summary>Acción que describe la llegada a un estado.</summary>
    public static AuditAction ActionFor(ArticleStatus status) => status switch
    {
        ArticleStatus.Publicado => AuditAction.ArticlePublished,
        ArticleStatus.Programado => AuditAction.ArticleScheduled,
        ArticleStatus.EnRevision => AuditAction.ArticleSentToReview,
        _ => AuditAction.ArticleUnpublished
    };
}

internal sealed class CreateArticleHandler(
    IArticleRepository articles,
    ArticleWriter writer,
    IDomainEventPublisher events,
    ICurrentActor currentActor,
    IAuditTrail audit,
    ContentHistory history,
    TimeProvider clock) : ICommandHandler<CreateArticleCommand, ArticleResponseDto>
{
    public async Task<Result<ArticleResponseDto>> HandleAsync(CreateArticleCommand command, CancellationToken ct = default)
    {
        var dto = command.Article;
        var now = clock.GetUtcNow().UtcDateTime;
        var actor = await currentActor.GetAsync(ct);

        if (command.GeneratedByAi is null
            && ArticleAccess.CheckTransition(actor, ArticleStatus.Borrador, ArticleMapper.ParseStatus(dto.Status)) is { } denied)
        {
            return denied;
        }

        if (command.GeneratedByAi is null && FieldRules.Article(dto, null) is { } invalid)
            return invalid;

        if (!actor.Can(Permission.ArticlesPublish))
            dto.Featured = false;

        // Lo que genera la IA conserva la firma del original aunque esa persona esté ya desactivada.
        var blocks = await writer.PrepareAsync(dto, command.GeneratedByAi is null ? null : dto.AuthorId);
        if (dto.Featured == true && command.GeneratedByAi is null
            && await writer.CheckHeroEligibilityAsync(dto.CoverImageId, dto.CoverImageUrl, dto.Blocks, null) is { } heroError)
        {
            return heroError;
        }

        var article = ArticleMapper.ToEntity(dto, blocks);
        article.CreatedById = actor.Kind == ActorKind.User ? actor.Id : null;
        ArticleWriter.ApplyDerivedFields(article);

        if (command.GeneratedByAi is { } proposal)
            article.MarcarGeneradoPorIa(proposal.ProposedPublishAt, proposal.PublishOnApproval, now);
        else
            article.CambiarEstado(ArticleMapper.ParseStatus(dto.Status), dto.ScheduledAt, now);

        article.ValidarInvariantes();
        await writer.EnsureUniqueSlugAsync(article.Slug);

        await articles.InsertAsync(article);
        await history.RecordAsync(ContentState.Of(article), VersionChange.Creacion);
        article.Raise(new ArticleCreated(article.Id, now));
        await events.PublishAsync(article, ct);
        await audit.RecordAsync(AuditAction.ArticleCreated, article.Id, article.Title, ct);
        if (article.Status != ArticleStatus.Borrador)
            await audit.RecordAsync(ArticleAudit.ActionFor(article.Status), article.Id, article.Title, ct);
        return ArticleMapper.ToDto(article);
    }
}

internal sealed class UpdateArticleHandler(
    IArticleRepository articles,
    ArticleWriter writer,
    IDomainEventPublisher events,
    IRedirectRegistrar redirects,
    ICurrentActor currentActor,
    IAuditTrail audit,
    ContentHistory history,
    TimeProvider clock) : ICommandHandler<UpdateArticleCommand, ArticleResponseDto>
{
    public async Task<Result<ArticleResponseDto>> HandleAsync(UpdateArticleCommand command, CancellationToken ct = default)
    {
        var dto = command.Article;
        var now = clock.GetUtcNow().UtcDateTime;

        var existing = await articles.GetByIdAsync(command.Id);
        if (existing is null)
            return Error.NotFound("El artículo no existe.");

        var actor = await currentActor.GetAsync(ct);
        var previousStatus = existing.Status;
        var previousSlug = existing.Slug;
        var before = ContentState.Of(existing);
        if (!ArticleAccess.CanEdit(actor, existing))
            return ArticleAccess.EditDenied;
        if (command.ExpectedUpdatedAt is { } expected && !Versioning.SameInstant(expected, existing.UpdatedAt))
            return Error.Conflict(Versioning.StaleMessage("artículo"), UpdateArticleCommand.StaleField);
        if (ArticleAccess.CheckTransition(actor, previousStatus, ArticleMapper.ParseStatus(dto.Status)) is { } denied)
            return denied;
        // Al restaurar una versión el contenido es el que ya se guardó: no se le exigen los límites de hoy.
        if (command.Restore is null && FieldRules.Article(dto, existing) is { } invalid)
            return invalid;
        if (dto.Featured is null || !actor.Can(Permission.ArticlesPublish))
            dto.Featured = existing.Featured;

        var blocks = await writer.PrepareAsync(dto, existing.AuthorId);
        if (dto.Featured == true
            && await writer.CheckHeroEligibilityAsync(dto.CoverImageId, dto.CoverImageUrl, dto.Blocks, command.Id) is { } heroError)
        {
            return heroError;
        }

        ArticleMapper.ApplyUpdate(existing, dto, blocks);
        ArticleWriter.ApplyDerivedFields(existing);
        if (command.Restore is { NeedsReview: true })
            existing.MarcarEditadoPorIa(now);
        else
            existing.CambiarEstado(ArticleMapper.ParseStatus(dto.Status), dto.ScheduledAt, now);
        existing.ValidarInvariantes();
        await writer.EnsureUniqueSlugAsync(existing.Slug, command.Id);

        await history.KeepAsync(before, ct);

        // PublishedAt se conserva al despublicar: indica que la dirección llegó a ser pública.
        if (existing.PublishedAt is not null && existing.Slug != previousSlug)
            await redirects.SlugChangedAsync(PublicPaths.Article(previousSlug), PublicPaths.Article(existing.Slug), ct);

        await articles.UpdateAsync(existing);
        await history.RecordAsync(
            ContentState.Of(existing), command.Restore is null ? VersionChange.Edicion : VersionChange.Restauracion, command.Restore?.Number);
        existing.Raise(new ArticleUpdated(existing.Id, now));
        await events.PublishAsync(existing, ct);
        await audit.RecordAsync(
            command.Restore is not null ? AuditAction.VersionRestored
            : existing.Status == previousStatus ? AuditAction.ArticleUpdated
            : ArticleAudit.ActionFor(existing.Status),
            existing.Id, existing.Title, ct);
        return ArticleMapper.ToDto(existing);
    }
}

internal sealed class DeleteArticleHandler(
    IArticleRepository articles,
    IDomainEventPublisher events,
    IAuditTrail audit,
    ContentHistory history,
    TimeProvider clock) : ICommandHandler<DeleteArticleCommand, Unit>
{
    public async Task<Result<Unit>> HandleAsync(DeleteArticleCommand command, CancellationToken ct = default)
    {
        var article = await articles.GetByIdAsync(command.Id);
        if (article is null)
            return Error.NotFound("El artículo no existe.");

        await articles.DeleteAsync(command.Id);
        await history.DeleteAsync(VersionedContent.Articulo, command.Id);
        await events.PublishAsync([new ArticleDeleted(command.Id, clock.GetUtcNow().UtcDateTime)], ct);
        await audit.RecordAsync(AuditAction.ArticleDeleted, command.Id, article.Title, ct);
        return Unit.Value;
    }
}

internal sealed class ToggleFeaturedArticleHandler(
    IArticleRepository articles,
    ArticleWriter writer,
    IDomainEventPublisher events,
    IAuditTrail audit,
    TimeProvider clock) : ICommandHandler<ToggleFeaturedArticleCommand, bool>
{
    public async Task<Result<bool>> HandleAsync(ToggleFeaturedArticleCommand command, CancellationToken ct = default)
    {
        var article = await articles.GetByIdAsync(command.Id);
        if (article is null)
            return Error.NotFound("El artículo no existe.");

        var willBeFeatured = !article.Featured;
        if (willBeFeatured)
        {
            var dto = ArticleMapper.ToDto(article);
            if (await writer.CheckHeroEligibilityAsync(dto.CoverImageId, dto.CoverImageUrl, dto.Blocks, command.Id) is { } heroError)
                return heroError;
        }

        // Destacar no es editar: no cambia la fecha «Actualizado el» ni el aviso de desactualizado.
        await articles.SetFeaturedAsync(article.Id, willBeFeatured, ct);
        article.Featured = willBeFeatured;
        article.Raise(new ArticleUpdated(article.Id, clock.GetUtcNow().UtcDateTime));
        await events.PublishAsync(article, ct);
        await audit.RecordAsync(
            willBeFeatured ? AuditAction.ArticleFeatured : AuditAction.ArticleUnfeatured, article.Id, article.Title, ct);
        return willBeFeatured;
    }
}

internal sealed class ApproveArticleHandler(
    IArticleRepository articles,
    ICurrentActor currentActor,
    IDomainEventPublisher events,
    IAuditTrail audit,
    ContentHistory history,
    TimeProvider clock) : ICommandHandler<ApproveArticleCommand, ArticleResponseDto>
{
    public async Task<Result<ArticleResponseDto>> HandleAsync(ApproveArticleCommand command, CancellationToken ct = default)
    {
        var article = await articles.GetByIdAsync(command.Id);
        if (article is null)
            return Error.NotFound("El artículo no existe.");

        if (command.ExpectedUpdatedAt is { } expected && !Versioning.SameInstant(expected, article.UpdatedAt))
            return Error.Conflict(Versioning.StaleMessage("artículo"), UpdateArticleCommand.StaleField);

        if (command.Decision is not { } decision || !Enum.IsDefined(decision))
            return Error.Validation("Elige qué hacer con el artículo: publicarlo, programarlo o dejarlo como borrador.", ApproveArticleCommand.DecisionField);

        var now = clock.GetUtcNow().UtcDateTime;
        if (decision == ApprovalDecision.Schedule)
        {
            // Se comprueba antes de aprobar para que un error deje el artículo en revisión.
            if (command.ScheduledAt is null)
                return Error.Validation("Indica la fecha y hora de publicación.", nameof(Article.ScheduledAt));
            if (command.ScheduledAt.Value <= now)
                return Error.Validation("La fecha de publicación programada debe ser futura.", nameof(Article.ScheduledAt));
        }

        article.Aprobar((await currentActor.GetAsync(ct)).Name, now);
        switch (decision)
        {
            case ApprovalDecision.Publish:
                article.Publicar(now);
                break;
            case ApprovalDecision.Schedule:
                article.Programar(command.ScheduledAt!.Value, now);
                break;
        }

        await articles.UpdateAsync(article);
        await history.ApproveAsync(ContentState.Of(article));
        await events.PublishAsync(article, ct);
        await audit.RecordAsync(AuditAction.ArticleApproved, article.Id, article.Title, ct);
        if (article.Status != ArticleStatus.Borrador)
            await audit.RecordAsync(ArticleAudit.ActionFor(article.Status), article.Id, article.Title, ct);
        return ArticleMapper.ToDto(article);
    }
}

internal sealed class PublishScheduledArticlesHandler(
    IArticleRepository articles,
    IDomainEventPublisher events,
    IAuditTrail audit,
    TimeProvider clock,
    ILogger<PublishScheduledArticlesHandler> logger) : ICommandHandler<PublishScheduledArticlesCommand, int>
{
    public async Task<Result<int>> HandleAsync(PublishScheduledArticlesCommand command, CancellationToken ct = default)
    {
        var now = clock.GetUtcNow().UtcDateTime;
        var published = 0;

        foreach (var article in await articles.GetScheduledToPublishAsync(now))
        {
            try
            {
                article.Publicar(now);
            }
            catch (DomainValidationException ex)
            {
                // Uno inválido (por ejemplo, de IA sin aprobar) no impide publicar los demás.
                // El mensaje de las marcas pendientes las cita, y su texto no va a los logs.
                var pending = article.GetPendingMarkers().Count;
                logger.LogWarning("No se publica el artículo programado {ArticleId}: {Reason}", article.Id,
                    pending > 0 ? $"tiene {pending} marcas de contenido pendiente" : ex.Message);
                continue;
            }

            await articles.UpdateAsync(article);
            await events.PublishAsync(article, ct);
            await audit.RecordAsync(AuditAction.ArticlePublished, article.Id, article.Title, ct);
            published++;
        }

        return published;
    }
}
