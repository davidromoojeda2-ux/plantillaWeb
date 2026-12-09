using Application.Common;
using Application.DTOs;
using Application.Interfaces;
using Application.Mappers;
using Domain.Entities;
using Domain.Events;
using Domain.Exceptions;
using Microsoft.Extensions.Logging;

namespace Application.Articles;

/// <summary>Publicación que la automatización habría aplicado a un artículo generado con IA.</summary>
public sealed record AiProposal(DateTime? ProposedPublishAt, bool PublishOnApproval);

/// <summary>Crea un artículo. Con <paramref name="GeneratedByAi"/> queda en revisión y el estado del DTO se ignora.</summary>
public sealed record CreateArticleCommand(ArticleDto Article, AiProposal? GeneratedByAi = null) : ICommand<ArticleResponseDto>;

public sealed record UpdateArticleCommand(string Id, ArticleDto Article) : ICommand<ArticleResponseDto>;

public sealed record DeleteArticleCommand(string Id) : ICommand<Unit>;

/// <summary>Marca o desmarca el artículo como destacado del Hero. Devuelve el nuevo valor.</summary>
public sealed record ToggleFeaturedArticleCommand(string Id) : ICommand<bool>;

public enum ApprovalDecision
{
    Publish,
    Schedule,
    KeepDraft
}

/// <summary>Aprobación humana de un artículo generado con IA, con la publicación que decida la persona.</summary>
public sealed record ApproveArticleCommand(string Id, string Reviewer, ApprovalDecision Decision, DateTime? ScheduledAt = null)
    : ICommand<ArticleResponseDto>;

/// <summary>Publica los artículos programados cuya fecha ya llegó. Devuelve cuántos se publicaron.</summary>
public sealed record PublishScheduledArticlesCommand : ICommand<int>;

internal sealed class CreateArticleHandler(
    IArticleRepository articles,
    ArticleWriter writer,
    IDomainEventPublisher events,
    TimeProvider clock) : ICommandHandler<CreateArticleCommand, ArticleResponseDto>
{
    public async Task<Result<ArticleResponseDto>> HandleAsync(CreateArticleCommand command, CancellationToken ct = default)
    {
        var dto = command.Article;
        var now = clock.GetUtcNow().UtcDateTime;

        var blocks = await writer.PrepareAsync(dto);
        if (dto.Featured && command.GeneratedByAi is null
            && await writer.CheckHeroEligibilityAsync(dto.CoverImageId, dto.CoverImageUrl, dto.Blocks, null) is { } heroError)
        {
            return heroError;
        }

        var article = ArticleMapper.ToEntity(dto, blocks);
        ArticleWriter.ApplyDerivedFields(article);

        if (command.GeneratedByAi is { } proposal)
            article.MarcarGeneradoPorIa(proposal.ProposedPublishAt, proposal.PublishOnApproval, now);
        else
            article.CambiarEstado(ArticleMapper.ParseStatus(dto.Status), dto.ScheduledAt, now);

        article.ValidarInvariantes();
        await writer.EnsureUniqueSlugAsync(article.Slug);

        await articles.InsertAsync(article);
        article.Raise(new ArticleCreated(article.Id, now));
        await events.PublishAsync(article, ct);
        return ArticleMapper.ToDto(article);
    }
}

internal sealed class UpdateArticleHandler(
    IArticleRepository articles,
    ArticleWriter writer,
    IDomainEventPublisher events,
    TimeProvider clock) : ICommandHandler<UpdateArticleCommand, ArticleResponseDto>
{
    public async Task<Result<ArticleResponseDto>> HandleAsync(UpdateArticleCommand command, CancellationToken ct = default)
    {
        var dto = command.Article;
        var now = clock.GetUtcNow().UtcDateTime;

        var existing = await articles.GetByIdAsync(command.Id);
        if (existing is null)
            return Error.NotFound("El artículo no existe.");

        var blocks = await writer.PrepareAsync(dto);
        if (dto.Featured
            && await writer.CheckHeroEligibilityAsync(dto.CoverImageId, dto.CoverImageUrl, dto.Blocks, command.Id) is { } heroError)
        {
            return heroError;
        }

        ArticleMapper.ApplyUpdate(existing, dto, blocks);
        ArticleWriter.ApplyDerivedFields(existing);
        existing.CambiarEstado(ArticleMapper.ParseStatus(dto.Status), dto.ScheduledAt, now);
        existing.ValidarInvariantes();
        await writer.EnsureUniqueSlugAsync(existing.Slug, command.Id);

        await articles.UpdateAsync(existing);
        existing.Raise(new ArticleUpdated(existing.Id, now));
        await events.PublishAsync(existing, ct);
        return ArticleMapper.ToDto(existing);
    }
}

internal sealed class DeleteArticleHandler(
    IArticleRepository articles,
    IDomainEventPublisher events,
    TimeProvider clock) : ICommandHandler<DeleteArticleCommand, Unit>
{
    public async Task<Result<Unit>> HandleAsync(DeleteArticleCommand command, CancellationToken ct = default)
    {
        if (await articles.GetByIdAsync(command.Id) is null)
            return Error.NotFound("El artículo no existe.");

        await articles.DeleteAsync(command.Id);
        await events.PublishAsync([new ArticleDeleted(command.Id, clock.GetUtcNow().UtcDateTime)], ct);
        return Unit.Value;
    }
}

internal sealed class ToggleFeaturedArticleHandler(
    IArticleRepository articles,
    ArticleWriter writer,
    IDomainEventPublisher events,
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

        var now = clock.GetUtcNow().UtcDateTime;
        article.Featured = willBeFeatured;
        article.UpdatedAt = now;
        await articles.UpdateAsync(article);
        article.Raise(new ArticleUpdated(article.Id, now));
        await events.PublishAsync(article, ct);
        return willBeFeatured;
    }
}

internal sealed class ApproveArticleHandler(
    IArticleRepository articles,
    IDomainEventPublisher events,
    TimeProvider clock) : ICommandHandler<ApproveArticleCommand, ArticleResponseDto>
{
    public async Task<Result<ArticleResponseDto>> HandleAsync(ApproveArticleCommand command, CancellationToken ct = default)
    {
        var article = await articles.GetByIdAsync(command.Id);
        if (article is null)
            return Error.NotFound("El artículo no existe.");

        var now = clock.GetUtcNow().UtcDateTime;
        if (command.Decision == ApprovalDecision.Schedule)
        {
            // Se comprueba antes de aprobar para que un error deje el artículo en revisión.
            if (command.ScheduledAt is null)
                return Error.Validation("Indica la fecha y hora de publicación.", nameof(Article.ScheduledAt));
            if (command.ScheduledAt.Value <= now)
                return Error.Validation("La fecha de publicación programada debe ser futura.", nameof(Article.ScheduledAt));
        }

        article.Aprobar(command.Reviewer, now);
        switch (command.Decision)
        {
            case ApprovalDecision.Publish:
                article.Publicar(now);
                break;
            case ApprovalDecision.Schedule:
                article.Programar(command.ScheduledAt!.Value, now);
                break;
        }

        await articles.UpdateAsync(article);
        await events.PublishAsync(article, ct);
        return ArticleMapper.ToDto(article);
    }
}

internal sealed class PublishScheduledArticlesHandler(
    IArticleRepository articles,
    IDomainEventPublisher events,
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
                logger.LogWarning("No se publica el artículo programado {ArticleId}: {Reason}", article.Id, ex.Message);
                continue;
            }

            await articles.UpdateAsync(article);
            await events.PublishAsync(article, ct);
            published++;
        }

        return published;
    }
}
