using System.ComponentModel.DataAnnotations;
using Application.Articles;
using Application.Authors;
using Application.Common;
using Application.History;
using Application.Content;
using Application.DTOs;
using Application.DTOs.ContentBlocks;
using Application.Exceptions;
using Application.Interfaces;
using Application.Mappers;
using Application.Security;
using Application.Services;
using Domain.Common;
using Domain.Entities;
using Domain.Events;
using Domain.ValueObjects;

namespace Application.Agents;

/// <summary>Datos de un borrador. En una edición, lo que sea <c>null</c> no cambia.</summary>
public sealed record AgentDraft(
    string? Title = null,
    string? Summary = null,
    IReadOnlyList<ContentBlockDto>? Blocks = null,
    string? Category = null,
    string? Slug = null,
    IReadOnlyList<string>? Tags = null,
    string? CoverImageId = null,
    ExperienceMaterialDto? Experience = null);

/// <summary>Crea un artículo «En revisión», marcado como generado con IA.</summary>
[RequiresPermission(Permission.ArticlesWrite)]
public sealed record CreateAgentDraftCommand(AgentDraft Draft) : ICommand<AgentArticle>;

/// <summary>Edita un artículo en borrador o en revisión y lo deja «En revisión».</summary>
[RequiresPermission(Permission.ArticlesWrite)]
public sealed record UpdateAgentDraftCommand(string? Id, AgentDraft Draft) : ICommand<AgentArticle>;

public sealed record ImportedImage(string Id, string FileName, string Alt, int Width, int Height, string? Url);

[RequiresPermission(Permission.MediaUpload)]
public sealed record ImportImageCommand(string? Url, string? Alt, string? Name) : ICommand<ImportedImage>;

/// <summary>Aplica y valida los datos de un borrador sobre el DTO del artículo.</summary>
internal static class AgentDraftRules
{
    private const int MaxTags = 10;

    // El permiso de quien aporta el caso lo confirma una persona en el admin. El que ya estaba dado vale mientras el caso sea el mismo.
    private static ExperienceMaterialDto WithoutNewPermission(ExperienceMaterialDto sent, ExperienceMaterialDto? stored) => sent with
    {
        PermissionConfirmed = stored is { PermissionConfirmed: true }
            && ExperienceMapper.ToEntity(sent with { PermissionConfirmed = true })?.HasSameContent(ExperienceMapper.ToEntity(stored)) == true
    };

    public static async Task<Error?> ApplyAsync(
        ArticleDto dto, AgentDraft draft, ICategoryRepository categories, IImageService images)
    {
        if (draft.Title is not null) dto.Title = draft.Title.Trim();
        if (draft.Summary is not null) dto.Summary = draft.Summary.Trim();
        if (draft.Blocks is not null) dto.Blocks = [.. draft.Blocks];
        if (draft.Slug is not null) dto.Slug = SlugGenerator.Slugify(draft.Slug);
        if (draft.Experience is not null) dto.Experience = WithoutNewPermission(draft.Experience, dto.Experience);
        if (draft.Tags is not null)
            dto.Tags = draft.Tags.Select(t => t.Trim()).Where(t => t.Length > 0)
                .Distinct(StringComparer.OrdinalIgnoreCase).Take(MaxTags).ToList();

        if (draft.Category is not null)
        {
            var key = draft.Category.Trim();
            var category = EntityId.IsValid(key) ? await categories.GetByIdAsync(key) : await categories.GetBySlugAsync(key);
            if (category is null)
                return Error.Validation("La categoría no existe. Usa el id o el slug que devuelve categories_list.", nameof(draft.Category));

            // ArticleWriter coloca la categoría padre cuando es una subcategoría.
            dto.CategoryId = category.Id;
            dto.SubcategoryId = null;
        }

        if (draft.CoverImageId is not null)
        {
            var imageId = draft.CoverImageId.Trim();
            if (!EntityId.IsValid(imageId) || await images.GetByIdAsync(imageId) is null)
                return Error.Validation("La imagen de portada no existe en la biblioteca.", nameof(draft.CoverImageId));
            dto.CoverImageId = imageId;
            dto.CoverImageUrl = null;
        }

        if (dto.Blocks.Count == 0)
            return Error.Validation("El artículo necesita al menos un bloque de contenido.", nameof(draft.Blocks));

        // El formulario del admin aplica estas mismas reglas al enlazar el modelo.
        var results = new List<ValidationResult>();
        return Validator.TryValidateObject(dto, new ValidationContext(dto), results, validateAllProperties: true)
            ? null
            : Error.Validation(string.Join(" ", results.Select(r => r.ErrorMessage)), results[0].MemberNames.FirstOrDefault());
    }
}

