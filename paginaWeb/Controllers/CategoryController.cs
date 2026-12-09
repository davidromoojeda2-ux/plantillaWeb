using Application.Common;
using Application.PublicSite;
using Microsoft.AspNetCore.Mvc;
using paginaWeb.Models;

namespace paginaWeb.Controllers;

public class CategoryController(IQueryHandler<GetCategoryPageQuery, CategoryPageData> categoryPage) : Controller
{
    [HttpGet("categoria/{slug}")]
    public async Task<IActionResult> Categoria(string slug, int page = 1, CancellationToken ct = default)
    {
        var result = await categoryPage.HandleAsync(new GetCategoryPageQuery(slug, page), ct);
        return result.IsSuccess ? View(result.Value.ToViewModel()) : NotFound();
    }
}
