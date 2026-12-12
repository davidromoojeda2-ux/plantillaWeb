using Application.Common;
using Application.PublicSite;
using Microsoft.AspNetCore.Mvc;
using paginaWeb.Models;

namespace paginaWeb.ViewComponents;

/// <summary>Cabecera del sitio (prototipo <c>SiteHeader</c>): menú de categorías y grupos de WhatsApp.</summary>
public class NavbarViewComponent(IQueryHandler<GetSiteChromeQuery, SiteChromeData> siteChrome) : ViewComponent
{
    public async Task<IViewComponentResult> InvokeAsync(string viewName = "Default")
    {
        var chrome = (await siteChrome.HandleAsync(new GetSiteChromeQuery())).Value;

        var model = new NavbarViewModel
        {
            MenuSections = chrome.MenuSections,
            WhatsAppGroups = chrome.WhatsAppGroups,
            HasSolarCalculator = chrome.HasSolarCalculator
        };

        return View(viewName, model);
    }
}
