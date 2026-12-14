using System.Globalization;
using Microsoft.AspNetCore.OutputCaching;
using paginaWeb.Models.Category;
using paginaWeb.Models.Publicaciones;

namespace paginaWeb.PublicSite;

/// <summary>Registro del sitio público: contexto de las vistas y caché de salida. El lector público y los casos de uso los registra AddApplication().</summary>
public static class PublicSiteRegistration
{
    public static IServiceCollection AddPublicSite(this IServiceCollection services)
    {
        services.AddScoped<SiteRequestContextFilter>();
        services.Configure<Microsoft.AspNetCore.Mvc.MvcOptions>(options =>
        {
            options.Filters.AddService<SiteRequestContextFilter>();
            options.Conventions.Add(new HeadEnRutasPublicas());
        });

        services.AddOutputCache(options =>
        {
            // Cada versión de la publicidad tiene sus páginas: un cambio se ve al momento y no hay que vaciar nada.
            options.AddPolicy(PublicOutputCache.PaginaPublica, policy => policy
                .VaryByAdvertising()
                .Expire(PublicOutputCache.Duracion)
                .SetVaryByQuery("q", "page")
                .Tag(PublicOutputCache.TagPublico));

            options.AddPolicy(PublicOutputCache.ListadoDeArticulos, policy => policy
                .VaryByAdvertising()
                .Expire(PublicOutputCache.Duracion)
                .SetVaryByQuery("q", "page", PublicacionesPageViewModel.CategoryKey, ArticleListOrderQuery.Key)
                .Tag(PublicOutputCache.TagPublico, PublicOutputCache.TagArticulos));
        });
        services.AddHostedService<OutputCacheInvalidator>();

        return services;
    }

    private static OutputCachePolicyBuilder VaryByAdvertising(this OutputCachePolicyBuilder policy) =>
        policy.VaryByValue(async (context, _) =>
            KeyValuePair.Create("publicidad", (await context.GetAdvertisingAsync()).Number.ToString(CultureInfo.InvariantCulture)));
}
