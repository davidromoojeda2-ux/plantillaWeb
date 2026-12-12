using Application.Articles;
using Application.Common;
using Application.DTOs;
using Application.Interfaces;
using Application.Mappers;
using Application.Security;
using Application.Services;
using Domain.ContentBlocks;
using Domain.Entities;

namespace Application.History;

/// <param name="Notices">Lo que no se pudo recuperar tal cual.</param>
public sealed record RestoredVersion(IReadOnlyList<string> Notices);

/// <summary>Vuelve a poner el contenido de una versión. Es una edición más: no cambia la dirección ni publica.</summary>
[NoPermissionRequired("Exige poder editar ese contenido: lo comprueba el handler con VersionedContentAccess.")]
public sealed record RestoreVersionCommand(VersionedContent Kind, string ContentId, int Number) : ICommand<RestoredVersion>;

internal sealed class RestoreVersionHandler(
    VersionedContentAccess access,
    IContentVersionRepository versions,
    ICommandHandler<UpdateArticleCommand, ArticleResponseDto> updateArticle,
    IPageService pages,
    IAuthorRepository authors,
    ICategoryRepository categories,
    IImageService images,
    IDocumentService documents) : ICommandHandler<RestoreVersionCommand, RestoredVersion>
{
    public async Task<Result<RestoredVersion>> HandleAsync(RestoreVersionCommand command, CancellationToken ct = default)
    {
        var loaded = await access.LoadAsync(command.Kind, command.ContentId, ct);
        if (loaded.IsFailure) return loaded.Error!;

        var version = await versions.GetAsync(command.Kind, command.ContentId, command.Number, ct);
        if (version is null) return Error.NotFound("Esa versión ya no existe.");

        var snapshot = version.Snapshot;
        var notices = new List<string>();
        await CheckBodyImagesAsync(snapshot, notices);

        if (loaded.Value.Page is { } page)
        {
            await pages.UpdateAsync(page.Id, new PageDto
            {
                Title = snapshot.Title,
                Slug = page.Slug,
                Subtitle = snapshot.Summary,
                Blocks = ContentBlockMapper.ToDtoList(snapshot.Blocks),
                Order = page.Order,
                ShowInFooter = page.ShowInFooter
            }, version.Number);
            return new RestoredVersion(notices);
        }

        var article = loaded.Value.Article!;
        if (version.NeedsReview && article.Status is ArticleStatus.Publicado or ArticleStatus.Programado)
        {
            return Error.Conflict(
                "Esa versión es de la IA y nadie la aprobó. Pasa el artículo a borrador, restáurala y apruébala antes de publicar.");
        }

        var dto = ArticleMapper.ToEditDto(article);
        dto.Title = snapshot.Title;
        dto.Summary = snapshot.Summary;
        dto.Blocks = ContentBlockMapper.ToDtoList(snapshot.Blocks);
        dto.Tags = [.. snapshot.Tags];
        dto.ImageIds = [.. snapshot.ImageIds];
        await RestoreAuthorAsync(dto, article, snapshot, notices, ct);
        await RestoreCategoryAsync(dto, snapshot, notices);
        await RestoreCoverAsync(dto, snapshot, notices);
        await RestoreDocumentsAsync(dto, snapshot, notices, ct);

        var updated = await updateArticle.HandleAsync(
            new UpdateArticleCommand(article.Id, dto, new VersionToRestore(version.Number, version.NeedsReview)), ct);
        return updated.IsFailure ? updated.Error! : new RestoredVersion(notices);
    }

    private async Task RestoreAuthorAsync(
        ArticleDto dto, Article article, ContentSnapshot snapshot, List<string> notices, CancellationToken ct)
    {
        if (snapshot.AuthorId is null || snapshot.AuthorId == article.AuthorId) return;
        if (await authors.GetByIdAsync(snapshot.AuthorId, ct) is { IsActive: true })
            dto.AuthorId = snapshot.AuthorId;
        else
            notices.Add($"{snapshot.Author} ya no está disponible como autor: se mantiene la firma actual.");
    }

    private async Task RestoreCategoryAsync(ArticleDto dto, ContentSnapshot snapshot, List<string> notices)
    {
        if (snapshot.CategoryId is null) return;
        if (await categories.GetByIdAsync(snapshot.CategoryId) is null)
        {
            notices.Add("La categoría de esa versión ya no existe: se mantiene la actual.");
            return;
        }

        dto.CategoryId = snapshot.CategoryId;
        dto.SubcategoryId = snapshot.SubcategoryId is { } id && await categories.GetByIdAsync(id) is not null ? id : null;
        if (snapshot.SubcategoryId is not null && dto.SubcategoryId is null)
            notices.Add("La subcategoría de esa versión ya no existe.");
    }

    private async Task RestoreCoverAsync(ArticleDto dto, ContentSnapshot snapshot, List<string> notices)
    {
        if (!string.IsNullOrEmpty(snapshot.CoverImageId)
            && !(await images.GetVariantsDictAsync([snapshot.CoverImageId])).ContainsKey(snapshot.CoverImageId))
        {
            notices.Add("La portada de esa versión ya no está en la biblioteca: se mantiene la actual.");
            return;
        }

        dto.CoverImageId = snapshot.CoverImageId;
        dto.CoverImageUrl = snapshot.CoverImageUrl;
    }

    private async Task RestoreDocumentsAsync(ArticleDto dto, ContentSnapshot snapshot, List<string> notices, CancellationToken ct)
    {
        dto.DocumentIds = [];
        if (snapshot.DocumentIds.Count == 0) return;

        var found = (await documents.GetByIdsAsync(snapshot.DocumentIds, ct)).Select(d => d.Id).ToHashSet();
        dto.DocumentIds = snapshot.DocumentIds.Where(found.Contains).ToList();
        if (dto.DocumentIds.Count < snapshot.DocumentIds.Count)
            notices.Add("Algún documento de esa versión ya no existe. Revisa los adjuntos.");
    }

    private async Task CheckBodyImagesAsync(ContentSnapshot snapshot, List<string> notices)
    {
        var ids = snapshot.Blocks.OfType<ContentImageBlock>().Select(b => b.ImageId)
            .Where(id => !string.IsNullOrEmpty(id)).Select(id => id!).Distinct().ToList();
        if (ids.Count > 0 && (await images.GetVariantsDictAsync(ids)).Count < ids.Count)
            notices.Add("Alguna imagen del texto ya no está en la biblioteca. Revisa el contenido.");
    }
}
