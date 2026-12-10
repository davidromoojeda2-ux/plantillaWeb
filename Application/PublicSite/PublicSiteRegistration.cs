using Application.Common;
using Microsoft.Extensions.DependencyInjection;

namespace Application.PublicSite;

/// <summary>Registro de la lectura pública y de los casos de uso del sitio público.</summary>
public static class PublicSiteRegistration
{
    public static IServiceCollection AddPublicSiteReading(this IServiceCollection services)
    {
        services.AddScoped<IPublicContentReader, PublicContentReader>();

        // La fase 2 registra todos los casos de uso en AddApplication(); hasta entonces se registran aquí.
        // Si ya están, no se repiten.
        if (!services.Any(d => d.ServiceType == typeof(IQueryHandler<GetHomePageQuery, HomePageData>)))
            services.AddUseCases(typeof(PublicSiteRegistration).Assembly);

        return services;
    }
}
