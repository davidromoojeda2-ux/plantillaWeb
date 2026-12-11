using Application.Configuration;
using Application.DTOs;
using Application.Interfaces;
using Application.PublicSite;
using Domain.Entities;
using Infrastructure.Persistence;
using MongoDB.Bson;
using MongoDB.Driver;

namespace Infrastructure.Repositories;

public class ArticleRepository : IArticleRepository
{
    private readonly IMongoCollection<Article> _col;

    public ArticleRepository(MongoDbContext ctx) => _col = ctx.Articles;

    public async Task<List<Article>> GetPublishedAsync(int skip = 0, int take = 9, ArticleListOrder order = ArticleListOrder.Newest) =>
        await _col.Find(a => a.Status == ArticleStatus.Publicado)
                  .Sort(SortFor(order)).Skip(skip).Limit(take).ToListAsync();

    public async Task<List<Article>> GetAllPublishedAsync() =>
        await _col.Find(a => a.Status == ArticleStatus.Publicado)
                  .SortByDescending(a => a.PublishedAt).ToListAsync();

    public async Task<List<Article>> GetFeaturedAsync(int take = ArticleDisplayLimits.HeroFeaturedLimit) =>
        await _col.Find(a => a.Status == ArticleStatus.Publicado && a.Featured)
                  .SortByDescending(a => a.PublishedAt).Limit(take).ToListAsync();

    public async Task<List<Article>> GetMostReadAsync(int take = 5) =>
        await _col.Find(a => a.Status == ArticleStatus.Publicado)
                  .Sort(Builders<Article>.Sort.Descending(a => a.ViewCount).Descending(a => a.PublishedAt))
                  .Limit(take).ToListAsync();

    public async Task<List<Article>> GetMostReadByCategoryAsync(string categoryId, int take) =>
        await _col.Find(a => a.Status == ArticleStatus.Publicado && (a.CategoryId == categoryId || a.SubcategoryId == categoryId))
                  .Sort(Builders<Article>.Sort.Descending(a => a.ViewCount).Descending(a => a.PublishedAt))
                  .Limit(take).ToListAsync();

    public async Task<List<Article>> GetByCategoryAsync(string categoryId, int skip = 0, int take = 9, ArticleListOrder order = ArticleListOrder.Newest) =>
        await _col.Find(a => a.Status == ArticleStatus.Publicado && (a.CategoryId == categoryId || a.SubcategoryId == categoryId))
                  .Sort(SortFor(order)).Skip(skip).Limit(take).ToListAsync();

    /// <summary>El Id deshace los empates de lecturas: sin él, un artículo podría repetirse entre páginas.</summary>
    private static SortDefinition<Article> SortFor(ArticleListOrder order) => order == ArticleListOrder.MostRead
        ? Builders<Article>.Sort.Descending(a => a.ViewCount).Descending(a => a.PublishedAt).Descending(a => a.Id)
        : Builders<Article>.Sort.Descending(a => a.PublishedAt);

    public async Task<long> CountByCategoryAsync(string categoryId) =>
        await _col.CountDocumentsAsync(a => a.Status == ArticleStatus.Publicado && (a.CategoryId == categoryId || a.SubcategoryId == categoryId));

    public async Task<long> CountPublishedAsync() =>
        await _col.CountDocumentsAsync(a => a.Status == ArticleStatus.Publicado);

    public async Task<Article?> GetBySlugAsync(string slug) =>
        await _col.Find(a => a.Slug == slug).FirstOrDefaultAsync();

    public async Task<Article?> GetByIdAsync(string id) =>
        await _col.Find(a => a.Id == id).FirstOrDefaultAsync();

    public async Task<List<Article>> GetAllAsync(int skip = 0, int take = 50) =>
        await _col.Find(_ => true).SortByDescending(a => a.UpdatedAt).Skip(skip).Limit(take).ToListAsync();

    public async Task RemoveImageReferenceAsync(string imageId, CancellationToken ct = default)
    {
        if (!ObjectId.TryParse(imageId, out _)) return;

        await _col.UpdateManyAsync(
            Builders<Article>.Filter.AnyEq(a => a.ImageIds, imageId),
            Builders<Article>.Update.Pull(a => a.ImageIds, imageId),
            cancellationToken: ct);
    }

    public async Task RemoveDocumentReferenceAsync(string documentId, CancellationToken ct = default)
    {
        if (!ObjectId.TryParse(documentId, out _)) return;

        await _col.UpdateManyAsync(
            Builders<Article>.Filter.AnyEq(a => a.DocumentIds, documentId),
            Builders<Article>.Update.Pull(a => a.DocumentIds, documentId),
            cancellationToken: ct);
    }

