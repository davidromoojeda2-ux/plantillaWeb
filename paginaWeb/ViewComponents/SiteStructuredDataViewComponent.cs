using Application.Common;
using Application.PublicSite;
using Microsoft.AspNetCore.Mvc;
using paginaWeb.Models;
using paginaWeb.PublicSite;
using paginaWeb.Seo;

namespace paginaWeb.ViewComponents;

/// <summary>Datos estructurados de todo el sitio: <c>Organization</c> (con los perfiles sociales) y <c>WebSite</c>.</summary>
public class SiteStructuredDataViewComponent(IQueryHandler<GetSiteChromeQuery, SiteChromeData> siteChrome) : ViewComponent
{
    public async Task<IViewComponentResult> InvokeAsync()
    {
        var chrome = (await siteChrome.HandleAsync(new GetSiteChromeQuery())).Value;
        var baseUrl = ViewData.Site().BaseUrl;

        var organization = StructuredDataBuilder.BuildOrganization(
            baseUrl,
            SiteBrand.Name,
            SiteBrand.LogoPath,
            SiteBrand.LogoWidth,
            SiteBrand.LogoHeight,
            chrome.SocialProfiles.Select(p => p.Url));
        var webSite = StructuredDataBuilder.BuildWebSite(baseUrl, SiteBrand.Name);

        return View((Organization: (object)organization, WebSite: (object)webSite));
    }
}
