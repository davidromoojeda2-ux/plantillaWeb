using Application.Articles;
using Application.Common;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using paginaWeb.Areas.Admin.Models;
using paginaWeb.Helpers;

namespace paginaWeb.Areas.Admin.Controllers;

/// <summary>Cambios de enlaces que el usuario confirma desde el editor de artículos.</summary>
[Area("Admin")]
[Authorize]
[Route("admin/articulos")]
public class ArticulosEnlacesController : Controller
{
    [HttpPost("quitar-enlaces")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> QuitarEnlaces(
        [FromBody] ArticleLinkRemovalInput request,
        [FromServices] ICommandHandler<RemoveBrokenLinksCommand, LinkEditResult> removeLinks)
    {
        if (request is null)
            return BadRequest(new { message = "Solicitud no válida." });

        var result = await removeLinks.HandleAsync(
            new RemoveBrokenLinksCommand(request.BlocksJson, request.Urls, request.Confirmed, BaseUri()),
            HttpContext.RequestAborted);

        if (result.IsFailure)
            return this.ToJsonError(result.Error!);

        return Json(new { blocksJson = result.Value.BlocksJson, removed = result.Value.Applied });
    }

    [HttpPost("aplicar-cambios-enlaces")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AplicarCambiosEnlaces(
        [FromBody] ArticleLinkActionsApplyInput request,
        [FromServices] ICommandHandler<ApplyLinkActionsCommand, LinkEditResult> applyLinks)
    {
        if (request is null)
            return BadRequest(new { message = "Solicitud no válida." });

        var actions = (request.Actions ?? [])
            .Where(action => !string.IsNullOrWhiteSpace(action.Url))
            .Select(action => new LinkActionInput(
                (action.Type ?? string.Empty).Trim().ToLowerInvariant(),
                action.Url!.Trim(),
                string.IsNullOrWhiteSpace(action.Replacement) ? null : action.Replacement.Trim()))
            .ToList();

        var result = await applyLinks.HandleAsync(
            new ApplyLinkActionsCommand(request.BlocksJson, actions, request.Confirmed, BaseUri()),
            HttpContext.RequestAborted);

        if (result.IsFailure)
            return this.ToJsonError(result.Error!);

        return Json(new
        {
            blocksJson = result.Value.BlocksJson,
            applied = result.Value.Applied,
            skipped = result.Value.Skipped
        });
    }

    private Uri BaseUri() => new($"{Request.Scheme}://{Request.Host}");
}
