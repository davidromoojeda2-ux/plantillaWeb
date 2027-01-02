using Microsoft.AspNetCore.HttpsPolicy;

namespace paginaWeb.Security;

/// <summary>
/// Cabeceras de seguridad de todas las respuestas: páginas, archivos, errores y redirecciones.
/// Qué hace cada una y cómo cambiarla: <c>docs/operacion/cabeceras-seguridad.md</c>.
/// </summary>
public static class SecurityHeaders
{
    /// <summary>Segundos que el navegador recuerda que el sitio solo va por HTTPS. Se sube por fases.</summary>
    public const string HstsMaxAgeKey = "Hsts:MaxAgeSeconds";
    private const int InitialHstsMaxAge = 300;

    /// <summary>Solo el propio sitio puede mostrar sus páginas en un marco.</summary>
    private const string FrameAncestors = "frame-ancestors 'self'";

    /// <summary>
    /// La ubicación la usa la calculadora solar. Lo que necesitan los anuncios y YouTube (reproducción automática,
    /// pantalla completa…) no se nombra: conserva el valor del navegador.
    /// </summary>
    private const string Permissions =
        "geolocation=(self), camera=(), microphone=(), display-capture=(), payment=(), usb=(), serial=(), hid=(), midi=()";

    /// <summary>
    /// Política del panel. Solo informa en la consola del navegador: falta probar cada pantalla con datos reales.
    /// Las imágenes admiten cualquier HTTPS porque el dominio de R2 depende de la configuración.
    /// </summary>
    private const string AdminReportOnlyPolicy =
        "default-src 'self'; script-src 'self' 'unsafe-inline'; style-src 'self' 'unsafe-inline' https://fonts.googleapis.com; " +
        "font-src 'self' https://fonts.gstatic.com; img-src 'self' data: blob: https:; connect-src 'self'; " +
        "object-src 'none'; base-uri 'self'; form-action 'self'";

    /// <summary>Sin subdominios ni <c>preload</c>: afectarían a servicios que no son este sitio.</summary>
    public static IServiceCollection AddStrictTransportSecurity(this IServiceCollection services, IConfiguration configuration) =>
        services.Configure<HstsOptions>(options =>
        {
            options.MaxAge = TimeSpan.FromSeconds(configuration.GetValue(HstsMaxAgeKey, InitialHstsMaxAge));
            options.IncludeSubDomains = false;
            options.Preload = false;
        });

    /// <summary>
    /// Va el primero del pipeline. Escribe justo antes de enviar la respuesta: la página de error borra las cabeceras
    /// puestas antes, y así también se ve la CSP que haya puesto <c>PublicCsp</c>.
    /// </summary>
    public static void UseSecurityHeaders(this WebApplication app) => app.Use((context, next) =>
    {
        context.Response.OnStarting(static state =>
        {
            Write((HttpContext)state);
            return Task.CompletedTask;
        }, context);
        return next(context);
    });

    private static void Write(HttpContext context)
    {
        var headers = context.Response.Headers;
        headers.XContentTypeOptions = "nosniff";
        headers["Referrer-Policy"] = "strict-origin-when-cross-origin";
        headers["Permissions-Policy"] = Permissions;
        headers.XFrameOptions = "SAMEORIGIN"; // navegadores sin frame-ancestors

        // En la política aplicada: los navegadores ignoran frame-ancestors en Report-Only.
        var policy = headers.ContentSecurityPolicy.ToString();
        headers.ContentSecurityPolicy = policy.Length == 0 ? FrameAncestors : $"{policy}; {FrameAncestors}";

        if (context.Request.Path.StartsWithSegments("/admin")
            && context.Response.ContentType?.StartsWith("text/html", StringComparison.OrdinalIgnoreCase) == true)
            headers.ContentSecurityPolicyReportOnly = AdminReportOnlyPolicy;
    }
}
