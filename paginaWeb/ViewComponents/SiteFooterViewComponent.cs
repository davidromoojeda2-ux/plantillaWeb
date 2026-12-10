using Application.Common;
using Application.PublicSite;
using Microsoft.AspNetCore.Mvc;

namespace paginaWeb.ViewComponents;

/// <summary>Pie del sitio (prototipo <c>SiteFooter</c>): secciones, proyecto, páginas legales, redes y comunidad.</summary>
public class SiteFooterViewComponent(IQueryHandler<GetSiteChromeQuery, SiteChromeData> siteChrome) : ViewComponent
{
    public async Task<IViewComponentResult> InvokeAsync()
    {
        var chrome = (await siteChrome.HandleAsync(new GetSiteChromeQuery())).Value;
        return View((Sections: chrome.FooterSections, Pages: chrome.FooterPages, SocialProfiles: chrome.SocialProfiles, HasCommunity: chrome.WhatsAppGroups.Count > 0));
    }
}
