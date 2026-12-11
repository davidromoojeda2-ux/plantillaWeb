using Application.Common;
using Application.DTOs;
using Application.Interfaces;
using Application.Mappers;
using Application.Realtime;
using Application.Security;
using Application.Services;
using Domain.Common;
using Domain.Content;
using Domain.Entities;
using Domain.ValueObjects;
using Microsoft.Extensions.Logging;

namespace Application.Media;

/// <summary>Edita nombre, texto alternativo, etiquetas y punto focal de una imagen. El texto alternativo lo escribe una persona.</summary>
[RequiresPermission(Permission.MediaManage)]
public sealed record UpdateImageDetailsCommand(
    string Id, string FileName, string Alt, IReadOnlyList<string> Tags, FocalPoint? Focal) : ICommand<ImageMetadataResponseDto>;

/// <summary>Edita los datos de un documento. Sin <paramref name="Tags"/> se conservan las que tiene.</summary>
[RequiresPermission(Permission.MediaManage)]
public sealed record UpdateDocumentDetailsCommand(
    string Id, string DisplayName, string? Description, bool IsPublic, IReadOnlyList<string>? Tags = null) : ICommand<DocumentResponseDto>;

/// <summary>Añade y quita etiquetas en varios medios a la vez. Devuelve cuántos cambiaron.</summary>
[RequiresPermission(Permission.MediaManage)]
public sealed record TagMediaCommand(
    MediaKind Kind, IReadOnlyList<string> Ids, IReadOnlyList<string> Add, IReadOnlyList<string> Remove) : ICommand<int>;

public enum MediaDeleteStatus
{
    Deleted,
    InUse,
    NotFound
}

/// <summary>Resultado del borrado de un medio. Si está en uso, <see cref="Uses"/> dice dónde.</summary>
public sealed record MediaDeleteResult(string Id, string Name, MediaDeleteStatus Status, IReadOnlyList<MediaUse> Uses)
{
    public bool Deleted => Status == MediaDeleteStatus.Deleted;
}

/// <summary>
/// Borra medios que nadie usa. Comprueba el uso con el índice del lote, que se relee cada pocos borrados; los que
/// están en uso o no existen se devuelven con su motivo y el resto se borra.
/// </summary>
[RequiresPermission(Permission.MediaManage)]
public sealed record DeleteMediaCommand(MediaKind Kind, IReadOnlyList<string> Ids) : ICommand<IReadOnlyList<MediaDeleteResult>>;

internal sealed class UpdateImageDetailsHandler(
    IImageMetadataRepository images, IAuditTrail audit, TimeProvider clock, ICmsChangePublisher? changes = null)
    : ICommandHandler<UpdateImageDetailsCommand, ImageMetadataResponseDto>
{
    private const int MaxFileName = 200;

    public async Task<Result<ImageMetadataResponseDto>> HandleAsync(UpdateImageDetailsCommand command, CancellationToken ct = default)
    {
        if (!EntityId.IsValid(command.Id) || await images.GetByIdAsync(command.Id) is not { } image)
            return Error.NotFound("La imagen no existe.");

        var fileName = (command.FileName ?? string.Empty).Trim();
        if (fileName.Length == 0)
            return Error.Validation("El nombre de la imagen es obligatorio.", nameof(command.FileName));
        if (fileName.Length > MaxFileName)
            return Error.Validation($"El nombre admite hasta {MaxFileName} caracteres.", nameof(command.FileName));
        if (!Path.HasExtension(fileName) && Path.HasExtension(image.OriginalFileName))
            fileName += Path.GetExtension(image.OriginalFileName);

        var alt = (command.Alt ?? string.Empty).Trim();
        if (ImageAlt.IsAutomatic(alt, ImageAlt.Names(fileName, image.Variants.Select(v => v.Key)).Append(image.OriginalFileName)))
            return Error.Validation("Describe la imagen con tus palabras: el texto alternativo no puede estar vacío ni ser el nombre del archivo.", nameof(command.Alt));
        if (alt.Length > ImageAlt.MaxLength)
            return Error.Validation($"El texto alternativo admite hasta {ImageAlt.MaxLength} caracteres.", nameof(command.Alt));

        var tags = MediaTags.Normalize(command.Tags);
        var focal = command.Focal is null ? null : FocalPoint.Create(command.Focal.X, command.Focal.Y);

        if (!fileName.Equals(image.OriginalFileName, StringComparison.OrdinalIgnoreCase) && await images.ExistsByNameAsync(fileName, ct))
            return Error.Conflict($"Ya existe una imagen con el nombre «{fileName}». Elige otro.", nameof(command.FileName));

        await images.UpdateDetailsAsync(image.Id, fileName, alt, tags, focal, clock.GetUtcNow().UtcDateTime, ct);
        changes?.Publish(CmsModule.Media, image.Id, CmsChangeOperation.Updated);
        await audit.RecordAsync(AuditAction.ImageEdited, image.Id, fileName, ct);

        return ImageMapper.ToDto(await images.GetByIdAsync(image.Id) ?? image);
    }
}

