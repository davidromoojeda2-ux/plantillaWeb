using Application.Exceptions;
using Application.Security;
using Application.Services;
using Domain.Exceptions;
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
    private readonly IPageService _pageService;

    public SeccionesController(IPageService pageService)
    {
        _pageService = pageService;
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

        try
        {
            // El orden no se pide en el formulario: se asigna al final.
            var pages = await _pageService.GetAllAsync();
            model.Order = pages.Count == 0 ? 1 : pages.Max(p => p.Order) + 1;

            await _pageService.CreateAsync(model.ToDto(blocks));
            TempData["Success"] = "Página informativa creada correctamente.";
            return LocalRedirect(AdminPaths.Pages);
        }
        catch (DomainValidationException ex)
        {
            ModelState.AddModelError(ex.PropertyName ?? string.Empty, ex.Message);
            return View(model);
        }
        catch (ConflictException ex)
        {
            ModelState.AddModelError(ex.PropertyName ?? string.Empty, ex.Message);
            return View(model);
        }
    }

    [HttpGet("editar/{id}")]
    public async Task<IActionResult> Edit(string id)
    {
        var page = await _pageService.GetByIdAsync(id);
        if (page is null) return NotFound();

        var model = PageFormViewModel.FromDto(page);

        ViewBag.PageId = id;
        return View(model);
    }

    [HttpPost("editar/{id}")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(string id, PageFormViewModel model)
    {
        ContentBlockFormHelper.TryParse(model.BlocksJson, ModelState, out var blocks);

        if (!ModelState.IsValid)
        {
            ViewBag.PageId = id;
            return View(model);
        }

        try
        {
            await _pageService.UpdateAsync(id, model.ToDto(blocks));
            TempData["Success"] = "Página informativa actualizada.";
            return LocalRedirect(AdminPaths.Pages);
        }
        catch (DomainValidationException ex)
        {
            ModelState.AddModelError(ex.PropertyName ?? string.Empty, ex.Message);
            ViewBag.PageId = id;
            return View(model);
        }
        catch (ConflictException ex)
        {
            ModelState.AddModelError(ex.PropertyName ?? string.Empty, ex.Message);
            ViewBag.PageId = id;
            return View(model);
        }
        catch (NotFoundException)
        {
            return NotFound();
        }
    }
}
