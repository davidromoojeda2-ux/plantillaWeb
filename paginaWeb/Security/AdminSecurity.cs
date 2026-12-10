using System.Threading.RateLimiting;
using Application.Common;
using Application.Exceptions;
using Application.Security;
using Application.Users;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Components.Server.Circuits;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.RateLimiting;

namespace paginaWeb.Security;

/// <summary>Sesión, permisos y límites de peticiones del panel.</summary>
public static class AdminSecurity
{
    public const string LoginPath = "/admin/login";
    public const string LogoutPath = "/admin/logout";
    public const string AccountPath = "/admin/mi-cuenta";
    public const string DeniedPath = "/admin/acceso-denegado";

    public static IServiceCollection AddAdminSecurity(this IServiceCollection services)
    {
        services.AddHttpContextAccessor();
        services.AddScoped<CircuitMarker>();
        services.AddScoped<CircuitHandler>(sp => sp.GetRequiredService<CircuitMarker>());
        services.AddScoped<ICurrentActor, WebCurrentActor>();

        services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
            .AddCookie(options =>
            {
                options.LoginPath = LoginPath;
                options.LogoutPath = LogoutPath;
                options.AccessDeniedPath = DeniedPath;
                options.Cookie.HttpOnly = true;
                options.Cookie.SecurePolicy = CookieSecurePolicy.SameAsRequest;
                options.Cookie.SameSite = SameSiteMode.Strict;
                options.ExpireTimeSpan = TimeSpan.FromHours(8);
                options.SlidingExpiration = true;
                options.Events.OnValidatePrincipal = ValidateSessionAsync;
                options.Events.OnRedirectToAccessDenied = context =>
                {
                    if (context.Request.WantsJson()) return WriteDeniedAsync(context.Response);
                    context.Response.Redirect(DeniedPath);
                    return Task.CompletedTask;
                };
            });

        var authorization = services.AddAuthorizationBuilder();
        foreach (var permission in Enum.GetValues<Permission>())
        {
            authorization.AddPolicy(HasPermissionAttribute.PolicyFor(permission), policy => policy
                .RequireAuthenticatedUser()
                .RequireAssertion(context => context.User.Can(permission)));
        }

        services.AddRateLimiter(limiter => limiter.AddPolicy<string, LoginRateLimit>(LoginRateLimit.Name));
        services.Configure<MvcOptions>(options => options.Filters.Add<PermissionDeniedFilter>());
        return services;
    }

    /// <summary>Con la contraseña pendiente de cambiar solo se puede abrir «Mi cuenta» o salir.</summary>
    public static void UsePendingPasswordRedirect(this WebApplication app) =>
        app.Use((context, next) =>
        {
            var path = context.Request.Path;
            if (!path.StartsWithSegments("/admin")
                || path.StartsWithSegments(AccountPath)
                || path.StartsWithSegments(LogoutPath)
                || !context.User.MustChangePassword())
                return next(context);

            context.Response.Redirect(AccountPath);
            return Task.CompletedTask;
        });

    public static bool WantsJson(this HttpRequest request) =>
        request.Headers.XRequestedWith == "XMLHttpRequest"
        || request.Headers.Accept.ToString().Contains("application/json", StringComparison.OrdinalIgnoreCase)
        || request.HasJsonContentType();

    private static async Task ValidateSessionAsync(CookieValidatePrincipalContext context)
    {
        var getSession = context.HttpContext.RequestServices
            .GetRequiredService<IQueryHandler<GetAdminSessionQuery, AdminSession>>();
        if (context.Principal is { } user
            && (await getSession.HandleAsync(user.ToSessionQuery(), context.HttpContext.RequestAborted)).IsSuccess)
            return;

        context.RejectPrincipal();
        await context.HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
    }

    private static Task WriteDeniedAsync(HttpResponse response)
    {
        response.StatusCode = StatusCodes.Status403Forbidden;
        return response.WriteAsJsonAsync(new { success = false, message = PermissionDeniedException.DefaultMessage });
    }
}

/// <summary>Frena los intentos de acceso desde una misma dirección; el bloqueo por cuenta es aparte.</summary>
public sealed class LoginRateLimit(IConfiguration configuration) : IRateLimiterPolicy<string>
{
    public const string Name = "admin-login";
    private const int DefaultPerMinute = 10;

    private readonly int _perMinute = Math.Max(1, configuration.GetValue("Admin:LoginAttemptsPerMinute", DefaultPerMinute));

    public Func<OnRejectedContext, CancellationToken, ValueTask>? OnRejected { get; } = async (context, ct) =>
    {
        context.HttpContext.Response.ContentType = "text/plain; charset=utf-8";
        await context.HttpContext.Response.WriteAsync("Demasiados intentos. Espera un minuto y vuelve a probar.", ct);
    };

    public RateLimitPartition<string> GetPartition(HttpContext httpContext) =>
        RateLimitPartition.GetFixedWindowLimiter(
            httpContext.Connection.RemoteIpAddress?.ToString() ?? string.Empty,
            _ => new FixedWindowRateLimiterOptions { PermitLimit = _perMinute, Window = TimeSpan.FromMinutes(1) });
}

/// <summary>Traduce el permiso denegado por un servicio a la misma respuesta que da una política.</summary>
public sealed class PermissionDeniedFilter : IExceptionFilter
{
    public void OnException(ExceptionContext context)
    {
        if (context.Exception is not PermissionDeniedException) return;
        // Forbid pasa por OnRedirectToAccessDenied: JSON con 403 o la página de acceso denegado.
        context.Result = new ForbidResult(CookieAuthenticationDefaults.AuthenticationScheme);
        context.ExceptionHandled = true;
    }
}