internal sealed class UpdateDocumentDetailsHandler(
    IDocumentRepository documents, IAuditTrail audit, TimeProvider clock, ICmsChangePublisher? changes = null)
    : ICommandHandler<UpdateDocumentDetailsCommand, DocumentResponseDto>
{
    private const int MaxDescription = 1000;

    public async Task<Result<DocumentResponseDto>> HandleAsync(UpdateDocumentDetailsCommand command, CancellationToken ct = default)
    {
        if (!EntityId.IsValid(command.Id) || await documents.GetByIdAsync(command.Id) is not { } document)
            return Error.NotFound("El documento no existe.");

        // Se comprueba antes de sanear: SanitizeDisplayName sustituye un nombre vacío por el del archivo.
        if (string.IsNullOrWhiteSpace(command.DisplayName))
            return Error.Validation("El nombre visible es obligatorio.", nameof(command.DisplayName));

        var name = DocumentValidator.SanitizeDisplayName(command.DisplayName, document.OriginalFileName);
        if (string.IsNullOrWhiteSpace(name))
            return Error.Validation("El nombre visible es obligatorio.", nameof(command.DisplayName));

        var description = string.IsNullOrWhiteSpace(command.Description) ? null : command.Description.Trim();
        if (description?.Length > MaxDescription)
            return Error.Validation($"La descripción no puede superar los {MaxDescription} caracteres.", nameof(command.Description));

        var tags = command.Tags is null ? null : MediaTags.Normalize(command.Tags);
        var visibilityChanged = document.IsPublic != command.IsPublic;

        await documents.UpdateDetailsAsync(document.Id, name, description, command.IsPublic, tags, clock.GetUtcNow().UtcDateTime, ct);
        changes?.Publish(CmsModule.Media, document.Id, CmsChangeOperation.Updated);
        await audit.RecordAsync(
            AuditAction.DocumentEdited, document.Id,
            visibilityChanged ? $"{name}: ahora es {(command.IsPublic ? "público" : "privado")}" : name, ct);

        return DocumentMapper.ToDto(await documents.GetByIdAsync(document.Id) ?? document);
    }
}

internal sealed class TagMediaHandler(
    IImageMetadataRepository images, IDocumentRepository documents, IAuditTrail audit, TimeProvider clock,
    ICmsChangePublisher? changes = null)
    : ICommandHandler<TagMediaCommand, int>
{
    public async Task<Result<int>> HandleAsync(TagMediaCommand command, CancellationToken ct = default)
    {
        var add = MediaTags.Normalize(command.Add);
        var remove = MediaTags.Normalize(command.Remove);
        if (add.Count == 0 && remove.Count == 0)
            return Error.Validation("Indica qué etiquetas añadir o quitar.", nameof(command.Add));

        var ids = command.Ids.Where(EntityId.IsValid).Distinct().ToList();
        var targets = command.Kind == MediaKind.Image
            ? (await images.GetByIdsAsync(ids)).Select(i => (i.Id, i.Tags)).ToList()
            : (await documents.GetByIdsAsync(ids)).Select(d => (d.Id, d.Tags)).ToList();

        // Se calcula todo antes de guardar: un medio que pasara de 20 etiquetas no deja el lote a medias.
        var changed = new List<(string Id, List<string> Tags)>();
        foreach (var (id, current) in targets)
        {
            var next = MediaTags.Normalize(current.Where(t => !remove.Contains(t)).Concat(add));
            if (!next.SequenceEqual(current)) changed.Add((id, next));
        }

        var now = clock.GetUtcNow().UtcDateTime;
        foreach (var (id, tags) in changed)
        {
            if (command.Kind == MediaKind.Image) await images.UpdateTagsAsync(id, tags, now, ct);
            else await documents.UpdateTagsAsync(id, tags, now, ct);
        }

        if (changed.Count > 0)
        {
            changes?.Publish(CmsModule.Media, null, CmsChangeOperation.Updated);
            await audit.RecordAsync(AuditAction.MediaTagged, null, Summary(command.Kind, changed.Count, add, remove), ct);
        }

        return changed.Count;
    }

    private static string Summary(MediaKind kind, int count, List<string> add, List<string> remove)
    {
        var what = kind == MediaKind.Image ? "imágenes" : "documentos";
        var parts = add.Select(t => $"+{t}").Concat(remove.Select(t => $"-{t}"));
        return $"{count} {what}: {string.Join(" ", parts)}";
    }
}

