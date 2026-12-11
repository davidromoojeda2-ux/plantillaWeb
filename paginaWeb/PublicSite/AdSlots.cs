using Domain.Entities;

namespace paginaWeb.PublicSite;

/// <summary>Hueco de anuncio. <paramref name="Unit"/> es <c>null</c> en la caja de muestra de desarrollo.</summary>
public sealed record AdSlotViewModel(AdPlacement Placement, AdUnit? Unit, string? Client = null, bool TestAds = false)
{
    /// <summary>El alto de cada formato está en <c>Styles/components/public-pages.css</c>.</summary>
    public string Format => Placement switch
    {
        AdPlacement.LateralArticulo => "sidebar",
        AdPlacement.CuerpoArticulo or AdPlacement.FinalArticulo or AdPlacement.BloqueAnuncio => "in-article",
        _ => "leaderboard"
    };

    public string DeviceClass => Unit?.Devices switch
    {
        AdDevices.Movil => " ad-slot--mobile",
        AdDevices.Escritorio => " ad-slot--desktop",
        _ => string.Empty
    };
}

/// <summary>Opciones de los huecos de anuncio (sección <c>AdSlots</c>).</summary>
public sealed class AdSlotOptions
{
    public const string SectionName = "AdSlots";

    /// <summary>Pinta la caja reservada donde no hay unidad. Solo para desarrollo.</summary>
    public bool ShowReserved { get; set; }
}
