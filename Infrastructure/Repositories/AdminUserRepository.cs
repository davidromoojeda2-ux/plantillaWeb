using Application.Interfaces;
using Domain.Entities;
using Infrastructure.Persistence;
using MongoDB.Driver;

namespace Infrastructure.Repositories;

public sealed class AdminUserRepository(MongoDbContext context) : IAdminUserRepository
{
    public async Task<AdminUser?> GetByUsernameAsync(string username) =>
        await context.Users.Find(u => u.Username == username && u.IsActive).FirstOrDefaultAsync();

    public async Task<AdminUser?> GetByIdAsync(string id) =>
        await context.Users.Find(u => u.Id == id).FirstOrDefaultAsync();

    public Task<List<AdminUser>> GetAllAsync(CancellationToken ct = default) =>
        context.Users.Find(_ => true).ToListAsync(ct);

    public Task InsertAsync(AdminUser user) => context.Users.InsertOneAsync(user);

    public Task UpdateAsync(AdminUser user, CancellationToken ct = default) =>
        context.Users.ReplaceOneAsync(u => u.Id == user.Id, user, cancellationToken: ct);

    public async Task<int> IncrementFailedLoginsAsync(string id, CancellationToken ct = default)
    {
        var updated = await context.Users.FindOneAndUpdateAsync<AdminUser>(
            u => u.Id == id,
            Builders<AdminUser>.Update.Inc(u => u.FailedLogins, 1),
            new FindOneAndUpdateOptions<AdminUser> { ReturnDocument = ReturnDocument.After }, ct);
        return updated?.FailedLogins ?? 0;
    }

    public Task LockAsync(string id, DateTime until, CancellationToken ct = default) =>
        context.Users.UpdateOneAsync(
            u => u.Id == id,
            Builders<AdminUser>.Update.Set(u => u.LockedUntil, until).Set(u => u.FailedLogins, 0), cancellationToken: ct);

    public Task RegisterLoginAsync(string id, DateTime now, CancellationToken ct = default) =>
        context.Users.UpdateOneAsync(
            u => u.Id == id,
            Builders<AdminUser>.Update
                .Set(u => u.LastLoginAt, now).Set(u => u.FailedLogins, 0).Set(u => u.LockedUntil, null), cancellationToken: ct);
}
