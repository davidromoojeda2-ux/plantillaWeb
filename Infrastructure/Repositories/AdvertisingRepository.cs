using Application.Interfaces;
using Domain.Entities;
using Infrastructure.Persistence;
using MongoDB.Driver;

namespace Infrastructure.Repositories;

public sealed class AdvertisingRepository(MongoDbContext context) : IAdvertisingRepository
{
    private IFindFluent<AdvertisingVersion, AdvertisingVersion> Newest =>
        context.Advertising.Find(_ => true).SortByDescending(v => v.Number);

    public async Task<AdvertisingVersion?> GetLatestAsync(CancellationToken ct = default) =>
        await Newest.FirstOrDefaultAsync(ct);

    public Task<List<AdvertisingVersion>> GetAllAsync(CancellationToken ct = default) =>
        Newest.ToListAsync(ct);

    public async Task<bool> TryAppendAsync(AdvertisingVersion version, CancellationToken ct = default)
    {
        try
        {
            await context.Advertising.InsertOneAsync(version, cancellationToken: ct);
        }
        catch (MongoWriteException ex) when (ex.WriteError.Category == ServerErrorCategory.DuplicateKey)
        {
            return false;
        }

        await context.Advertising.DeleteManyAsync(v => v.Number <= version.Number - AdvertisingVersion.MaxVersions, ct);
        return true;
    }
}
