using Application.Advertising;
using Application.Articles;
using Application.Common;
using Application.Interfaces;
using Application.PublicSite;
using Application.Realtime;
using Application.Redirects;
using Application.Security;
using Application.Services;
using Application.Users;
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

        // Permisos y auditoría. La web sustituye ICurrentActor por el de la sesión.
        services.AddScoped<SystemExecution>();
        services.TryAddScoped<ICurrentActor, BackgroundActor>();
        services.AddScoped<IAuditTrail, AuditTrail>();
        services.AddScoped<AccessGuard>();
        services.AddScoped<PasswordCheck>();
        services.AddScoped<IRedirectRegistrar, RedirectRegistrar>();

        // Servicios de aplicación
        services.AddScoped<IMenuService, MenuService>();
        services.AddGuarded<ICategoryService, CategoryService, GuardedCategoryService>();
        services.AddScoped<IArticleService, ArticleService>();
        services.AddGuarded<ICommentService, CommentService, GuardedCommentService>();
        services.AddGuarded<IPageService, PageService, GuardedPageService>();
        services.AddGuarded<ISiteSettingsService, SiteSettingsService, GuardedSiteSettingsService>();
        services.AddScoped<IPublicContentReader, PublicContentReader>();
        services.AddSingleton<IAdvertisingReader, AdvertisingReader>();

        // Automatización
        services.AddGuarded<IAutomationService, ArticleAutomationService, GuardedAutomationService>();
        services.AddSingleton<AutomationLiveState>();

        // Casos de uso (ADR-002) y manejadores de eventos de dominio (ADR-003)
        services.TryAddSingleton(TimeProvider.System);
        services.AddScoped<ArticleWriter>();
        services.AddScoped<Application.Seo.SeoAnalysis>();
        services.AddScoped<ArticleFormOptionsProvider>();
        services.AddScoped<Application.History.ContentHistory>();
        services.AddScoped<Application.History.VersionedContentAccess>();
        services.AddScoped<Application.Authors.EditorialSignature>();
        services.AddSingleton<Application.Solar.SolarCalculatorAvailability>();
        services.AddSingleton<Application.Solar.SolarFiguresReader>();
        services.AddSingleton<Application.Solar.ISolarFiguresReader>(sp => sp.GetRequiredService<Application.Solar.SolarFiguresReader>());
        services.AddSingleton<Application.Solar.ISolarParametersSource>(sp => sp.GetRequiredService<Application.Solar.SolarFiguresReader>());
        services.AddScoped<Application.Solar.SolarFiguresWorkbench>();
        services.AddUseCases(typeof(DependencyInjection).Assembly);
        services.AddDomainEventHandlers(typeof(DependencyInjection).Assembly);

        return services;
    }

    private static void AddGuarded<TService, TImplementation, TGuard>(this IServiceCollection services)
        where TService : class
        where TImplementation : class, TService
        where TGuard : class, TService
    {
        services.AddScoped<TImplementation>();
        services.AddScoped<TService, TGuard>();
    }
}
