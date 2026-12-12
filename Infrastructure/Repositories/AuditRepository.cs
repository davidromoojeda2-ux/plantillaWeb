using Application.Interfaces;
using Domain.Entities;
using Infrastructure.Persistence;
using MongoDB.Driver;

namespace Infrastructure.Repositories;

public sealed class AuditRepository(MongoDbContext context) : IAuditRepository
{
    public Task InsertAsync(AuditEntry entry, CancellationToken ct = default) =>
        context.AuditLog.InsertOneAsync(entry, cancellationToken: ct);

    public async Task<(List<AuditEntry> Items, long Total)> GetPageAsync(int skip, int take, CancellationToken ct = default)
    {
        var items = await context.AuditLog.Find(_ => true)
            .SortByDescending(e => e.At).ThenByDescending(e => e.Id).Skip(skip).Limit(take).ToListAsync(ct);
        return (items, await context.AuditLog.EstimatedDocumentCountAsync(cancellationToken: ct));
    }
}
