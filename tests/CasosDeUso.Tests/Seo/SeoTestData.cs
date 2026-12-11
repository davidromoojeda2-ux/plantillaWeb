using Domain.ContentBlocks;
using Domain.Entities;
using Domain.ValueObjects;

namespace CasosDeUso.Tests.Seo;

internal static class SeoTestData
{
    public static readonly DateTime Now = new(2026, 12, 1, 10, 0, 0, DateTimeKind.Utc);

    /// <summary>Artículo publicado cuyo cuerpo es un párrafo con ese HTML.</summary>
    public static Article Published(string slug, string html = "Texto", string? title = null, string? categoryId = null, params string[] tags)
    {
        var article = new Article
        {
            Id = "id-" + slug,
            Slug = slug,
            Title = title ?? slug,
            Summary = "Resumen",
            CategoryId = categoryId,
            Tags = [.. tags],
            Blocks = [new ContentParagraphBlock { Text = RichText.Create(html, "Texto") }]
        };
        article.Publicar(Now);
        return article;
    }

    public static Article Draft(string slug, string html = "Texto") =>
        new()
        {
            Id = "id-" + slug,
            Slug = slug,
            Title = slug,
            Summary = "Resumen",
            Blocks = [new ContentParagraphBlock { Text = RichText.Create(html, "Texto") }]
        };

    public static Redirect Redirect(string from, string to) => Domain.Entities.Redirect.Create(from, to, automatic: true, Now);

    public static string Link(string href) => $"<a href=\"{href}\">enlace</a>";
}
