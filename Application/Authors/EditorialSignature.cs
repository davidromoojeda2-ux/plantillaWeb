using Application.Content;
using Application.DTOs;
using Application.Interfaces;

namespace Application.Authors;

/// <summary>Firma los artículos generados con IA según su sección, con los datos que tenga el autor en el panel.</summary>
public sealed class EditorialSignature(IAuthorRepository authors)
{
    public async Task ApplyAsync(ArticleDto article, string? categorySlug, string? categoryName, CancellationToken ct = default)
    {
        var profile = EditorialAuthors.Resolve(categorySlug, categoryName);
        var author = await authors.GetByIdAsync(profile.Id, ct);
        if (author is not { IsActive: true })
            author = await authors.GetByIdAsync(EditorialAuthors.EditorialGroup.Id, ct);

        // Sin autores en la base (el worker arrancó antes que la web) queda el nombre; la migración lo enlaza después.
        article.AuthorId = author?.Id;
        article.Author = author?.Name ?? profile.Name;
    }
}
