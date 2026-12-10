namespace paginaWeb.PublicSite;

/// <summary>Políticas y etiquetas de la caché de salida del sitio público.</summary>
public static class PublicOutputCache
{
    /// <summary>Páginas sin listados de artículos (institucionales): solo dependen del marco del sitio.</summary>
    public const string PaginaPublica = "PaginaPublica";

    /// <summary>Páginas con listados de artículos (portada, categorías, publicaciones).</summary>
    public const string ListadoDeArticulos = "ListadoDeArticulos";

    /// <summary>Todas las páginas públicas cacheadas: cambian con el menú, el pie y los ajustes.</summary>
    public const string TagPublico = "publico";

    /// <summary>Páginas que listan artículos.</summary>
    public const string TagArticulos = "articulos";

    /// <summary>Respaldo para lo que todavía no avisa por el bus de cambios (páginas y ajustes).</summary>
    public static readonly TimeSpan Duracion = TimeSpan.FromSeconds(60);
}
