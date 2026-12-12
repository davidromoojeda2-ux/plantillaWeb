using System.Linq.Expressions;
using Application.Interfaces;
using Domain.Entities;
using Infrastructure.Persistence;
using MongoDB.Driver;

namespace Infrastructure.Repositories;

public sealed class ContentVersionRepository(MongoDbContext context) : IContentVersionRepository
{
    private const int MaxAttempts = 5;

    private static readonly Expression<Func<ContentVersion, ContentVersionInfo>> ToInfo = v =>
        new ContentVersionInfo(v.Number, v.At, v.ActorName, v.Change, v.RestoredFrom, v.NeedsReview, v.Fingerprint);

    private IFindFluent<ContentVersion, ContentVersion> Newest(VersionedContent kind, string contentId) =>
        context.ContentVersions.Find(v => v.Kind == kind && v.ContentId == contentId).SortByDescending(v => v.Number);

    public async Task<ContentVersionInfo?> GetLatestAsync(VersionedContent kind, string contentId, CancellationToken ct = default) =>
        await Newest(kind, contentId).Project(ToInfo).FirstOrDefaultAsync(ct);

    public Task<List<ContentVersionInfo>> GetAllAsync(VersionedContent kind, string contentId, CancellationToken ct = default) =>
        Newest(kind, contentId).Project(ToInfo).ToListAsync(ct);

    public async Task<ContentVersion?> GetAsync(VersionedContent kind, string contentId, int number, CancellationToken ct = default) =>
        await context.ContentVersions
            .Find(v => v.Kind == kind && v.ContentId == contentId && v.Number == number)
            .FirstOrDefaultAsync(ct);

    public async Task<ContentVersion?> GetPreviousAsync(VersionedContent kind, string contentId, int number, CancellationToken ct = default) =>
        await context.ContentVersions
            .Find(v => v.Kind == kind && v.ContentId == contentId && v.Number < number)
            .SortByDescending(v => v.Number)
            .FirstOrDefaultAsync(ct);

    public async Task AppendAsync(ContentVersion version, CancellationToken ct = default)
    {
        for (var attempt = 1; ; attempt++)
        {
            version.AssignNumber(((await GetLatestAsync(version.Kind, version.ContentId, ct))?.Number ?? 0) + 1);
            try
            {
                await context.ContentVersions.InsertOneAsync(version, cancellationToken: ct);
                break;
            }
            catch (MongoWriteException ex) when (ex.WriteError.Category == ServerErrorCategory.DuplicateKey && attempt < MaxAttempts)
            {
                // Otro guardado se llevó ese número: se pide el siguiente.
            }
        }

        var oldest = version.Number - ContentVersion.MaxPerContent;
        if (oldest > 0)
        {
            await context.ContentVersions.DeleteManyAsync(
                v => v.Kind == version.Kind && v.ContentId == version.ContentId && v.Number <= oldest, ct);
        }
    }

    public Task MarkReviewedAsync(VersionedContent kind, string contentId, int number, CancellationToken ct = default) =>
        context.ContentVersions.UpdateOneAsync(
            v => v.Kind == kind && v.ContentId == contentId && v.Number == number,
            Builders<ContentVersion>.Update.Set(v => v.NeedsReview, false), cancellationToken: ct);

    public Task DeleteAllAsync(VersionedContent kind, string contentId, CancellationToken ct = default) =>
        context.ContentVersions.DeleteManyAsync(v => v.Kind == kind && v.ContentId == contentId, ct);
}
