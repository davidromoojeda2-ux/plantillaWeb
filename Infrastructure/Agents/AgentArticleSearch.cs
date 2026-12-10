using System.Text.RegularExpressions;
using Application.Agents;
using Domain.Entities;
using Infrastructure.Persistence;
using MongoDB.Bson;
using MongoDB.Driver;

namespace Infrastructure.Agents;

/// <summary>
/// Búsqueda por subcadena en título, slug y texto. El índice de texto no incluye el título y solo lo usa
/// el buscador público; con unos cientos de artículos, recorrer la colección es suficiente.
/// </summary>
public sealed class AgentArticleSearch(MongoDbContext context) : IAgentArticleSearch
{
    public async Task<(List<Article> Items, long Total)> SearchAsync(
        string? text, ArticleStatus? status, int skip, int take, CancellationToken ct = default)
    {
        var filters = Builders<Article>.Filter;
        var filter = filters.Empty;

        if (status is not null)
            filter &= filters.Eq(a => a.Status, status.Value);
        if (text is not null)
        {
            var pattern = new BsonRegularExpression(Regex.Escape(text), "i");
            filter &= filters.Regex(a => a.Title, pattern)
                      | filters.Regex(a => a.Slug, pattern)
                      | filters.Regex(a => a.SearchText, pattern);
        }

        var total = await context.Articles.CountDocumentsAsync(filter, cancellationToken: ct);
        var items = await context.Articles.Find(filter)
            .SortByDescending(a => a.UpdatedAt).Skip(skip).Limit(take).ToListAsync(ct);
        return (items, total);
    }
}
