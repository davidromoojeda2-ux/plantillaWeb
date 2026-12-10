using Domain.Entities;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using paginaWeb.PublicSite;

namespace paginaWeb.ViewComponents;

/// <summary>Unidades de AdSense de una ubicación, con el espacio reservado. Sin unidades no pinta nada.</summary>
public class AdSlotViewComponent(IOptions<AdSlotOptions> options) : ViewComponent
{
    /// <param name="units">Las del cuerpo del artículo, que dependen del párrafo. El resto se busca por ubicación.</param>
    public IViewComponentResult Invoke(AdPlacement placement, IReadOnlyList<AdUnit>? units = null)
    {
        var ads = ViewData.Site().Ads;
        units ??= ads.Units(placement);
        if (units.Count == 0)
            return options.Value.ShowReserved
                ? View(new[] { new AdSlotViewModel(placement, null) })
                : Content(string.Empty);

        ads.MarkUnitsRendered();
        return View(units.Select(u => new AdSlotViewModel(placement, u, ads.Config.AdClient, ads.TestAds)).ToArray());
    }
}
