using Application.Agents;
using Application.Automation;
using Application.Common;
using Application.Configuration;
using Application.Interfaces;
using Application.Realtime;
using Application.Security;
using Application.Services;
using Application.Solar;
using Infrastructure.Agents;
using Infrastructure.Ai;
using Infrastructure.Auth;
using Infrastructure.BackgroundJobs;
using Infrastructure.Balances;
using Infrastructure.Images;
using Infrastructure.Links;
using Infrastructure.Persistence;
using Infrastructure.Repositories;
using Infrastructure.Security;
using Infrastructure.Serper;
using Infrastructure.Solar;
using Infrastructure.Solar.Report;
using Infrastructure.Storage;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace Infrastructure;

/// <summary>Registro de los adaptadores de salida (MongoDB, almacenamiento, IA, Serper…).</summary>
public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        // Opciones leídas de la configuración
        services.Configure<MongoDbSettings>(configuration.GetSection("MongoDB"));
        services.Configure<ContentSecurityOptions>(options =>
        {
            configuration.GetSection(ContentSecurityOptions.SectionName).Bind(options);
            options.SiteBaseUrl ??= configuration["Site:BaseUrl"];
        });
        services.Configure<DocumentsOptions>(configuration.GetSection(DocumentsOptions.SectionName));
        services.Configure<ImagesOptions>(configuration.GetSection(ImagesOptions.SectionName));

        // Caché en memoria de los servicios de aplicación (menú, ajustes). La web también la registra;
        // aquí garantiza que cualquier proceso (el worker) la tenga.
        services.AddMemoryCache();

        // MongoDB y su comprobación de salud (/health/ready)
        services.AddSingleton<MongoDbContext>();

        // Outbox de eventos de dominio (ADR-003); el despachador se añade con AddOutboxDispatcher().
        services.AddSingleton<OutboxSignal>();
        services.AddScoped<IDomainEventPublisher, MongoOutbox>();

        // Bloqueo de la automatización compartido por la web y el worker (ADR-004).
        services.AddSingleton<IAutomationRunLock, MongoAutomationRunLock>();
        services.AddHealthChecks()
            .AddCheck<MongoDbHealthCheck>("mongodb", tags: ["ready"]);

        // Repositorios
        services.AddScoped<ICategoryRepository, CategoryRepository>();
        services.AddScoped<IArticleRepository, ArticleRepository>();
        services.AddScoped<ICommentRepository, CommentRepository>();
        services.AddScoped<IVisitorRepository, VisitorRepository>();
        services.AddScoped<IInformativePageRepository, InformativePageRepository>();
        services.AddScoped<IImageMetadataRepository, ImageMetadataRepository>();
        services.AddScoped<IDocumentRepository, DocumentRepository>();
        services.AddScoped<IAdminUserRepository, AdminUserRepository>();
        services.AddScoped<IAutomationStateRepository, AutomationStateRepository>();
        services.AddScoped<ISiteSettingsRepository, SiteSettingsRepository>();
        services.AddScoped<IApiKeyRepository, ApiKeyRepository>();
        services.AddScoped<IAuditRepository, AuditRepository>();
        services.AddScoped<IRedirectRepository, RedirectRepository>();
        services.AddScoped<IAdvertisingRepository, AdvertisingRepository>();
        services.AddScoped<ISolarFigureRepository, SolarFigureRepository>();
        services.AddScoped<IContentVersionRepository, ContentVersionRepository>();
        services.AddScoped<IAuthorRepository, AuthorRepository>();
        services.AddScoped<Application.Media.IMediaUsageSource, Infrastructure.Media.MediaUsageSource>();

        // Seguridad y autenticación
        services.AddSingleton<IHtmlSanitizer, GanssHtmlSanitizer>();
        services.AddSingleton<IPasswordHasher, BCryptPasswordHasher>();

        // Almacenamiento y procesado de imágenes
        services.AddScoped<LocalStorage>();
        services.AddScoped<S3Storage>();
        services.AddScoped<CloudflareR2Storage>();
        services.AddScoped<IImageStorage>(sp => sp.GetRequiredService<S3Storage>());
        services.AddSingleton<IImageProcessor, MagickImageProcessor>();
        services.AddScoped<ImageService>();
        services.AddScoped<IImageService>(sp =>
            new GuardedImageService(
                sp.GetRequiredService<ImageService>(), sp.GetRequiredService<AccessGuard>(), sp.GetService<ICmsChangePublisher>()));

        // Almacenamiento y servicio de documentos (el orden de IDocumentStorage se conserva: local y luego S3)
        services.AddScoped<LocalDocumentStorage>();
        services.AddScoped<IDocumentStorage>(sp => sp.GetRequiredService<LocalDocumentStorage>());
        services.AddScoped<IDocumentStorage>(sp => sp.GetRequiredService<S3Storage>());
        services.AddScoped<DocumentService>();
        services.AddScoped<IDocumentService>(sp =>
            new GuardedDocumentService(
                sp.GetRequiredService<DocumentService>(), sp.GetRequiredService<AccessGuard>(), sp.GetService<ICmsChangePublisher>()));

        // Automatización: Serper + IA
        services.AddHttpClient<ITopicDiscoveryService, SerperTopicDiscoveryService>();
        services.AddHttpClient<IAiArticleGenerator, OpenAiCompatibleArticleGenerator>();
        services.AddHttpClient<ITopicCountryValidator, OpenAiCompatibleTopicCountryValidator>();
        services.AddHttpClient<IAiArticleDataReviewer, OpenAiCompatibleArticleDataReviewer>();
        services.AddHttpClient<IAiArticleRewriter, OpenAiCompatibleArticleRewriter>();
        services.AddHttpClient<IAiArticleCorrector, OpenAiCompatibleArticleCorrector>();
        services.AddHttpClient<IProviderBalanceService, ProviderBalanceService>();
        services.AddHttpClient<IArticleLinkChecker, ArticleLinkChecker>()
            .ConfigurePrimaryHttpMessageHandler(services => ArticleLinkChecker.CreateHandler(
                allowLoopback: services.GetRequiredService<IHostEnvironment>().IsDevelopment()));

        // Casos de uso para agentes (ADR-008)
        services.AddScoped<IAgentArticleSearch, AgentArticleSearch>();
        services.AddHttpClient<IRemoteImageDownloader, SafeImageDownloader>(client => client.Timeout = TimeSpan.FromSeconds(20))
            .ConfigurePrimaryHttpMessageHandler(SafeImageDownloader.CreateHandler);
        services.AddHttpClient<ISitePageAuditor, SitePageAuditor>(client =>
            {
                client.Timeout = TimeSpan.FromSeconds(20);
                client.MaxResponseContentBufferSize = SitePageAuditor.MaxBytes;
                client.DefaultRequestHeaders.UserAgent.ParseAdd(SitePageAuditor.UserAgent);
            })
            .ConfigurePrimaryHttpMessageHandler(() => new SocketsHttpHandler { AllowAutoRedirect = false, UseCookies = false });

        // Calculadora solar: datos incrustados que se leen en la primera consulta (ADR-010 y ADR-011)
        services.AddSingleton<ISolarProductionCatalog, EmbeddedSolarProductionCatalog>();
        services.AddSingleton<ISolarParametersFile, EmbeddedSolarParametersFile>();
        services.AddSingleton<ISolarReportRenderer, SolarReportRenderer>();

        return services;
    }

    /// <summary>
    /// Despacha el outbox en este proceso. Lo usa la web hasta que la fase 5 lo mueva al worker;
    /// solo un tipo de proceso debe tenerlo, aunque reclamar los eventos es seguro con varias réplicas.
    /// </summary>
    public static IServiceCollection AddOutboxDispatcher(this IServiceCollection services)
    {
        services.AddHostedService<OutboxDispatcherService>();
        services.AddHostedService<OutboxChangeListener>();
        return services;
    }
}
