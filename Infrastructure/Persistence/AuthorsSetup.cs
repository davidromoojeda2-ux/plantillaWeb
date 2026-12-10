using Application.Content;
using Application.Services;
using Domain.Entities;
using Domain.Exceptions;
using Microsoft.Extensions.Logging;
using MongoDB.Bson;
using MongoDB.Driver;

namespace Infrastructure.Persistence;

/// <summary>
/// Autores iniciales y enlace de los artículos que llevan la firma copiada. Solo añade: no toca autores que
/// ya existen ni borra los campos antiguos del artículo, así que repetirlo no cambia nada.
/// </summary>
public static class AuthorsSetup
{
    private sealed record Signature(string Name, string? Role, string? Bio, string? Photo, string? Profile);

    public static async Task EnsureAsync(MongoDbContext context, ILogger logger)
    {
        var articles = context.Database.GetCollection<BsonDocument>(context.Articles.CollectionNamespace.CollectionName);
        var filter = Builders<BsonDocument>.Filter;
        // Igualar a null también encuentra los documentos que no tienen el campo.
        var unlinked = filter.Eq(nameof(Article.AuthorId), BsonNull.Value);

        var pending = await articles.Find(unlinked)
            .Project(new BsonDocument
            {
                { "Author", 1 }, { "AuthorRole", 1 }, { "AuthorBio", 1 }, { "AuthorAvatarUrl", 1 }, { "AuthorSocialUrl", 1 }
            })
            .Sort(Builders<BsonDocument>.Sort.Descending(nameof(Article.UpdatedAt)))
            .ToListAsync();

        // Cada firma se queda con los datos del artículo más reciente que los tenga.
        var signatures = pending
            .Where(d => SlugGenerator.Slugify(Text(d, "Author")).Length > 0)
            .GroupBy(d => SlugGenerator.Slugify(Text(d, "Author")))
            .ToDictionary(g => g.Key, g => (
                Signature: new Signature(
                    Text(g.First(), "Author")!, First(g, "AuthorRole"), First(g, "AuthorBio"), First(g, "AuthorAvatarUrl"), First(g, "AuthorSocialUrl")),
                Names: g.Select(d => d["Author"]).Distinct().ToList()));

        var authors = (await context.Authors.Find(_ => true).ToListAsync()).ToDictionary(a => a.Slug);
        var created = 0;

        foreach (var editorial in EditorialAuthors.All)
        {
            var slug = SlugGenerator.Slugify(editorial.Name);
            if (authors.Values.Any(a => a.Id == editorial.Id) || authors.ContainsKey(slug)) continue;

            var copied = signatures.TryGetValue(slug, out var match) ? match.Signature : null;
            await AddAsync(Author.Create(
                new AuthorProfile(editorial.Name, slug, editorial.Kind, editorial.Role, editorial.Bio,
                    ValidPhoto(copied?.Photo), null, ValidProfile(copied?.Profile)), DateTime.UtcNow, editorial.Id));
        }

        long linked = 0;
        foreach (var (slug, (signature, names)) in signatures)
        {
            if ((authors.GetValueOrDefault(slug) ?? authors.Values.FirstOrDefault(a => SlugGenerator.Slugify(a.Name) == slug)) is not { } author)
            {
                author = Author.Create(
                    new AuthorProfile(
                        Cut(signature.Name, Author.MaxNameLength), Cut(slug, Author.MaxSlugLength).Trim('-'), AuthorKind.Persona,
                        Cut(signature.Role, Author.MaxRoleLength), Cut(signature.Bio, Author.MaxBioLength),
                        ValidPhoto(signature.Photo), null, ValidProfile(signature.Profile)), DateTime.UtcNow);
                await AddAsync(author);
            }

            var update = await articles.UpdateManyAsync(
                unlinked & filter.In("Author", names),
                Builders<BsonDocument>.Update
                    .Set(nameof(Article.AuthorId), ObjectId.Parse(author.Id))
                    .Set(nameof(Article.Author), author.Name));
            linked += update.ModifiedCount;
        }

        if (created > 0 || linked > 0)
            logger.LogInformation("Autores creados: {Authors}. Artículos enlazados con su autor: {Articles}.", created, linked);

        async Task AddAsync(Author author)
        {
            await context.Authors.InsertOneAsync(author);
            authors[author.Slug] = author;
            created++;
        }
    }

    private static string? Text(BsonDocument document, string field) =>
        document.TryGetValue(field, out var value) && value.IsString && !string.IsNullOrWhiteSpace(value.AsString)
            ? value.AsString.Trim()
            : null;

    private static string? First(IEnumerable<BsonDocument> documents, string field) =>
        documents.Select(d => Text(d, field)).FirstOrDefault(v => v is not null);

    [return: System.Diagnostics.CodeAnalysis.NotNullIfNotNull(nameof(value))]
    private static string? Cut(string? value, int max) => value?.Length > max ? value[..max] : value;

    // Un enlace antiguo que hoy no se admitiría se pierde; no puede impedir el arranque.
    private static string? ValidPhoto(string? url) => IsValid(new AuthorProfile("a", "a", PhotoUrl: url)) ? url : null;

    private static string[]? ValidProfile(string? url) =>
        url is not null && IsValid(new AuthorProfile("a", "a", ProfileUrls: [url])) ? [url] : null;

    private static bool IsValid(AuthorProfile profile)
    {
        try
        {
            Author.Create(profile, DateTime.UtcNow);
            return true;
        }
        catch (DomainValidationException)
        {
            return false;
        }
    }
}
