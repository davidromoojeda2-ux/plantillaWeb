using Application.Common;
using Application.Users;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using paginaWeb.Areas.Admin.Models;
using paginaWeb.Helpers;
using paginaWeb.Security;

namespace paginaWeb.Areas.Admin.Controllers;

/// <summary>Cambio de la contraseña propia. Es MVC y no Blazor porque debe emitir la cookie nueva.</summary>
[Area("Admin")]
[Authorize]
[Route("admin/mi-cuenta")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class MiCuentaController : Controller
{
    [HttpGet("")]
    public IActionResult Index() => View(new ChangePasswordViewModel());

    [HttpPost("")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Index(
        ChangePasswordViewModel model,
        [FromServices] ICommandHandler<ChangeOwnPasswordCommand, AdminSession> change)
    {
        if (!ModelState.IsValid) return View(model);

        var result = await change.HandleAsync(
            new ChangeOwnPasswordCommand(model.CurrentPassword, model.NewPassword), HttpContext.RequestAborted);
        if (result.IsFailure)
        {
            ModelState.AddError(result.Error!);
            return View(model);
        }

        // El cambio invalida todas las sesiones; esta recibe una cookie nueva y las demás se cierran.
        var current = await HttpContext.AuthenticateAsync();
        await HttpContext.SignInAdminAsync(result.Value, current.Properties?.IsPersistent == true);
        TempData["Success"] = "Contraseña cambiada. Se han cerrado tus otras sesiones.";
        return RedirectToAction("Index", "Dashboard", new { area = "Admin" });
    }
}
