using Application.Interfaces;
using Domain.Entities;
using Infrastructure.Persistence;
using MongoDB.Driver;

namespace Infrastructure.Repositories;

public sealed class ApiKeyRepository(MongoDbContext context) : IApiKeyRepository
{
    public Task InsertAsync(ApiKey key, CancellationToken ct = default) =>
        context.ApiKeys.InsertOneAsync(key, cancellationToken: ct);

    public async Task<ApiKey?> GetByIdAsync(string id, CancellationToken ct = default) =>
        await context.ApiKeys.Find(k => k.Id == id).FirstOrDefaultAsync(ct);

    public async Task<ApiKey?> GetByHashAsync(string hash, CancellationToken ct = default) =>
        await context.ApiKeys.Find(k => k.Hash == hash).FirstOrDefaultAsync(ct);

    public Task<List<ApiKey>> GetAllAsync(CancellationToken ct = default) =>
        context.ApiKeys.Find(_ => true).SortByDescending(k => k.CreatedAt).ToListAsync(ct);

    public Task SaveRevocationAsync(ApiKey key, CancellationToken ct = default) =>
        context.ApiKeys.UpdateOneAsync(
            k => k.Id == key.Id, Builders<ApiKey>.Update.Set(k => k.RevokedAt, key.RevokedAt), cancellationToken: ct);

    public Task TouchLastUsedAsync(string id, DateTime now, CancellationToken ct = default) =>
        context.ApiKeys.UpdateOneAsync(
            k => k.Id == id, Builders<ApiKey>.Update.Set(k => k.LastUsedAt, now), cancellationToken: ct);

    public Task InsertCallAsync(ApiKeyCall call, CancellationToken ct = default) =>
        context.ApiKeyCalls.InsertOneAsync(call, cancellationToken: ct);

    public Task<List<ApiKeyCall>> GetRecentCallsAsync(int take, CancellationToken ct = default) =>
        context.ApiKeyCalls.Find(_ => true).SortByDescending(c => c.At).Limit(take).ToListAsync(ct);
}
