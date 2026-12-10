using Application.Interfaces;
using Domain.Entities;
using Infrastructure.Persistence;
using MongoDB.Driver;

namespace Infrastructure.Repositories;

public sealed class RedirectRepository(MongoDbContext context) : IRedirectRepository
{
    public async Task<Redirect?> GetByFromAsync(string fromPath, CancellationToken ct = default) =>
        await context.Redirects.Find(r => r.FromPath == fromPath).FirstOrDefaultAsync(ct);

    public Task<List<Redirect>> GetAllAsync(CancellationToken ct = default) =>
        context.Redirects.Find(_ => true).SortByDescending(r => r.CreatedAt).ToListAsync(ct);

    public Task SaveFlattenedAsync(Redirect redirect, CancellationToken ct = default) =>
        // En orden: primero se quita la que saldría del destino; si no, al reapuntar apuntaría a sí misma.
        context.Redirects.BulkWriteAsync(
        [
            new DeleteManyModel<Redirect>(Builders<Redirect>.Filter.In(
                r => r.FromPath, [redirect.ToPath, redirect.FromPath])),
            new UpdateManyModel<Redirect>(
                Builders<Redirect>.Filter.Eq(r => r.ToPath, redirect.FromPath),
                Builders<Redirect>.Update.Set(r => r.ToPath, redirect.ToPath)),
            new InsertOneModel<Redirect>(redirect)
        ], new BulkWriteOptions { IsOrdered = true }, ct);

    public async Task<Redirect?> DeleteAsync(string id, CancellationToken ct = default) =>
        await context.Redirects.FindOneAndDeleteAsync<Redirect>(r => r.Id == id, cancellationToken: ct);

    public Task RegisterHitAsync(string id, DateTime now, CancellationToken ct = default) =>
        context.Redirects.UpdateOneAsync(
            r => r.Id == id,
            Builders<Redirect>.Update.Inc(r => r.Hits, 1).Set(r => r.LastHitAt, now), cancellationToken: ct);
}
