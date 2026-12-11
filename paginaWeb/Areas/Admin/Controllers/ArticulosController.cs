using Application.Articles;
using Application.Common;
using Application.Services;
using Application.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using paginaWeb.Helpers;
using paginaWeb.Security;

namespace paginaWeb.Areas.Admin.Controllers;

/// <summary>
/// Borrado y Hero de artículos. El formulario de alta y edición es de Blazor (<see cref="PantallasController"/>); las herramientas del editor viven en
/// <see cref="ArticulosIaController"/>, <see cref="ArticulosEnlacesController"/> y
/// <see cref="ArticulosMediosController"/>, con el mismo prefijo de ruta.
/// </summary>
[Area("Admin")]
[Authorize]
[Route("admin/articulos")]
public class ArticulosController(IArticleService articleService) : Controller
{
    [HttpPost("toggle-destacado/{id}")]
    [HasPermission(Permission.ArticlesPublish)]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ToggleFeatured(
        string id,
        [FromServices] ICommandHandler<ToggleFeaturedArticleCommand, bool> toggle)
    {
        var result = await toggle.HandleAsync(new ToggleFeaturedArticleCommand(id), HttpContext.RequestAborted);
        var wantsJson = Request.Headers["X-Requested-With"] == "XMLHttpRequest"
                        || Request.Headers.Accept.ToString().Contains("application/json");

        if (result.IsFailure)
        {
            if (result.Error!.Type == ErrorType.NotFound) return NotFound();
            if (wantsJson) return Json(new { success = false, message = result.Error.Message });
            TempData["Error"] = result.Error.Message;
            return LocalRedirect(AdminPaths.Articles);
        }

        if (wantsJson)
        {
            var allUpdated = await articleService.GetAllAdminAsync(1, 100);
            var totalFeatured = allUpdated.Count(a => a.Featured);
            var activeFeatured = allUpdated.Count(a => a.Featured && string.Equals(a.Status, "Publicado", StringComparison.OrdinalIgnoreCase));
            return Json(new { success = true, featured = result.Value, totalFeatured, activeFeatured });
        }

        TempData["Success"] = result.Value
            ? "Artículo fijado como destacado en el Hero principal."
            : "Artículo removido de los destacados del Hero.";

        return LocalRedirect(AdminPaths.Articles);
    }

    [HttpPost("eliminar/{id}")]
    [HasPermission(Permission.ArticlesDelete)]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(
        string id,
        [FromServices] ICommandHandler<DeleteArticleCommand, Unit> delete)
    {
        var result = await delete.HandleAsync(new DeleteArticleCommand(id), HttpContext.RequestAborted);
        if (result.IsFailure)
        {
            if (result.Error!.Type == ErrorType.NotFound) return NotFound();
            TempData["Error"] = result.Error.Message;
            return LocalRedirect(AdminPaths.Articles);
        }

        TempData["Success"] = "Artículo eliminado correctamente.";
        return LocalRedirect(AdminPaths.Articles);
    }
}
