namespace paginaWeb.Components.Admin.Articles;

/// <summary>
/// La portada de un artículo: una imagen de la biblioteca (<paramref name="ImageId"/>, sin dirección escrita) o una dirección
/// externa (<paramref name="Url"/>, sin id). Los artículos antiguos pueden traer las dos y se conservan tal cual hasta que se cambie.
/// </summary>
public sealed record ArticleCover(string? ImageId, string? Url)
{
    public static ArticleCover None { get; } = new(null, null);

    public bool Has => !string.IsNullOrWhiteSpace(ImageId) || !string.IsNullOrWhiteSpace(Url);
}