internal sealed class DeleteMediaHandler(
    IImageMetadataRepository images,
    IDocumentRepository documents,
    IArticleRepository articles,
    IMediaUsageSource usage,
    IImageService imageFiles,
    IDocumentService documentFiles,
    IAuditTrail audit,
    ILogger<DeleteMediaHandler> logger,
    ICmsChangePublisher? changes = null)
    : ICommandHandler<DeleteMediaCommand, IReadOnlyList<MediaDeleteResult>>
{
    public async Task<Result<IReadOnlyList<MediaDeleteResult>>> HandleAsync(DeleteMediaCommand command, CancellationToken ct = default)
    {
        var results = new List<MediaDeleteResult>();
        var view = new UsageView(usage, ct);
        foreach (var id in command.Ids.Distinct())
        {
            results.Add(command.Kind == MediaKind.Image ? await DeleteImageAsync(id, view, ct) : await DeleteDocumentAsync(id, view, ct));
        }

        if (results.Any(r => r.Deleted))
            changes?.Publish(CmsModule.Media, null, CmsChangeOperation.Deleted);

        return results;
    }

    private async Task<MediaDeleteResult> DeleteImageAsync(string id, UsageView view, CancellationToken ct)
    {
        if (!EntityId.IsValid(id) || await images.GetByIdAsync(id) is not { } image)
            return new MediaDeleteResult(id, id, MediaDeleteStatus.NotFound, []);

        var uses = (await view.CurrentAsync()).ForImage(image);
        if (uses.Count > 0)
            return new MediaDeleteResult(image.Id, image.OriginalFileName, MediaDeleteStatus.InUse, uses);

        await articles.RemoveImageReferenceAsync(image.Id, ct);
        await images.DeleteAsync(image.Id);
        view.Deleted();
        await TryDeleteFilesAsync(image.Id, () => imageFiles.DeleteFilesAsync(image, ct));
        await audit.RecordAsync(AuditAction.ImageDeleted, image.Id, image.OriginalFileName, ct);
        return new MediaDeleteResult(image.Id, image.OriginalFileName, MediaDeleteStatus.Deleted, []);
    }

    private async Task<MediaDeleteResult> DeleteDocumentAsync(string id, UsageView view, CancellationToken ct)
    {
        if (!EntityId.IsValid(id) || await documents.GetByIdAsync(id) is not { } document)
            return new MediaDeleteResult(id, id, MediaDeleteStatus.NotFound, []);

        var uses = (await view.CurrentAsync()).ForDocument(document.Id);
        if (uses.Count > 0)
            return new MediaDeleteResult(document.Id, document.DisplayName, MediaDeleteStatus.InUse, uses);

        await articles.RemoveDocumentReferenceAsync(document.Id, ct);
        await documents.DeleteAsync(document.Id);
        view.Deleted();
        await TryDeleteFilesAsync(document.Id, () => documentFiles.DeleteFileAsync(document, ct));
        await audit.RecordAsync(AuditAction.DocumentDeleted, document.Id, document.DisplayName, ct);
        return new MediaDeleteResult(document.Id, document.DisplayName, MediaDeleteStatus.Deleted, []);
    }

    /// <summary>
    /// Índice de uso de un lote. Leer todos los contenidos por cada elemento es carísimo, así que se lee una vez
    /// y se vuelve a leer antes de borrar cada <see cref="RecheckEvery"/> elementos. Entre dos lecturas queda una
    /// ventana de carrera: si alguien enlaza un medio justo en esos segundos, puede borrarse todavía. Antes la ventana
    /// era la de un solo elemento; ahora es la de unos pocos borrados.
    /// </summary>
    private sealed class UsageView(IMediaUsageSource source, CancellationToken ct)
    {
        private const int RecheckEvery = 5;
        private MediaUsageIndex? _index;
        private int _deletedSinceLoad;

        public async Task<MediaUsageIndex> CurrentAsync()
        {
            if (_index is null || _deletedSinceLoad >= RecheckEvery)
            {
                _index = await MediaLibraryRules.LoadIndexAsync(source, ct);
                _deletedSinceLoad = 0;
            }

            return _index;
        }

        public void Deleted() => _deletedSinceLoad++;
    }

    /// <summary>Los metadatos ya no existen: un archivo que no se borra queda en el log, no rompe el resultado.</summary>
    private async Task TryDeleteFilesAsync(string id, Func<Task> delete)
    {
        try
        {
            await delete();
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "No se pudieron borrar los archivos del medio {MediaId}; quedan huérfanos en el almacenamiento.", id);
        }
    }
}
