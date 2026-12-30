using Application.DTOs;

namespace paginaWeb.Components.Admin.Articles;

/// <summary>Lo que hay ahora en pantalla, sin guardar, para validarlo y corregirlo. El cuerpo va como JSON del editor.</summary>
public sealed record ArticleSnapshot(
    string Title, string Summary, string Slug, string Author, string? CategoryId, string? CoverUrl, string Status, string BlocksJson,
    ExperienceMaterialDto? Experience = null);

/// <summary>Las validaciones y la revisión SEO nombran los campos con los ids del formulario antiguo; aquí se pasan a los del actual.</summary>
public static class ArticleFieldIds
{
    public const string Body = "contentBlocksEditor";

    public static string? Of(string? field) => field switch
    {
        "titleInput" => "title",
        "Summary" => "summary",
        "slugInput" => "slug",
        "AuthorId" => "authorId",
        "categorySelect" => "category",
        "coverImageUrlInput" => "coverUrl",
        "Status" => "status",
        Body => Body,
        _ => null
    };
}
