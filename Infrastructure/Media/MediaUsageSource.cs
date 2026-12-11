using Application.Media;
using Infrastructure.Persistence;
using MongoDB.Driver;

namespace Infrastructure.Media;

/// <summary>
/// Lee de MongoDB solo los campos que pueden mencionar un medio. No devuelve entidades completas:
/// el texto de búsqueda, los datos del autor, las visitas, etc. se quedan en la base.
/// </summary>
public sealed class MediaUsageSource(MongoDbContext context) : IMediaUsageSource
{
    public async Task<MediaUsageData> LoadAsync(CancellationToken ct = default)
    {
        var articles = await context.Articles.Find(_ => true)
            .Project(a => new { a.Id, a.Title, a.Status, a.CoverImageId, a.CoverImageUrl, a.DocumentIds, a.Blocks })
            .ToListAsync(ct);
        var pages = await context.Pages.Find(_ => true)
            .Project(p => new { p.Id, p.Title, p.Blocks })
            .ToListAsync(ct);
        var authors = await context.Authors.Find(_ => true)
            .Project(a => new { a.Id, a.Name, a.PhotoUrl, a.ProfileUrls })
            .ToListAsync(ct);
        var redirects = await context.Redirects.Find(_ => true)
            .Project(r => new { r.Id, r.FromPath, r.ToPath })
            .ToListAsync(ct);

        return new MediaUsageData(
            [.. articles.Select(a => new ArticleUsageRow(
                a.Id, a.Title, a.Status.ToString(), a.CoverImageId, a.CoverImageUrl, a.DocumentIds ?? [], a.Blocks ?? []))],
            [.. pages.Select(p => new PageUsageRow(p.Id, p.Title, p.Blocks ?? []))],
            [.. authors.Select(a => new AuthorUsageRow(a.Id, a.Name, a.PhotoUrl, a.ProfileUrls ?? []))],
            [.. redirects.Select(r => new RedirectUsageRow(r.Id, r.FromPath, r.ToPath))]);
    }

    public async Task<IReadOnlyDictionary<string, int>> CountVersionsAsync(
        IReadOnlyCollection<MediaTarget> targets, CancellationToken ct = default)
    {
        var counts = targets.ToDictionary(t => t.Id, _ => 0);
        if (targets.Count == 0) return counts;

        var versions = await context.ContentVersions.Find(_ => true)
            .Project(v => new
            {
                v.Snapshot.CoverImageId, v.Snapshot.CoverImageUrl, v.Snapshot.ImageIds, v.Snapshot.DocumentIds, v.Snapshot.Blocks
            })
            .ToListAsync(ct);

        foreach (var version in versions)
        {
            var references = MediaReferences.FromCover(version.CoverImageId, version.CoverImageUrl)
                .Concat(MediaReferences.FromBlocks(version.Blocks))
                .Concat((version.ImageIds ?? []).Select(id => new MediaReference(MediaKind.Image, MediaPlace.Portada, id.ToLowerInvariant())))
                .Concat((version.DocumentIds ?? []).Select(id => new MediaReference(MediaKind.Document, MediaPlace.Adjunto, id.ToLowerInvariant())))
                .ToList();

            foreach (var target in targets.Where(t => references.Any(t.Matches)))
                counts[target.Id]++;
        }

        return counts;
    }
}
