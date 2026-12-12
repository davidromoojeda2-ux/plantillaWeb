using System.Security.Claims;
using Application.Security;
using Application.Users;
using Domain.Entities;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;

namespace paginaWeb.Security;

/// <summary>Datos de la sesión del panel dentro de la cookie y su traducción a permisos.</summary>
public static class AdminIdentity
{
    private const string StampClaim = "sello";
    private const string DisplayNameClaim = "nombre";
    private const string MustChangePasswordClaim = "cambiar_contrasena";

    public static ClaimsPrincipal ToPrincipal(this AdminSession session)
    {
        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, session.UserId),
            new(ClaimTypes.Name, session.Username),
            new(DisplayNameClaim, session.DisplayName),
            new(ClaimTypes.Role, session.Role.ToString()),
            new(StampClaim, session.SecurityStamp)
        };
        if (session.MustChangePassword) claims.Add(new Claim(MustChangePasswordClaim, "1"));

        return new ClaimsPrincipal(new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme));
    }

    /// <summary>
    /// Actor de una sesión ya validada en esta petición. Las cookies de antes de los roles no llevan sello y
    /// no dan ningún permiso.
    /// </summary>
    public static Actor ToActor(this ClaimsPrincipal user) =>
        user.Identity is { IsAuthenticated: true, AuthenticationType: CookieAuthenticationDefaults.AuthenticationScheme }
        && user.FindFirstValue(ClaimTypes.NameIdentifier) is { } id
        && user.FindFirstValue(StampClaim) is { } stamp
        && Enum.TryParse<AdminRole>(user.FindFirstValue(ClaimTypes.Role), out var role)
            ? new AdminSession(id, user.Identity.Name ?? string.Empty, string.Empty, role, stamp, user.MustChangePassword()).ToActor()
            : Actor.Anonymous;

    public static bool Can(this ClaimsPrincipal user, Permission permission) => user.ToActor().Can(permission);

    public static bool MustChangePassword(this ClaimsPrincipal user) => user.HasClaim(c => c.Type == MustChangePasswordClaim);

    public static string DisplayName(this ClaimsPrincipal user) =>
        user.FindFirstValue(DisplayNameClaim) is { Length: > 0 } name ? name : user.Identity?.Name ?? string.Empty;

    public static string RoleLabel(this ClaimsPrincipal user) => user.FindFirstValue(ClaimTypes.Role) ?? string.Empty;

    /// <summary>Consulta que comprueba la sesión contra la base.</summary>
    public static GetAdminSessionQuery ToSessionQuery(this ClaimsPrincipal user) =>
        new(user.FindFirstValue(ClaimTypes.NameIdentifier), user.FindFirstValue(StampClaim));

    public static Task SignInAdminAsync(this HttpContext context, AdminSession session, bool persistent) =>
        context.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, session.ToPrincipal(), new AuthenticationProperties
        {
            IsPersistent = persistent,
            ExpiresUtc = DateTimeOffset.UtcNow.Add(persistent ? TimeSpan.FromDays(7) : TimeSpan.FromHours(8))
        });
}
