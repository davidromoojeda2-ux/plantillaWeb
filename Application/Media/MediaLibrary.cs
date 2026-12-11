using Application.Common;
using Application.DTOs;
using Application.Interfaces;
using Application.Mappers;
using Application.Security;
using Domain.Common;
using Domain.Content;
using Domain.Entities;

namespace Application.Media;

public enum MediaUsageFilter
{
    Any,
    Used,
    Unused
}

public sealed record ImageLibraryFilter(
    string? Text = null,
    string? Tag = null,
    string? Storage = null,
    MediaUsageFilter Usage = MediaUsageFilter.Any,
    bool MissingAlt = false);

public sealed record DocumentLibraryFilter(
    string? Text = null,
    string? Tag = null,
    string? Storage = null,
    string? Extension = null,
    MediaUsageFilter Usage = MediaUsageFilter.Any,
    bool? IsPublic = null);

/// <summary>Imagen con los contenidos que la usan. <see cref="MissingAlt"/>: su texto alternativo no lo escribió nadie.</summary>
public sealed record ImageLibraryItem(ImageMetadataResponseDto Image, IReadOnlyList<MediaUse> Uses, bool MissingAlt);

public sealed record DocumentLibraryItem(DocumentResponseDto Document, IReadOnlyList<MediaUse> Uses);

/// <summary>Página de la biblioteca. <see cref="Tags"/> son todas las etiquetas que existen, para el filtro.</summary>
public sealed record MediaPage<T>(IReadOnlyList<T> Items, int Total, int Page, int PageSize, IReadOnlyList<string> Tags);

/// <summary>Dónde se usa un medio y en cuántas versiones antiguas del historial aparece.</summary>
public sealed record MediaUsageDetail(IReadOnlyList<MediaUse> Uses, int HistoricalVersions);

[RequiresPermission(Permission.MediaManage)]
public sealed record GetImageLibraryQuery(ImageLibraryFilter Filter, int Page = 1) : IQuery<MediaPage<ImageLibraryItem>>;

[RequiresPermission(Permission.MediaManage)]
public sealed record GetDocumentLibraryQuery(DocumentLibraryFilter Filter, int Page = 1) : IQuery<MediaPage<DocumentLibraryItem>>;

/// <summary>Imágenes para un selector: busca también por el título de lo que las usa. Basta con tener sesión.</summary>
public sealed record SearchImagesQuery(string? Text = null, int Take = 500) : IQuery<IReadOnlyList<ImageLibraryItem>>;

public sealed record SearchDocumentsQuery(string? Text = null, int Take = 500) : IQuery<IReadOnlyList<DocumentLibraryItem>>;

/// <summary>Usos de varios medios con una sola lectura. Basta con tener sesión.</summary>
public sealed record GetMediaUsesQuery(MediaKind Kind, IReadOnlyList<string> Ids) : IQuery<IReadOnlyDictionary<string, IReadOnlyList<MediaUse>>>;

[RequiresPermission(Permission.MediaManage)]
public sealed record GetMediaUsageQuery(MediaKind Kind, string Id) : IQuery<MediaUsageDetail>;

/// <summary>
/// De varios medios que se van a borrar, cuántos aparecen en versiones antiguas del historial. No cuenta los que
/// están en uso: esos no se borran. Se calcula con una sola lectura del historial.
/// </summary>
[RequiresPermission(Permission.MediaManage)]
public sealed record GetMediaInHistoryCountQuery(MediaKind Kind, IReadOnlyList<string> Ids) : IQuery<int>;

internal static class MediaLibraryRules
{
    public const int ImagePageSize = 24;
    public const int DocumentPageSize = 20;

    public static bool Contains(string? value, string text) =>
        value?.Contains(text, StringComparison.OrdinalIgnoreCase) == true;

    public static bool SameStorage(string stored, string wanted) =>
        wanted.Trim().ToLowerInvariant() is "s3" or "r2"
            ? stored.ToLowerInvariant() is "s3" or "r2"
            : string.Equals(stored, wanted.Trim(), StringComparison.OrdinalIgnoreCase);

    public static bool PassesUsage(MediaUsageFilter filter, int uses) =>
        filter == MediaUsageFilter.Any || (filter == MediaUsageFilter.Used) == (uses > 0);

    /// <summary>Su texto alternativo no lo escribió nadie: está vacío o es el nombre actual o el de subida.</summary>
    public static bool MissesAlt(ImageMetadata image) =>
        ImageAlt.IsAutomatic(image.Alt, ImageAlt.Names(image.OriginalFileName, image.Variants.Select(v => v.Key)));

    public static string? NormalTag(string? tag) =>
        string.IsNullOrWhiteSpace(tag) ? null : tag.Trim().ToLowerInvariant();

    public static MediaPage<T> Slice<T>(List<T> filtered, int page, int pageSize, IReadOnlyList<string> tags)
    {
        page = Math.Max(1, page);
        return new MediaPage<T>([.. filtered.Skip((page - 1) * pageSize).Take(pageSize)], filtered.Count, page, pageSize, tags);
    }

