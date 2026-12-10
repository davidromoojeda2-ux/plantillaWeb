using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using paginaWeb.PublicSite;

namespace paginaWeb.ViewComponents;

/// <summary>
/// Hueco de anuncio con espacio reservado (cambio fase-6-diseno-publico). La fase 4 pintará aquí la
/// unidad de AdSense que corresponda a cada posición.
/// </summary>
public class AdSlotViewComponent(IOptions<AdSlotOptions> options) : ViewComponent
{
    public IViewComponentResult Invoke(AdSlotFormat format) =>
        options.Value.ShowReserved ? View(format) : Content(string.Empty);
}
