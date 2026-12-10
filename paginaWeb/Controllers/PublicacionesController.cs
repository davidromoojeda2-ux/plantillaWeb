using Application.Common;
using Application.PublicSite;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.OutputCaching;
using paginaWeb.Models;
using paginaWeb.PublicSite;

namespace paginaWeb.Controllers;

[Route("publicaciones")]
public class PublicacionesController(IQueryHandler<GetPublicationsPageQuery, PublicationsPageData> publicationsPage) : Controller
{
    [HttpGet("")]
    [OutputCache(PolicyName = PublicOutputCache.ListadoDeArticulos)]
    public async Task<IActionResult> Index(string? q, int page = 1, CancellationToken ct = default)
    {
        var result = await publicationsPage.HandleAsync(new GetPublicationsPageQuery(q, page), ct);
        return result.IsSuccess ? View(result.Value.ToViewModel()) : NotFound();
    }
}