    public static async Task<MediaUsageIndex> LoadIndexAsync(IMediaUsageSource source, CancellationToken ct) =>
        MediaUsageIndex.Build(await source.LoadAsync(ct));
}

internal sealed class GetImageLibraryHandler(IImageMetadataRepository images, IMediaUsageSource usage)
    : IQueryHandler<GetImageLibraryQuery, MediaPage<ImageLibraryItem>>
{
    public async Task<Result<MediaPage<ImageLibraryItem>>> HandleAsync(GetImageLibraryQuery query, CancellationToken ct = default)
    {
        var all = await images.ListAsync(ct);
        var index = await MediaLibraryRules.LoadIndexAsync(usage, ct);
        var (filter, tag) = (query.Filter, MediaLibraryRules.NormalTag(query.Filter.Tag));
        var text = filter.Text?.Trim();

        var matches = all
            .Where(i => string.IsNullOrEmpty(text)
                || MediaLibraryRules.Contains(i.OriginalFileName, text) || MediaLibraryRules.Contains(i.Alt, text)
                || i.Tags.Any(t => MediaLibraryRules.Contains(t, text)))
            .Where(i => tag is null || i.Tags.Contains(tag))
            .Where(i => string.IsNullOrWhiteSpace(filter.Storage) || MediaLibraryRules.SameStorage(i.Storage, filter.Storage))
            .Where(i => !filter.MissingAlt || MediaLibraryRules.MissesAlt(i))
            .Select(i => (Image: i, Uses: index.ForImage(i)))
            .Where(x => MediaLibraryRules.PassesUsage(filter.Usage, x.Uses.Count))
            .Select(x => new ImageLibraryItem(ImageMapper.ToDto(x.Image), x.Uses, MediaLibraryRules.MissesAlt(x.Image)))
            .ToList();

        var tags = all.SelectMany(i => i.Tags).Distinct().Order().ToList();
        return MediaLibraryRules.Slice(matches, query.Page, MediaLibraryRules.ImagePageSize, tags);
    }
}

internal sealed class GetDocumentLibraryHandler(IDocumentRepository documents, IMediaUsageSource usage)
    : IQueryHandler<GetDocumentLibraryQuery, MediaPage<DocumentLibraryItem>>
{
    public async Task<Result<MediaPage<DocumentLibraryItem>>> HandleAsync(GetDocumentLibraryQuery query, CancellationToken ct = default)
    {
        var all = await documents.ListAsync(ct);
        var index = await MediaLibraryRules.LoadIndexAsync(usage, ct);
        var (filter, tag) = (query.Filter, MediaLibraryRules.NormalTag(query.Filter.Tag));
        var text = filter.Text?.Trim();
        var extension = string.IsNullOrWhiteSpace(filter.Extension) ? null : filter.Extension.Trim().TrimStart('.').ToLowerInvariant();

        var matches = all
            .Where(d => string.IsNullOrEmpty(text)
                || MediaLibraryRules.Contains(d.DisplayName, text) || MediaLibraryRules.Contains(d.OriginalFileName, text)
                || MediaLibraryRules.Contains(d.Description, text) || d.Tags.Any(t => MediaLibraryRules.Contains(t, text)))
            .Where(d => tag is null || d.Tags.Contains(tag))
            .Where(d => string.IsNullOrWhiteSpace(filter.Storage) || MediaLibraryRules.SameStorage(d.Storage, filter.Storage))
            .Where(d => extension is null || d.Extension.TrimStart('.').Equals(extension, StringComparison.OrdinalIgnoreCase))
            .Where(d => filter.IsPublic is null || d.IsPublic == filter.IsPublic)
            .Select(d => (Document: d, Uses: index.ForDocument(d.Id)))
            .Where(x => MediaLibraryRules.PassesUsage(filter.Usage, x.Uses.Count))
            .Select(x => new DocumentLibraryItem(DocumentMapper.ToDto(x.Document), x.Uses))
            .ToList();

        var tags = all.SelectMany(d => d.Tags).Distinct().Order().ToList();
        return MediaLibraryRules.Slice(matches, query.Page, MediaLibraryRules.DocumentPageSize, tags);
    }
}

internal sealed class SearchImagesHandler(IImageMetadataRepository images, IMediaUsageSource usage)
    : IQueryHandler<SearchImagesQuery, IReadOnlyList<ImageLibraryItem>>
{
    public async Task<Result<IReadOnlyList<ImageLibraryItem>>> HandleAsync(SearchImagesQuery query, CancellationToken ct = default)
    {
        var index = await MediaLibraryRules.LoadIndexAsync(usage, ct);
        var text = query.Text?.Trim();

        return (await images.ListAsync(ct))
            .Select(i => (Image: i, Uses: index.ForImage(i)))
            .Where(x => string.IsNullOrEmpty(text)
                || MediaLibraryRules.Contains(x.Image.OriginalFileName, text) || MediaLibraryRules.Contains(x.Image.Alt, text)
                || x.Image.Tags.Any(t => MediaLibraryRules.Contains(t, text))
                || x.Uses.Any(u => MediaLibraryRules.Contains(u.Title, text)))
            .Take(Math.Clamp(query.Take, 1, 500))
            .Select(x => new ImageLibraryItem(ImageMapper.ToDto(x.Image), x.Uses, MediaLibraryRules.MissesAlt(x.Image)))
            .ToList();
    }
}