    public async Task<List<Article>> SearchAsync(string text, int skip = 0, int take = 9)
    {
        var filter = Builders<Article>.Filter.Text(text) &
                     Builders<Article>.Filter.Eq(a => a.Status, ArticleStatus.Publicado);
        return await _col.Find(filter)
                         .Sort(Builders<Article>.Sort.MetaTextScore("score"))
                         .Skip(skip).Limit(take).ToListAsync();
    }

    public async Task<long> CountSearchAsync(string text)
    {
        var filter = Builders<Article>.Filter.Text(text) &
                     Builders<Article>.Filter.Eq(a => a.Status, ArticleStatus.Publicado);
        return await _col.CountDocumentsAsync(filter);
    }

    public async Task InsertAsync(Article article) => await _col.InsertOneAsync(article);

    public async Task UpdateAsync(Article article)
    {
        article.UpdatedAt = DateTime.UtcNow;
        await _col.ReplaceOneAsync(a => a.Id == article.Id, article);
    }

    public Task SetFeaturedAsync(string id, bool featured, CancellationToken ct = default) =>
        _col.UpdateOneAsync(a => a.Id == id, Builders<Article>.Update.Set(a => a.Featured, featured), cancellationToken: ct);

    public async Task DeleteAsync(string id) => await _col.DeleteOneAsync(a => a.Id == id);

    public async Task IncrementViewCountAsync(string id) =>
        await _col.UpdateOneAsync(a => a.Id == id,
            Builders<Article>.Update.Inc(a => a.ViewCount, 1));

    public async Task<bool> SlugExistsAsync(string slug, string? excludeId = null)
    {
        var filter = Builders<Article>.Filter.Eq(a => a.Slug, slug);
        if (excludeId is not null)
            filter &= Builders<Article>.Filter.Ne(a => a.Id, excludeId);
        return await _col.CountDocumentsAsync(filter) > 0;
    }

    public async Task<List<Article>> GetRecommendedAsync(string currentArticleId, string? categoryId, int take = 3)
    {
        var result = new List<Article>();

        if (!string.IsNullOrEmpty(categoryId))
        {
            var categoryFilter = Builders<Article>.Filter.Eq(a => a.Status, ArticleStatus.Publicado) &
                                 Builders<Article>.Filter.Eq(a => a.CategoryId, categoryId) &
                                 Builders<Article>.Filter.Ne(a => a.Id, currentArticleId);

            var categoryItems = await _col.Find(categoryFilter)
                                          .SortByDescending(a => a.PublishedAt)
                                          .Limit(take)
                                          .ToListAsync();
            result.AddRange(categoryItems);
        }

        if (result.Count < take)
        {
            var needed = take - result.Count;
            var excludedIds = new List<string> { currentArticleId };
            excludedIds.AddRange(result.Select(r => r.Id));

            var fallbackFilter = Builders<Article>.Filter.Eq(a => a.Status, ArticleStatus.Publicado) &
                                 Builders<Article>.Filter.Nin(a => a.Id, excludedIds);

            var fallbackItems = await _col.Find(fallbackFilter)
                                          .SortByDescending(a => a.PublishedAt)
                                          .Limit(needed)
                                          .ToListAsync();
            result.AddRange(fallbackItems);
        }

        return result;
    }

    public async Task<HashSet<string>> GetCategoriesWithPublishedArticlesAsync()
    {
        var filter = Builders<Article>.Filter.Eq(a => a.Status, ArticleStatus.Publicado);
        var projection = Builders<Article>.Projection
            .Include(a => a.CategoryId)
            .Include(a => a.SubcategoryId);

        var list = await _col.Find(filter).Project(projection).ToListAsync();
        var set = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        foreach (var doc in list)
        {
            if (doc.TryGetValue("CategoryId", out var catVal) && !catVal.IsBsonNull)
            {
                var catId = catVal.BsonType == BsonType.ObjectId
                    ? catVal.AsObjectId.ToString()
                    : catVal.IsString ? catVal.AsString : string.Empty;
                if (!string.IsNullOrWhiteSpace(catId)) set.Add(catId);
            }
            if (doc.TryGetValue("SubcategoryId", out var subVal) && !subVal.IsBsonNull)
            {
                var subId = subVal.BsonType == BsonType.ObjectId
                    ? subVal.AsObjectId.ToString()
                    : subVal.IsString ? subVal.AsString : string.Empty;
                if (!string.IsNullOrWhiteSpace(subId)) set.Add(subId);
            }
        }

        return set;
    }

