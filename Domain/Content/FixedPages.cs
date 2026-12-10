namespace Domain.Content;

/// <summary>
/// Páginas informativas con dirección propia que el pie del sitio enlaza siempre. Se editan como
/// cualquier otra, pero no se pueden eliminar ni cambiar de slug.
/// </summary>
public static class FixedPages
{
    public const string QuienesSomos = "quienes-somos";
    public const string Contacto = "contacto";

    public static bool IsFixed(string? slug) => slug is QuienesSomos or Contacto;

    /// <summary>Ruta pública de una página informativa.</summary>
    public static string PublicPath(string slug) => IsFixed(slug) ? $"/{slug}" : $"/info/{slug}";
}
