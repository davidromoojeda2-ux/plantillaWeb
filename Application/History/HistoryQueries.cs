using Application.Articles;
using Application.Common;
using Application.Interfaces;
using Application.Security;
using Domain.Common;
using Domain.Entities;

namespace Application.History;

/// <param name="Current">Número de la versión que coincide con lo que hay guardado ahora.</param>
public sealed record ContentHistoryView(string Title, int? Current, IReadOnlyList<ContentVersionInfo> Versions);

public sealed record GetContentHistoryQuery(VersionedContent Kind, string ContentId) : IQuery<ContentHistoryView>;

public sealed record FieldChange(string Label, string Before, string After);

/// <param name="ComparedWith">Versión con la que se compara; <c>null</c> si es con el contenido actual o si no hay anterior.</param>
public sealed record VersionComparison(int? ComparedWith, IReadOnlyList<FieldChange> Fields, IReadOnlyList<BlockChange> Blocks);

/// <summary>
/// Qué cambió en una versión respecto a la anterior o, con <paramref name="AgainstCurrent"/>, qué cambiaría al restaurarla.
/// </summary>
public sealed record CompareVersionQuery(VersionedContent Kind, string ContentId, int Number, bool AgainstCurrent)
    : IQuery<VersionComparison>;

/// <summary>Carga el contenido si quien lo pide puede editarlo: el historial enseña textos que pueden no ser públicos.</summary>
public sealed class VersionedContentAccess(
    IArticleRepository articles, IInformativePageRepository pages, ICurrentActor currentActor)
{
    internal sealed record Loaded(ContentState State, Article? Article, InformativePage? Page);

    internal async Task<Result<Loaded>> LoadAsync(VersionedContent kind, string contentId, CancellationToken ct)
    {
        var actor = await currentActor.GetAsync(ct);
        if (kind == VersionedContent.Pagina)
        {
            if (!actor.Can(Permission.PagesManage)) return Error.Forbidden();
            var page = EntityId.IsValid(contentId) ? await pages.GetByIdAsync(contentId) : null;
            return page is null ? Error.NotFound("La página no existe.") : new Loaded(ContentState.Of(page), null, page);
        }

        var article = EntityId.IsValid(contentId) ? await articles.GetByIdAsync(contentId) : null;
        if (article is null) return Error.NotFound("El artículo no existe.");
        return ArticleAccess.CanEdit(actor, article) ? new Loaded(ContentState.Of(article), article, null) : ArticleAccess.EditDenied;
    }
}

internal sealed class GetContentHistoryHandler(VersionedContentAccess access, IContentVersionRepository versions)
    : IQueryHandler<GetContentHistoryQuery, ContentHistoryView>
{
    public async Task<Result<ContentHistoryView>> HandleAsync(GetContentHistoryQuery query, CancellationToken ct = default)
    {
        var loaded = await access.LoadAsync(query.Kind, query.ContentId, ct);
        if (loaded.IsFailure) return loaded.Error!;

        var items = await versions.GetAllAsync(query.Kind, query.ContentId, ct);
        int? current = items.Count > 0 && items[0].Fingerprint == loaded.Value.State.Fingerprint() ? items[0].Number : null;
        return new ContentHistoryView(loaded.Value.State.Snapshot.Title, current, items);
    }
}

internal sealed class CompareVersionHandler(
    VersionedContentAccess access,
    IContentVersionRepository versions,
    IAuthorRepository authors,
    ICategoryRepository categories,
    IImageService images,
    IDocumentService documents) : IQueryHandler<CompareVersionQuery, VersionComparison>
{
    public async Task<Result<VersionComparison>> HandleAsync(CompareVersionQuery query, CancellationToken ct = default)
    {
        var loaded = await access.LoadAsync(query.Kind, query.ContentId, ct);
        if (loaded.IsFailure) return loaded.Error!;

        var version = await versions.GetAsync(query.Kind, query.ContentId, query.Number, ct);
        if (version is null) return Error.NotFound("Esa versión ya no existe.");

        var previous = query.AgainstCurrent
            ? null
            : await versions.GetPreviousAsync(query.Kind, query.ContentId, query.Number, ct);

        // Sin versión anterior se compara consigo misma: se ve el contenido, sin cambios.
        var before = query.AgainstCurrent ? loaded.Value.State.Snapshot : previous?.Snapshot ?? version.Snapshot;
        return new VersionComparison(
            previous?.Number,
            await CompareFieldsAsync(query.Kind, before, version.Snapshot, ct),
            ContentComparison.Compare(before.Blocks, version.Snapshot.Blocks));
    }

    private async Task<List<FieldChange>> CompareFieldsAsync(
        VersionedContent kind, ContentSnapshot before, ContentSnapshot after, CancellationToken ct)
    {
        var changes = new List<FieldChange>();
        void Add(string label, string old, string value)
        {
            if (old != value) changes.Add(new FieldChange(label, old, value));
        }

        Add("Título", before.Title, after.Title);
        Add("Dirección", before.Slug, after.Slug);
        Add(kind == VersionedContent.Pagina ? "Subtítulo" : "Resumen", before.Summary, after.Summary);
        if (kind == VersionedContent.Pagina) return changes;

        if ((before.AuthorId ?? before.Author) != (after.AuthorId ?? after.Author))
            changes.Add(new FieldChange("Autor", await AuthorAsync(before), await AuthorAsync(after)));
        if (before.CategoryId != after.CategoryId)
            changes.Add(new FieldChange("Categoría", await CategoryAsync(before.CategoryId), await CategoryAsync(after.CategoryId)));
        if (before.SubcategoryId != after.SubcategoryId)
            changes.Add(new FieldChange("Subcategoría", await CategoryAsync(before.SubcategoryId), await CategoryAsync(after.SubcategoryId)));
        Add("Etiquetas", string.Join(", ", before.Tags), string.Join(", ", after.Tags));
        if (before.CoverImageId != after.CoverImageId || before.CoverImageUrl != after.CoverImageUrl)
            changes.Add(new FieldChange("Portada", await CoverAsync(before), await CoverAsync(after)));
        if (!before.DocumentIds.SequenceEqual(after.DocumentIds))
            changes.Add(new FieldChange("Documentos", await DocumentsAsync(before), await DocumentsAsync(after)));
        return changes;

        async Task<string> AuthorAsync(ContentSnapshot snapshot) =>
            (snapshot.AuthorId is { } id ? (await authors.GetByIdAsync(id, ct))?.Name : null) ?? snapshot.Author;

        async Task<string> CategoryAsync(string? id) =>
            id is null ? string.Empty : (await categories.GetByIdAsync(id))?.Name ?? "Categoría borrada";

        async Task<string> CoverAsync(ContentSnapshot snapshot)
        {
            if (string.IsNullOrEmpty(snapshot.CoverImageId)) return snapshot.CoverImageUrl ?? string.Empty;
            var found = await images.GetVariantsDictAsync([snapshot.CoverImageId]);
            return found.TryGetValue(snapshot.CoverImageId, out var image) ? image.OriginalFileName : "Imagen borrada";
        }

        async Task<string> DocumentsAsync(ContentSnapshot snapshot)
        {
            if (snapshot.DocumentIds.Count == 0) return string.Empty;
            var found = (await documents.GetByIdsAsync(snapshot.DocumentIds, ct)).ToDictionary(d => d.Id, d => d.DisplayName);
            return string.Join(", ", snapshot.DocumentIds.Select(id => found.GetValueOrDefault(id, "Documento borrado")));
        }
    }
}
