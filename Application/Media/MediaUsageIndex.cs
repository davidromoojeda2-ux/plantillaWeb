using Domain.ContentBlocks;
using Domain.Entities;

namespace Application.Media;

public sealed record ArticleUsageRow(
    string Id, string Title, string Status, string? CoverImageId, string? CoverImageUrl,
    IReadOnlyList<string> DocumentIds, IReadOnlyList<ContentBlock> Blocks);

public sealed record PageUsageRow(string Id, string Title, IReadOnlyList<ContentBlock> Blocks);

public sealed record AuthorUsageRow(string Id, string Name, string? PhotoUrl, IReadOnlyList<string> ProfileUrls);

public sealed record RedirectUsageRow(string Id, string FromPath, string ToPath);

/// <summary>Todo lo que puede mencionar un medio. <c>Article.ImageIds</c> no va: se deriva del cuerpo y puede quedar atrasado.</summary>
public sealed record MediaUsageData(
    IReadOnlyList<ArticleUsageRow> Articles,
    IReadOnlyList<PageUsageRow> Pages,
    IReadOnlyList<AuthorUsageRow> Authors,
    IReadOnlyList<RedirectUsageRow> Redirects);

/// <summary>Puerto de lectura del uso de los medios. Lo implementa Infrastructure con proyecciones.</summary>
public interface IMediaUsageSource
{
    Task<MediaUsageData> LoadAsync(CancellationToken ct = default);

    /// <summary>Versiones del historial que mencionan cada medio, por id. Es el uso histórico: se cuenta aparte.</summary>
    Task<IReadOnlyDictionary<string, int>> CountVersionsAsync(IReadOnlyCollection<MediaTarget> targets, CancellationToken ct = default);
}

/// <summary>
/// Dónde se usa cada medio, calculado una vez con todos los contenidos. Las direcciones se comparan por la
/// clave de la variante, no por el texto, así que vale cualquier forma de escribirlas.
/// </summary>
public sealed class MediaUsageIndex
{
    private readonly List<(MediaReference Reference, MediaUse Use)> _entries = [];

    private MediaUsageIndex()
    {
    }

    public static MediaUsageIndex Build(MediaUsageData data)
    {
        var index = new MediaUsageIndex();

        foreach (var article in data.Articles)
        {
            Add(index, MediaOwner.Articulo, article.Id, article.Title, article.Status, MediaReferences.FromCover(article.CoverImageId, article.CoverImageUrl));
            Add(index, MediaOwner.Articulo, article.Id, article.Title, article.Status, article.DocumentIds
                .Where(id => !string.IsNullOrWhiteSpace(id))
                .Select(id => new MediaReference(MediaKind.Document, MediaPlace.Adjunto, id.Trim().ToLowerInvariant())));
            Add(index, MediaOwner.Articulo, article.Id, article.Title, article.Status, MediaReferences.FromBlocks(article.Blocks));
        }

        foreach (var page in data.Pages)
            Add(index, MediaOwner.Pagina, page.Id, page.Title, null, MediaReferences.FromBlocks(page.Blocks));

        foreach (var author in data.Authors)
        {
            Add(index, MediaOwner.Autor, author.Id, author.Name, null, MediaReferences.FromUrl(author.PhotoUrl, MediaPlace.Foto));
            Add(index, MediaOwner.Autor, author.Id, author.Name, null, author.ProfileUrls.SelectMany(url => MediaReferences.FromUrl(url, MediaPlace.Enlace)));
        }

        foreach (var redirect in data.Redirects)
            Add(index, MediaOwner.Redireccion, redirect.Id, redirect.FromPath, null, MediaReferences.FromUrl(redirect.ToPath, MediaPlace.Enlace));

        return index;
    }

    public IReadOnlyList<MediaUse> ForImage(ImageMetadata image) => For(MediaTarget.For(image));

    public IReadOnlyList<MediaUse> ForDocument(string id) => For(new MediaTarget(MediaKind.Document, id));

    public IReadOnlyList<MediaUse> For(MediaTarget target) =>
        _entries.Where(e => target.Matches(e.Reference)).Select(e => e.Use).Distinct().ToList();

    private static void Add(
        MediaUsageIndex index, MediaOwner owner, string ownerId, string title, string? status, IEnumerable<MediaReference> references)
    {
        foreach (var reference in references)
            index._entries.Add((reference, new MediaUse(owner, ownerId, title, status, reference.Place)));
    }
}
