namespace Domain.Content;

/// <summary>
/// Páginas informativas con dirección propia que el pie del sitio enlaza siempre. Se editan como
/// cualquier otra, pero no se pueden eliminar ni cambiar de slug.
/// </summary>
public static class FixedPages
{
    public const string QuienesSomos = "quienes-somos";
    public const string Contacto = "contacto";

    public const string Privacidad = "politica-de-privacidad";
    public const string Cookies = "politica-de-cookies";

    public static bool IsFixed(string? slug) => slug is QuienesSomos or Contacto;

    /// <summary>
    /// No se puede cambiar de dirección ni eliminar. Además de las de ruta propia, son las de privacidad y cookies: el aviso de
    /// cookies y el pie las enlazan, y la información obligatoria sobre publicidad se añade según su dirección.
    /// </summary>
    public static bool HasFixedAddress(string? slug) => IsFixed(slug) || slug is Privacidad or Cookies;

    /// <summary>Ruta pública de una página informativa.</summary>
    public static string PublicPath(string slug) => IsFixed(slug) ? $"/{slug}" : $"/info/{slug}";
}
