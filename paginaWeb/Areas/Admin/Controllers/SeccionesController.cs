using Application.Common;
using Application.DTOs;
using Application.Pages;
using Application.Security;
using Microsoft.AspNetCore.Mvc;
using paginaWeb.Areas.Admin.Models;
using paginaWeb.Helpers;
using paginaWeb.Security;

namespace paginaWeb.Areas.Admin.Controllers;

[Area("Admin")]
[HasPermission(Permission.PagesManage)]
[Route("admin/secciones")]
public class SeccionesController : Controller
{
    private readonly ICommandHandler<SavePageCommand, PageResponseDto> _save;
    private readonly IQueryHandler<GetPageForEditQuery, PageForEdit> _getForEdit;

    public SeccionesController(
        ICommandHandler<SavePageCommand, PageResponseDto> save,
        IQueryHandler<GetPageForEditQuery, PageForEdit> getForEdit)
    {
        _save = save;
        _getForEdit = getForEdit;
    }

    [HttpGet("nueva")]
    public IActionResult Create()
    {
        return View(new PageFormViewModel { Order = 0, ShowInFooter = true });
    }

    [HttpPost("nueva")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(PageFormViewModel model)
    {
        ContentBlockFormHelper.TryParse(model.BlocksJson, ModelState, out var blocks);

        if (!ModelState.IsValid)
            return View(model);

        var result = await _save.HandleAsync(new SavePageCommand(null, model.ToDto(blocks)), HttpContext.RequestAborted);
        if (result.IsFailure)
        {
            ModelState.AddError(result.Error!);
            return View(model);
        }

        TempData["Success"] = "Página informativa creada correctamente.";
        return LocalRedirect(AdminPaths.Pages);
    }

    [HttpGet("editar/{id}")]
    public async Task<IActionResult> Edit(string id)
    {
        var page = await _getForEdit.HandleAsync(new GetPageForEditQuery(id), HttpContext.RequestAborted);
        if (page.IsFailure) return NotFound();

        var model = PageFormViewModel.FromDto(page.Value.Page);

        ViewBag.PageId = id;
        return View(model);
    }

    [HttpPost("editar/{id}")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(string id, PageFormViewModel model)
    {
        ContentBlockFormHelper.TryParse(model.BlocksJson, ModelState, out var blocks);

        if (ModelState.IsValid)
        {
            var result = await _save.HandleAsync(new SavePageCommand(id, model.ToDto(blocks)), HttpContext.RequestAborted);
            if (result.IsSuccess)
            {
                TempData["Success"] = "Página informativa actualizada.";
                return LocalRedirect(AdminPaths.Pages);
            }

            if (result.Error!.Type == ErrorType.NotFound) return NotFound();
            ModelState.AddError(result.Error);
        }

        ViewBag.PageId = id;
        return View(model);
    }
}
