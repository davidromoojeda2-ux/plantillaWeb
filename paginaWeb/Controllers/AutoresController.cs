using Application.Common;
using Application.PublicSite;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.OutputCaching;
using paginaWeb.Models;
using paginaWeb.PublicSite;

namespace paginaWeb.Controllers;

public class AutoresController(IQueryHandler<GetAuthorPageQuery, AuthorPageData> authorPage) : Controller
{
    [HttpGet("autores/{slug}")]
    [OutputCache(PolicyName = PublicOutputCache.ListadoDeArticulos)]
    public async Task<IActionResult> Autor(string slug, int page = 1, CancellationToken ct = default)
    {
        var result = await authorPage.HandleAsync(new GetAuthorPageQuery(slug, page), ct);
        return result.IsSuccess ? View(result.Value.ToViewModel()) : NotFound();
    }
}
