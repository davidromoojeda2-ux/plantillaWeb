namespace paginaWeb.PublicSite;

/// <summary>Formatos de hueco de anuncio. El alto de cada uno está en <c>Styles/components/public-pages.css</c>.</summary>
public enum AdSlotFormat
{
    /// <summary>970 × 90; en móvil, 300 × 250.</summary>
    Leaderboard,

    /// <summary>300 × 600, en la columna lateral del artículo.</summary>
    Sidebar,

    /// <summary>Adaptable, dentro del cuerpo del artículo.</summary>
    InArticle
}

/// <summary>Opciones de los huecos de anuncio (sección <c>AdSlots</c>).</summary>
public sealed class AdSlotOptions
{
    public const string SectionName = "AdSlots";

    /// <summary>
    /// Pinta la caja reservada. Solo para desarrollo: hasta que la fase 4 tenga unidades reales, en
    /// producción publicaría cajas vacías.
    /// </summary>
    public bool ShowReserved { get; set; }
}
