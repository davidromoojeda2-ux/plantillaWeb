using Application.Common;
using Application.PublicSite;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.OutputCaching;
using paginaWeb.Models;
using paginaWeb.PublicSite;

namespace paginaWeb.Controllers;

public class CategoryController(IQueryHandler<GetCategoryPageQuery, CategoryPageData> categoryPage) : Controller
{
    [HttpGet("categoria/{slug}")]
    [OutputCache(PolicyName = PublicOutputCache.ListadoDeArticulos)]
    public async Task<IActionResult> Categoria(string slug, int page = 1, CancellationToken ct = default)
    {
        var result = await categoryPage.HandleAsync(new GetCategoryPageQuery(slug, page), ct);
        return result.IsSuccess ? View(result.Value.ToViewModel()) : NotFound();
    }
}
