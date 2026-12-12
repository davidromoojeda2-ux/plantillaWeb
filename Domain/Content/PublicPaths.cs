namespace Domain.Content;

/// <summary>Rutas públicas del contenido que dependen de un slug.</summary>
public static class PublicPaths
{
    public static string Article(string slug) => $"/articulos/{slug}";

    public static string Category(string slug) => $"/categoria/{slug}";

    public static string Author(string slug) => $"/autores/{slug}";

    public static string Page(string slug) => FixedPages.PublicPath(slug);
}
