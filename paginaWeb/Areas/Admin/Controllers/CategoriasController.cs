using Application.Categories;
using Application.Common;
using Application.DTOs;
using Application.Security;
using Application.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using paginaWeb.Helpers;
using paginaWeb.Security;

namespace paginaWeb.Areas.Admin.Controllers;

/// <summary>
/// Categorías para la ventana de gestión del formulario de artículos. La pantalla es el componente
/// <see cref="Components.Admin.CategoryTree"/>.
/// </summary>
[Area("Admin")]
[Authorize]
[Route("admin/categorias")]
public class CategoriasController : Controller
{
    [HttpGet("listado")]
    public async Task<IActionResult> List([FromServices] ICategoryService categories) =>
        Json((await categories.GetAllAsync()).Select(ToJson));

    [HttpPost("guardar")]
    [HasPermission(Permission.CategoriesManage)]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Save(
        [FromBody] CategorySaveRequest? request,
        [FromServices] ICommandHandler<SaveCategoryCommand, CategoryResponseDto> save)
    {
        if (request is null)
            return BadRequest(new { message = "Solicitud no válida." });

        var id = string.IsNullOrWhiteSpace(request.Id) ? null : request.Id;
        var result = await save.HandleAsync(new SaveCategoryCommand(id, new CategoryDto
        {
            Name = request.Name ?? string.Empty,
            ParentId = request.ParentId,
            Description = request.Description,
            MenuGroup = request.MenuGroup,
            MenuText = request.MenuText,
            Order = request.Order,
            ShowInMenu = request.ShowInMenu,
            IsActive = request.IsActive
        }), HttpContext.RequestAborted);

        return result.IsFailure
            ? this.ToJsonError(result.Error!)
            : Json(new { success = true, category = ToJson(result.Value) });
    }

    /// <summary>Elimina una categoría con sus subcategorías.</summary>
    [HttpPost("eliminar-ajax/{id}")]
    [HasPermission(Permission.CategoriesManage)]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(string id, [FromServices] ICommandHandler<DeleteCategoryCommand, int> delete)
    {
        var result = await delete.HandleAsync(new DeleteCategoryCommand(id), HttpContext.RequestAborted);
        return result.IsFailure
            ? this.ToJsonError(result.Error!)
            : Json(new { success = true, deletedChildren = result.Value });
    }

    private static object ToJson(CategoryResponseDto category) => new
    {
        id = category.Id,
        parentId = category.ParentId,
        name = category.Name,
        slug = category.Slug,
        description = category.Description,
        menuGroup = category.MenuGroup,
        menuText = category.MenuText,
        order = category.Order,
        showInMenu = category.ShowInMenu,
        isActive = category.IsActive
    };
}

public class CategorySaveRequest
{
    public string? Id { get; set; }
    public string? Name { get; set; }
    public string? ParentId { get; set; }
    public string? Description { get; set; }
    public string? MenuGroup { get; set; }
    public string? MenuText { get; set; }
    public int Order { get; set; }
    public bool ShowInMenu { get; set; } = true;
    public bool IsActive { get; set; } = true;
}
