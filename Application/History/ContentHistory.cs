using System.Security.Cryptography;
using System.Text.Json;
using Application.Interfaces;
using Application.Mappers;
using Application.Security;
using Domain.Entities;
using Microsoft.Extensions.Logging;

namespace Application.History;

/// <summary>Contenido de un artículo o una página en un momento, listo para guardarse como versión.</summary>
public sealed record ContentState(
    VersionedContent Kind, string ContentId, ContentSnapshot Snapshot, bool NeedsReview, DateTime UpdatedAt)
{
    public static ContentState Of(Article article) =>
        new(VersionedContent.Articulo, article.Id, ContentSnapshot.Of(article), article.RequiresReview, article.UpdatedAt);

    public static ContentState Of(InformativePage page) =>
        new(VersionedContent.Pagina, page.Id, ContentSnapshot.Of(page), false, page.UpdatedAt);

    /// <summary>Solo cuenta el contenido. Con autor enlazado no entra su nombre: renombrarlo no es editar el artículo.</summary>
    public string Fingerprint()
    {
        var json = JsonSerializer.SerializeToUtf8Bytes(new
        {
            Snapshot.Title,
            Snapshot.Slug,
            Snapshot.Summary,
            Blocks = ContentBlockMapper.ToDtoList(Snapshot.Blocks),
            Author = string.IsNullOrEmpty(Snapshot.AuthorId) ? Snapshot.Author : Snapshot.AuthorId,
            Category = Snapshot.CategoryId ?? string.Empty,
            Subcategory = Snapshot.SubcategoryId ?? string.Empty,
            Snapshot.Tags,
            Cover = Snapshot.CoverImageId ?? string.Empty,
            CoverUrl = Snapshot.CoverImageUrl ?? string.Empty,
            Snapshot.DocumentIds
        });
        return Convert.ToHexStringLower(SHA256.HashData(json));
    }
}

/// <summary>
/// Guarda versiones alrededor de cada escritura: <see cref="KeepAsync"/> antes, para que nada se sobrescriba sin
/// copia, y <see cref="RecordAsync"/> después, con el contenido nuevo.
/// </summary>
public sealed class ContentHistory(
    IContentVersionRepository versions, ICurrentActor currentActor, TimeProvider clock, ILogger<ContentHistory> logger)
{
    /// <summary>Copia lo que se va a sobrescribir si la última versión no lo tiene ya. Si falla, no se debe guardar.</summary>
    public async Task KeepAsync(ContentState before, CancellationToken ct = default)
    {
        var fingerprint = before.Fingerprint();
        if ((await versions.GetLatestAsync(before.Kind, before.ContentId, ct))?.Fingerprint == fingerprint) return;

        await versions.AppendAsync(ContentVersion.Create(
            before.Kind, before.ContentId, before.Snapshot, fingerprint, before.NeedsReview,
            VersionChange.Anterior, null, string.Empty, before.UpdatedAt), ct);
    }

    /// <summary>Guarda el contenido nuevo si ha cambiado. El cambio ya está hecho: un fallo se anota y no lo deshace.</summary>
    public async Task RecordAsync(ContentState after, VersionChange change, int? restoredFrom = null)
    {
        try
        {
            var fingerprint = after.Fingerprint();
            if ((await versions.GetLatestAsync(after.Kind, after.ContentId))?.Fingerprint == fingerprint) return;

            var actor = await currentActor.GetAsync();
            await versions.AppendAsync(ContentVersion.Create(
                after.Kind, after.ContentId, after.Snapshot, fingerprint, after.NeedsReview,
                change, restoredFrom, actor.Name, clock.GetUtcNow().UtcDateTime));
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "No se pudo guardar la versión de {Kind} {ContentId}.", after.Kind, after.ContentId);
        }
    }

    /// <summary>La aprobación cubre el contenido actual: su versión deja de estar pendiente de revisión.</summary>
    public async Task ApproveAsync(ContentState approved)
    {
        try
        {
            if (await versions.GetLatestAsync(approved.Kind, approved.ContentId) is { NeedsReview: true } latest
                && latest.Fingerprint == approved.Fingerprint())
            {
                await versions.MarkReviewedAsync(approved.Kind, approved.ContentId, latest.Number);
            }
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "No se pudo marcar como revisada la versión de {ContentId}.", approved.ContentId);
        }
    }

    public async Task DeleteAsync(VersionedContent kind, string contentId)
    {
        try
        {
            await versions.DeleteAllAsync(kind, contentId);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "No se pudieron borrar las versiones de {Kind} {ContentId}.", kind, contentId);
        }
    }
}
