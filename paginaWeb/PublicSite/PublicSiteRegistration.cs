namespace paginaWeb.PublicSite;

/// <summary>Registro del sitio público: contexto de las vistas y caché de salida. El lector público y los casos de uso los registra AddApplication().</summary>
public static class PublicSiteRegistration
{
    public static IServiceCollection AddPublicSite(this IServiceCollection services)
    {
        services.AddScoped<SiteRequestContextFilter>();
        services.Configure<Microsoft.AspNetCore.Mvc.MvcOptions>(options =>
            options.Filters.AddService<SiteRequestContextFilter>());

        services.AddOutputCache(options =>
        {
            options.AddPolicy(PublicOutputCache.PaginaPublica, policy => policy
                .Expire(PublicOutputCache.Duracion)
                .SetVaryByQuery("q", "page")
                .Tag(PublicOutputCache.TagPublico));

            options.AddPolicy(PublicOutputCache.ListadoDeArticulos, policy => policy
                .Expire(PublicOutputCache.Duracion)
                .SetVaryByQuery("q", "page")
                .Tag(PublicOutputCache.TagPublico, PublicOutputCache.TagArticulos));
        });
        services.AddHostedService<OutputCacheInvalidator>();

        return services;
    }
}