    public async Task<List<CategoryArticleSignalDto>> GetPublishedCategorySignalsAsync()
    {
        var filter = Builders<Article>.Filter.Eq(a => a.Status, ArticleStatus.Publicado);
        var projection = Builders<Article>.Projection
            .Include(a => a.CategoryId)
            .Include(a => a.SubcategoryId)
            .Include(a => a.ViewCount);

        var docs = await _col.Find(filter).Project(projection).ToListAsync();

        return docs.Select(doc => new CategoryArticleSignalDto
        {
            CategoryId = ReadReferenceId(doc, "CategoryId"),
            SubcategoryId = ReadReferenceId(doc, "SubcategoryId"),
            ViewCount = doc.TryGetValue("ViewCount", out var views) && views.IsNumeric ? views.ToInt64() : 0
        }).ToList();
    }

    private static string? ReadReferenceId(BsonDocument doc, string field)
    {
        if (!doc.TryGetValue(field, out var value) || value.IsBsonNull)
            return null;

        var id = value.BsonType == BsonType.ObjectId
            ? value.AsObjectId.ToString()
            : value.IsString ? value.AsString : string.Empty;

        return string.IsNullOrWhiteSpace(id) ? null : id;
    }

    public async Task<(Article? Previous, Article? Next)> GetAdjacentArticlesAsync(string currentArticleId, DateTime? publishedAt)
    {
        var pubDate = publishedAt ?? DateTime.UtcNow;

        var prevFilter = Builders<Article>.Filter.Eq(a => a.Status, ArticleStatus.Publicado) &
                         Builders<Article>.Filter.Ne(a => a.Id, currentArticleId) &
                         Builders<Article>.Filter.Lt(a => a.PublishedAt, pubDate);

        var previous = await _col.Find(prevFilter)
                                 .SortByDescending(a => a.PublishedAt)
                                 .FirstOrDefaultAsync();

        var nextFilter = Builders<Article>.Filter.Eq(a => a.Status, ArticleStatus.Publicado) &
                         Builders<Article>.Filter.Ne(a => a.Id, currentArticleId) &
                         Builders<Article>.Filter.Gt(a => a.PublishedAt, pubDate);

        var next = await _col.Find(nextFilter)
                             .SortBy(a => a.PublishedAt)
                             .FirstOrDefaultAsync();

        return (previous, next);
    }

    public async Task<List<Article>> GetScheduledToPublishAsync(DateTime now) =>
        await _col.Find(a => a.Status == ArticleStatus.Programado && a.ScheduledAt <= now)
                  .ToListAsync();

    public Task<bool> IsDocumentReferencedByPublishedArticleAsync(string documentId, CancellationToken ct = default) =>
        _col.Find(Builders<Article>.Filter.Eq(a => a.Status, ArticleStatus.Publicado) &
                  Builders<Article>.Filter.AnyEq(a => a.DocumentIds, documentId))
            .AnyAsync(ct);

    public async Task<(List<Article> Items, long Total)> GetPublishedByAuthorAsync(
        string authorId, int skip, int take, CancellationToken ct = default)
    {
        var published = Builders<Article>.Filter.Where(a => a.AuthorId == authorId && a.Status == ArticleStatus.Publicado);
        var items = await _col.Find(published).SortByDescending(a => a.PublishedAt).Skip(skip).Limit(take).ToListAsync(ct);
        return (items, await _col.CountDocumentsAsync(published, cancellationToken: ct));
    }

    public async Task<Dictionary<string, long>> CountByAuthorAsync(CancellationToken ct = default, ArticleStatus? status = null)
    {
        var filter = Builders<Article>.Filter.Ne(a => a.AuthorId, null);
        if (status is { } value) filter &= Builders<Article>.Filter.Eq(a => a.Status, value);
        var groups = await _col.Aggregate().Match(filter)
            .Group(a => a.AuthorId, g => new { Id = g.Key, Count = g.LongCount() })
            .ToListAsync(ct);
        return groups.ToDictionary(g => g.Id!, g => g.Count);
    }

    public Task RenameAuthorAsync(string authorId, string name, CancellationToken ct = default) =>
        _col.UpdateManyAsync(a => a.AuthorId == authorId, Builders<Article>.Update.Set(a => a.Author, name), cancellationToken: ct);
}