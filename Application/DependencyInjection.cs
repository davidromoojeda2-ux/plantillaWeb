using Application.Articles;
using Application.Common;
using Application.Interfaces;
using Application.PublicSite;
using Application.Realtime;
using Application.Services;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Application;

/// <summary>Registro de los servicios de la capa de aplicación.</summary>
public static class DependencyInjection
{
    /// <summary>
    /// Registra los servicios de aplicación. Los puertos que implementan (repositorios, almacenamiento,
    /// IA…) los registra <c>AddInfrastructure</c>; las opciones también, porque se leen de la configuración.
    /// </summary>
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        // Seguridad del contenido editorial
        services.AddScoped<ContentBodySanitizer>();
        services.AddScoped<DocumentValidator>();

        // Servicios de aplicación
        services.AddScoped<IMenuService, MenuService>();
        services.AddScoped<ICategoryService, CategoryService>();
        services.AddScoped<IArticleService, ArticleService>();
        services.AddScoped<ICommentService, CommentService>();
        services.AddScoped<IPageService, PageService>();
        services.AddScoped<ISiteSettingsService, SiteSettingsService>();
        services.AddScoped<IPublicContentReader, PublicContentReader>();

        // Automatización
        services.AddScoped<IAutomationService, ArticleAutomationService>();
        services.AddSingleton<AutomationLiveState>();

        // Casos de uso (ADR-002) y manejadores de eventos de dominio (ADR-003)
        services.TryAddSingleton(TimeProvider.System);
        services.AddScoped<ArticleWriter>();
        services.AddUseCases(typeof(DependencyInjection).Assembly);
        services.AddDomainEventHandlers(typeof(DependencyInjection).Assembly);

        return services;
    }
}
