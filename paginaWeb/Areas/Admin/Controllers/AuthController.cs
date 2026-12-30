using Application.Common;
using Application.Users;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using paginaWeb.Areas.Admin.Models;
using paginaWeb.Helpers;
using paginaWeb.Security;

namespace paginaWeb.Areas.Admin.Controllers;

[Area("Admin")]
public class AuthController : Controller
{
    /// <summary>Se acaba de salir: la página de acceso borra del navegador lo privado que quedó sin guardar.</summary>
    public const string SignedOut = "SignedOut";

    private const string SignOutPath = "/admin/logout";

    [HttpGet]
    [AllowAnonymous]
    [Route("admin/login")]
    public IActionResult Login(string? returnUrl = null)
    {
        if (User.Identity?.IsAuthenticated == true)
            return LocalRedirect(AdminPaths.Home);

        // Pulsar «Salir» con la sesión ya cerrada pide la contraseña y volver a la salida: también es salir.
        var lateSignOut = string.Equals(returnUrl, SignOutPath, StringComparison.OrdinalIgnoreCase);
        ViewData[SignedOut] = lateSignOut || TempData[SignedOut] is true;
        ViewData["ReturnUrl"] = lateSignOut ? null : returnUrl;
        return View();
    }

    [HttpPost]
    [AllowAnonymous]
    [ValidateAntiForgeryToken]
    [EnableRateLimiting(LoginRateLimit.Name)]
    [Route("admin/login")]
    public async Task<IActionResult> Login(
        LoginViewModel model, [FromServices] ICommandHandler<SignInCommand, AdminSession> signIn, string? returnUrl = null)
    {
        ViewData["ReturnUrl"] = returnUrl;
        if (!ModelState.IsValid) return View(model);

        var result = await signIn.HandleAsync(new SignInCommand(model.Username, model.Password), HttpContext.RequestAborted);
        if (result.IsFailure)
        {
            ModelState.AddModelError(string.Empty, result.Error!.Message);
            return View(model);
        }

        var session = result.Value;
        await HttpContext.SignInAdminAsync(session, model.RememberMe);
        if (session.MustChangePassword)
            return Redirect(AdminSecurity.AccountPath);

        TempData["WelcomeUser"] = session.DisplayName.Length > 0 ? session.DisplayName : session.Username;
        TempData["WelcomeGreeting"] = PortalTime.ToPortal(DateTime.UtcNow).Hour switch
        {
            >= 5 and < 12 => "Buenos días",
            >= 12 and < 19 => "Buenas tardes",
            _ => "Buenas noches"
        };

        return !string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl)
            ? Redirect(returnUrl)
            : LocalRedirect(AdminPaths.Home);
    }

    [HttpGet]
    [Authorize]
    [Route("admin/acceso-denegado")]
    public IActionResult AccessDenied()
    {
        Response.StatusCode = StatusCodes.Status403Forbidden;
        return View();
    }

    [HttpPost]
    [Authorize]
    [ValidateAntiForgeryToken]
    [Route("admin/logout")]
    public async Task<IActionResult> Logout([FromServices] ICommandHandler<SignOutCommand, Unit> signOut)
    {
        // Borrar la cookie no basta: una copia seguiría valiendo hasta caducar. Se renueva el sello de la cuenta,
        // aunque el navegador corte la petición, y eso cierra también las demás sesiones de la persona.
        await signOut.HandleAsync(new SignOutCommand(), CancellationToken.None);
        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        TempData[SignedOut] = true;
        return RedirectToAction("Login", "Auth", new { area = "Admin" });
    }
}
