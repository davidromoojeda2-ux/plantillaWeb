using Application.Interfaces;
using Domain.Entities;
using Infrastructure.Persistence;
using MongoDB.Driver;

namespace Infrastructure.Repositories;

public sealed class AuthorRepository(MongoDbContext context) : IAuthorRepository
{
    public Task<List<Author>> GetAllAsync(CancellationToken ct = default) =>
        context.Authors.Find(_ => true).SortBy(a => a.Name).ToListAsync(ct);

    public async Task<Author?> GetByIdAsync(string id, CancellationToken ct = default) =>
        Domain.Common.EntityId.IsValid(id)
            ? await context.Authors.Find(a => a.Id == id).FirstOrDefaultAsync(ct)
            : null;

    public async Task<Author?> GetBySlugAsync(string slug, CancellationToken ct = default) =>
        await context.Authors.Find(a => a.Slug == slug).FirstOrDefaultAsync(ct);

    public Task InsertAsync(Author author, CancellationToken ct = default) =>
        context.Authors.InsertOneAsync(author, cancellationToken: ct);

    public Task UpdateAsync(Author author, CancellationToken ct = default) =>
        context.Authors.ReplaceOneAsync(a => a.Id == author.Id, author, cancellationToken: ct);

    public Task DeleteAsync(string id, CancellationToken ct = default) =>
        context.Authors.DeleteOneAsync(a => a.Id == id, ct);
}