internal sealed class SearchDocumentsHandler(IDocumentRepository documents, IMediaUsageSource usage)
    : IQueryHandler<SearchDocumentsQuery, IReadOnlyList<DocumentLibraryItem>>
{
    public async Task<Result<IReadOnlyList<DocumentLibraryItem>>> HandleAsync(SearchDocumentsQuery query, CancellationToken ct = default)
    {
        var index = await MediaLibraryRules.LoadIndexAsync(usage, ct);
        var text = query.Text?.Trim();

        return (await documents.ListAsync(ct))
            .Select(d => (Document: d, Uses: index.ForDocument(d.Id)))
            .Where(x => string.IsNullOrEmpty(text)
                || MediaLibraryRules.Contains(x.Document.DisplayName, text) || MediaLibraryRules.Contains(x.Document.OriginalFileName, text)
                || MediaLibraryRules.Contains(x.Document.Description, text) || x.Document.Tags.Any(t => MediaLibraryRules.Contains(t, text))
                || x.Uses.Any(u => MediaLibraryRules.Contains(u.Title, text)))
            .Take(Math.Clamp(query.Take, 1, 500))
            .Select(x => new DocumentLibraryItem(DocumentMapper.ToDto(x.Document), x.Uses))
            .ToList();
    }
}

internal sealed class GetMediaUsesHandler(IImageMetadataRepository images, IMediaUsageSource usage)
    : IQueryHandler<GetMediaUsesQuery, IReadOnlyDictionary<string, IReadOnlyList<MediaUse>>>
{
    public async Task<Result<IReadOnlyDictionary<string, IReadOnlyList<MediaUse>>>> HandleAsync(GetMediaUsesQuery query, CancellationToken ct = default)
    {
        var ids = query.Ids.Where(EntityId.IsValid).Distinct().ToList();
        var result = new Dictionary<string, IReadOnlyList<MediaUse>>();
        if (ids.Count == 0) return result;

        var index = await MediaLibraryRules.LoadIndexAsync(usage, ct);
        if (query.Kind == MediaKind.Document)
        {
            foreach (var id in ids) result[id] = index.ForDocument(id);
            return result;
        }

        foreach (var image in await images.GetByIdsAsync(ids))
            result[image.Id] = index.ForImage(image);
        return result;
    }
}

internal sealed class GetMediaUsageHandler(IImageMetadataRepository images, IDocumentRepository documents, IMediaUsageSource usage)
    : IQueryHandler<GetMediaUsageQuery, MediaUsageDetail>
{
    public async Task<Result<MediaUsageDetail>> HandleAsync(GetMediaUsageQuery query, CancellationToken ct = default)
    {
        MediaTarget? target = null;
        if (EntityId.IsValid(query.Id))
        {
            target = query.Kind == MediaKind.Image
                ? await images.GetByIdAsync(query.Id) is { } image ? MediaTarget.For(image) : null
                : await documents.GetByIdAsync(query.Id) is { } document ? MediaTarget.For(document) : null;
        }

        if (target is null) return Error.NotFound("El medio no existe.");

        var index = await MediaLibraryRules.LoadIndexAsync(usage, ct);
        var uses = index.For(target);

        // Un medio en uso no se puede borrar: su historial no decide nada y leerlo es caro.
        if (uses.Count > 0) return new MediaUsageDetail(uses, 0);

        var versions = await usage.CountVersionsAsync([target], ct);
        return new MediaUsageDetail(uses, versions.GetValueOrDefault(target.Id));
    }
}

internal sealed class GetMediaInHistoryCountHandler(IImageMetadataRepository images, IDocumentRepository documents, IMediaUsageSource usage)
    : IQueryHandler<GetMediaInHistoryCountQuery, int>
{
    public async Task<Result<int>> HandleAsync(GetMediaInHistoryCountQuery query, CancellationToken ct = default)
    {
        var ids = query.Ids.Where(EntityId.IsValid).Distinct().ToList();
        if (ids.Count == 0) return 0;

        var targets = query.Kind == MediaKind.Image
            ? (await images.GetByIdsAsync(ids)).Select(MediaTarget.For).ToList()
            : (await documents.GetByIdsAsync(ids)).Select(MediaTarget.For).ToList();
        if (targets.Count == 0) return 0;

        var index = await MediaLibraryRules.LoadIndexAsync(usage, ct);
        var deletable = targets.Where(t => index.For(t).Count == 0).ToList();
        if (deletable.Count == 0) return 0;

        var versions = await usage.CountVersionsAsync(deletable, ct);
        return deletable.Count(t => versions.GetValueOrDefault(t.Id) > 0);
    }
}
