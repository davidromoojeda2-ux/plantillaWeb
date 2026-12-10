using System.Threading.RateLimiting;
using Application.Solar;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.Options;

namespace paginaWeb.PublicSite;

/// <summary>Registro de la calculadora solar pública. Ver docs/operacion/calculadora-solar.md.</summary>
public static class SolarCalculatorRegistration
{
    public static IServiceCollection AddSolarCalculator(
        this IServiceCollection services, IConfiguration configuration, IHostEnvironment environment)
    {
        services.Configure<SolarCalculatorOptions>(configuration.GetSection(SolarCalculatorOptions.SectionName));
        // Sin firma no se publica: ninguna variable de entorno puede saltárselo en producción (ADR-011).
        if (environment.IsProduction())
            services.PostConfigure<SolarCalculatorOptions>(options => options.RequireReview = true);

        services.AddRateLimiter(limiter => limiter.AddPolicy<string, SolarCalculatorRateLimit>(SolarCalculatorRateLimit.Name));
        return services;
    }

    /// <summary>Deja escrito por qué la página da 404 si está encendida y nadie ha firmado las cifras.</summary>
    public static void WarnIfSolarCalculatorIsUnsigned(this WebApplication app)
    {
        var options = app.Services.GetRequiredService<IOptions<SolarCalculatorOptions>>().Value;
        if (options.Enabled && !app.Services.GetRequiredService<SolarCalculatorAvailability>().Current.IsAvailable)
            app.Logger.LogWarning("La calculadora solar está encendida, pero nadie ha firmado sus cifras: responde 404.");
    }
}

/// <summary>Limita las estimaciones por dirección IP, que solo se guarda en memoria durante la ventana de un minuto.</summary>
public sealed class SolarCalculatorRateLimit(IOptions<SolarCalculatorOptions> options) : IRateLimiterPolicy<string>
{
    public const string Name = "calculadora-solar";

    public Func<OnRejectedContext, CancellationToken, ValueTask>? OnRejected { get; } = async (context, ct) =>
    {
        var response = context.HttpContext.Response;
        response.StatusCode = StatusCodes.Status429TooManyRequests;
        await response.WriteAsJsonAsync(
            new ProblemDetails { Status = response.StatusCode, Title = "Has hecho muchos cálculos seguidos. Espera un minuto y vuelve a probar." },
            options: null, contentType: "application/problem+json", ct);
    };

    public RateLimitPartition<string> GetPartition(HttpContext httpContext) =>
        RateLimitPartition.GetFixedWindowLimiter(
            httpContext.Connection.RemoteIpAddress?.ToString() ?? string.Empty,
            _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = Math.Max(1, options.Value.EstimatesPerMinute),
                Window = TimeSpan.FromMinutes(1)
            });
}

/// <summary>Rechaza con 413 los cuerpos grandes antes de leerlos; si no declaran su tamaño, Kestrel corta al llegar al tope.</summary>
[AttributeUsage(AttributeTargets.Method)]
public sealed class MaxBodyAttribute(long bytes) : Attribute, IResourceFilter
{
    public void OnResourceExecuting(ResourceExecutingContext context)
    {
        if (context.HttpContext.Request.ContentLength is not { } length || length <= bytes)
        {
            if (context.HttpContext.Features.Get<IHttpMaxRequestBodySizeFeature>() is { IsReadOnly: false } limit)
                limit.MaxRequestBodySize = bytes;
            return;
        }

        context.Result = new ObjectResult(new ProblemDetails
        {
            Status = StatusCodes.Status413PayloadTooLarge,
            Title = "La petición es demasiado grande."
        });
    }

    public void OnResourceExecuted(ResourceExecutedContext context) { }
}
