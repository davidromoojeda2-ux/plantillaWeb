using Application.PublicSite;

namespace paginaWeb.PublicSite;

/// <summary>Registro del sitio público: lectura y contexto de las vistas.</summary>
public static class PublicSiteRegistration
{
    public static IServiceCollection AddPublicSite(this IServiceCollection services)
    {
        services.AddPublicSiteReading();

        services.AddScoped<SiteRequestContextFilter>();
        services.Configure<Microsoft.AspNetCore.Mvc.MvcOptions>(options =>
            options.Filters.AddService<SiteRequestContextFilter>());

        return services;
    }
}