internal sealed class CreateAgentDraftHandler(
    ICommandHandler<CreateArticleCommand, ArticleResponseDto> create,
    EditorialSignature signature,
    ICategoryRepository categories,
    IImageService images) : ICommandHandler<CreateAgentDraftCommand, AgentArticle>
{
    public async Task<Result<AgentArticle>> HandleAsync(CreateAgentDraftCommand command, CancellationToken ct = default)
    {
        var draft = command.Draft;
        var dto = new ArticleDto
        {
            Slug = SlugGenerator.Slugify(draft.Title),
            Author = EditorialAuthors.EditorialGroup.Name
        };
        if (await AgentDraftRules.ApplyAsync(dto, draft, categories, images) is { } error)
            return error;

        // La firma depende de la sección, igual que en la automatización.
        var category = dto.CategoryId is null ? null : await categories.GetByIdAsync(dto.CategoryId);
        await signature.ApplyAsync(dto, category?.Slug, category?.Name, ct);

        var result = await create.HandleAsync(new CreateArticleCommand(dto, new AiProposal(null, false)), ct);
        return result.IsFailure ? result.Error! : AgentArticle.From(result.Value);
    }
}

internal sealed class UpdateAgentDraftHandler(
    IArticleRepository articles,
    ArticleWriter writer,
    ICategoryRepository categories,
    IImageService images,
    IDomainEventPublisher events,
    IAuditTrail audit,
    ContentHistory history,
    TimeProvider clock) : ICommandHandler<UpdateAgentDraftCommand, AgentArticle>
{
    public async Task<Result<AgentArticle>> HandleAsync(UpdateAgentDraftCommand command, CancellationToken ct = default)
    {
        var id = command.Id?.Trim();
        var article = EntityId.IsValid(id) ? await articles.GetByIdAsync(id!) : null;
        if (article is null)
            return Error.NotFound("El artículo no existe.");

        var now = clock.GetUtcNow().UtcDateTime;
        var previousSlug = article.Slug;
        var before = ContentState.Of(article);

        // Antes de tocar nada: si está publicado o programado, aquí termina.
        article.MarcarEditadoPorIa(now);

        var dto = ArticleMapper.ToEditDto(article);
        if (await AgentDraftRules.ApplyAsync(dto, command.Draft, categories, images) is { } error)
            return error;
        if (article.PublishedAt is not null && dto.Slug != previousSlug)
            return Error.Conflict("El artículo estuvo publicado: cambiar su slug exige una redirección y se hace desde el admin.", nameof(dto.Slug));

        var blocks = await writer.PrepareAsync(dto, article.AuthorId);
        ArticleMapper.ApplyUpdate(article, dto, blocks);
        ArticleWriter.ApplyDerivedFields(article);
        article.ValidarInvariantes();
        await writer.EnsureUniqueSlugAsync(article.Slug, article.Id);

        await history.KeepAsync(before, ct);
        await articles.UpdateAsync(article);
        await history.RecordAsync(ContentState.Of(article), VersionChange.Edicion);
        article.Raise(new ArticleUpdated(article.Id, now));
        await events.PublishAsync(article, ct);
        await audit.RecordAsync(AuditAction.ArticleUpdated, article.Id, article.Title, ct);
        return AgentArticle.From(ArticleMapper.ToDto(article));
    }
}

internal sealed class ImportImageHandler(IRemoteImageDownloader downloader, IImageService images)
    : ICommandHandler<ImportImageCommand, ImportedImage>
{
    private const int MaxAlt = 250;

    public async Task<Result<ImportedImage>> HandleAsync(ImportImageCommand command, CancellationToken ct = default)
    {
        if (!WebUri.TryCreateAbsolute(command.Url?.Trim(), out var url))
            return Error.Validation("La URL de la imagen no es válida.", nameof(command.Url));

        var alt = command.Alt?.Trim() ?? string.Empty;
        if (alt.Length is 0 or > MaxAlt)
            return Error.Validation($"Describe la imagen en el texto alternativo (hasta {MaxAlt} caracteres).", nameof(command.Alt));

        var download = await downloader.DownloadAsync(url, ct);
        if (download.IsFailure)
            return download.Error!;

        try
        {
            using var content = new MemoryStream(download.Value.Content, writable: false);
            var stored = await images.ProcessAndStoreDtoAsync(download.Value.FileName, content, alt, null, command.Name, ct);
            return new ImportedImage(
                stored.Id, stored.OriginalFileName, stored.Alt, stored.OriginalWidth, stored.OriginalHeight,
                stored.Variants.OrderByDescending(v => v.Width).FirstOrDefault()?.PublicUrl);
        }
        catch (Exception ex) when (ex is UnsupportedImageFormatException or InvalidImageContentException)
        {
            return Error.Validation(ex.Message, nameof(command.Url));
        }
    }
}
