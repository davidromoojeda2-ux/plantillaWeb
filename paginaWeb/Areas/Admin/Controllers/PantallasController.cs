using Application.Common;
using Application.History;
using Application.Security;
using Domain.Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using paginaWeb.Components.Admin;
using paginaWeb.Security;

namespace paginaWeb.Areas.Admin.Controllers;

/// <summary>Pantallas hechas enteras en Blazor (ADR-006): la vista solo pone el marco y el componente.</summary>
[Area("Admin")]
public sealed class PantallasController : Controller
{
    [HttpGet("admin/usuarios")]
    [HasPermission(Permission.UsersManage)]
    public IActionResult Usuarios() => Screen("Usuarios", typeof(UserList));

    [HttpGet("admin/auditoria")]
    [HasPermission(Permission.AuditView)]
    public IActionResult Auditoria() => Screen("Auditoría", typeof(AuditLog));

    [HttpGet("admin/claves-api")]
    [HasPermission(Permission.ApiKeysManage)]
    public IActionResult ClavesApi() => Screen("Claves de API", typeof(ApiKeyList));

    [HttpGet("admin/redirecciones")]
    [HasPermission(Permission.RedirectsManage)]
    public IActionResult Redirecciones() => Screen("Redirecciones", typeof(RedirectList));

    [HttpGet("admin/publicidad")]
    [HasPermission(Permission.AdvertisingManage)]
    public IActionResult Publicidad() => Screen("Publicidad y scripts", typeof(AdvertisingManager));

    [HttpGet("admin/autores")]
    [HasPermission(Permission.AuthorsManage)]
    public IActionResult Autores() => Screen("Autores", typeof(AuthorList));

    [HttpGet("admin/articulos/{id}/historial")]
    [Authorize]
    public Task<IActionResult> HistorialArticulo(
        string id, [FromServices] IQueryHandler<GetContentHistoryQuery, ContentHistoryView> history) =>
        HistorialAsync(VersionedContent.Articulo, id, history);

    [HttpGet("admin/secciones/{id}/historial")]
    [HasPermission(Permission.PagesManage)]
    public Task<IActionResult> HistorialPagina(
        string id, [FromServices] IQueryHandler<GetContentHistoryQuery, ContentHistoryView> history) =>
        HistorialAsync(VersionedContent.Pagina, id, history);

    /// <summary>Quien puede ver el historial depende del contenido: lo decide la consulta.</summary>
    private async Task<IActionResult> HistorialAsync(
        VersionedContent kind, string id, IQueryHandler<GetContentHistoryQuery, ContentHistoryView> history)
    {
        var result = await history.HandleAsync(new GetContentHistoryQuery(kind, id), HttpContext.RequestAborted);
        if (result.IsFailure)
            return result.Error!.Type == ErrorType.NotFound ? NotFound() : Forbid();

        return Screen("Historial de versiones", typeof(VersionHistory), new Dictionary<string, object>
        {
            [nameof(VersionHistory.Kind)] = kind,
            [nameof(VersionHistory.ContentId)] = id
        });
    }

    private ViewResult Screen(string title, Type component, Dictionary<string, object>? parameters = null)
    {
        ViewData["Title"] = title;
        ViewData["ComponentParameters"] = parameters ?? [];
        return View("Pantalla", component);
    }
}
