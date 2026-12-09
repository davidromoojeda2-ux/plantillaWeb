using Application.Configuration;
using Application.Interfaces;
using Application.Realtime;
using Application.Services;
using Infrastructure.Ai;
using Infrastructure.Auth;
using Infrastructure.Balances;
using Infrastructure.Images;
using Infrastructure.Links;
using Infrastructure.Persistence;
using Infrastructure.Repositories;
using Infrastructure.Security;
using Infrastructure.Serper;
using Infrastructure.Storage;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.ResponseCompression;
using Microsoft.AspNetCore.Server.Kestrel.Core;
using Microsoft.AspNetCore.StaticFiles;
using Microsoft.Extensions.Options;
using paginaWeb.Realtime;
using paginaWeb.Workers;

var builder = WebApplication.CreateBuilder(args);

// ─── Servicios de MVC ────────────────────────────────────────────────────────
builder.Services.AddControllersWithViews();
builder.Services.AddMemoryCache();

// ─── Compresión de respuestas (HTML, CSS, JS, JSON…) ─────────────────────────
builder.Services.AddResponseCompression(options =>
{
    options.EnableForHttps = true;
    options.MimeTypes = ResponseCompressionDefaults.MimeTypes.Concat(
        ["image/svg+xml", "application/manifest+json"]);
});

// ─── MongoDB ─────────────────────────────────────────────────────────────────
builder.Services.Configure<MongoDbSettings>(
    builder.Configuration.GetSection("MongoDB"));
builder.Services.AddSingleton<MongoDbContext>();

// ─── Comprobaciones de salud (/health/live y /health/ready) ──────────────────
builder.Services.AddHealthChecks()
    .AddCheck<MongoDbHealthCheck>("mongodb", tags: ["ready"]);

// ─── Repositorios ─────────────────────────────────────────────────────────────
builder.Services.AddScoped<ICategoryRepository, CategoryRepository>();
builder.Services.AddScoped<IArticleRepository, ArticleRepository>();
builder.Services.AddScoped<ICommentRepository, CommentRepository>();
builder.Services.AddScoped<IVisitorRepository, VisitorRepository>();
builder.Services.AddScoped<IInformativePageRepository, InformativePageRepository>();
builder.Services.AddScoped<IImageMetadataRepository, ImageMetadataRepository>();
builder.Services.AddScoped<IDocumentRepository, DocumentRepository>();
builder.Services.AddScoped<IAdminUserRepository, AdminUserRepository>();
builder.Services.AddScoped<IAutomationStateRepository, AutomationStateRepository>();
builder.Services.AddScoped<ISiteSettingsRepository, SiteSettingsRepository>();

// ─── Seguridad del contenido editorial ────────────────────────────────────────
builder.Services.Configure<ContentSecurityOptions>(
    builder.Configuration.GetSection(ContentSecurityOptions.SectionName));
builder.Services.Configure<DocumentsOptions>(
    builder.Configuration.GetSection(DocumentsOptions.SectionName));
builder.Services.AddSingleton<IHtmlSanitizer, GanssHtmlSanitizer>();
builder.Services.AddScoped<ContentBodySanitizer>();

// ─── Servicios de aplicación ──────────────────────────────────────────────────
builder.Services.AddScoped<IMenuService, MenuService>();
builder.Services.AddScoped<ICategoryService, CategoryService>();
builder.Services.AddScoped<IArticleService, ArticleService>();
builder.Services.AddScoped<ICommentService, CommentService>();
builder.Services.AddScoped<IPageService, PageService>();
builder.Services.AddScoped<ISiteSettingsService, SiteSettingsService>();
builder.Services.AddScoped<IAuthService, AuthService>();
builder.Services.AddScoped<IAutomationService, ArticleAutomationService>();
builder.Services.AddSingleton<AutomationCoordinator>();
builder.Services.AddSingleton<AutomationLiveState>();

// ─── Cambios en vivo del panel administrativo ────────────────────────────────
builder.Services.Configure<CmsRealtimeOptions>(builder.Configuration.GetSection("CmsRealtime"));
builder.Services.AddSingleton<CmsChangeBus>();
builder.Services.AddSingleton<ICmsChangePublisher>(sp => sp.GetRequiredService<CmsChangeBus>());
builder.Services.AddSingleton<ICmsChangeStream>(sp => sp.GetRequiredService<CmsChangeBus>());
builder.Services.AddServerSideBlazor();
builder.Services.AddScoped<AuthenticationStateProvider, RevalidatingAdminAuthenticationStateProvider>();
builder.Services.AddCascadingAuthenticationState();

// ─── Almacenamiento de imágenes ───────────────────────────────────────────────
builder.Services.AddScoped<LocalStorage>();
builder.Services.AddScoped<S3Storage>();
builder.Services.AddScoped<CloudflareR2Storage>();
builder.Services.AddScoped<IImageStorage>(sp => sp.GetRequiredService<S3Storage>());
builder.Services.AddSingleton<IImageProcessor, MagickImageProcessor>();
builder.Services.AddScoped<ImageService>();

// ─── Almacenamiento y servicio de documentos ─────────────────────────────────
builder.Services.AddScoped<LocalDocumentStorage>();
builder.Services.AddScoped<IDocumentStorage>(sp => sp.GetRequiredService<LocalDocumentStorage>());
builder.Services.AddScoped<IDocumentStorage>(sp => sp.GetRequiredService<S3Storage>());
builder.Services.AddScoped<DocumentValidator>();
builder.Services.AddScoped<IDocumentService, DocumentService>();

// ─── Automatización: Serper + IA ─────────────────────────────────────────────
builder.Services.AddHttpClient<ITopicDiscoveryService, SerperTopicDiscoveryService>();
builder.Services.AddHttpClient<IAiArticleGenerator, OpenAiCompatibleArticleGenerator>();
builder.Services.AddHttpClient<ITopicCountryValidator, OpenAiCompatibleTopicCountryValidator>();
builder.Services.AddHttpClient<IAiArticleRewriter, OpenAiCompatibleArticleRewriter>();
builder.Services.AddHttpClient<IAiArticleCorrector, OpenAiCompatibleArticleCorrector>();
builder.Services.AddHttpClient<IProviderBalanceService, ProviderBalanceService>();
builder.Services.AddHttpClient<IArticleLinkChecker, ArticleLinkChecker>(client =>
{
    client.Timeout = TimeSpan.FromSeconds(10);
});

// ─── Worker de automatización (embebido, a prueba de fallos) ─────────────────
builder.Services.AddHostedService<ArticleAutomationWorker>();
builder.Services.Configure<HostOptions>(options =>
    options.BackgroundServiceExceptionBehavior = BackgroundServiceExceptionBehavior.Ignore);


// ─── Autenticación por cookies ────────────────────────────────────────────────
builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.LoginPath = "/admin/login";
        options.LogoutPath = "/admin/logout";
        options.AccessDeniedPath = "/admin/login";
        options.Cookie.HttpOnly = true;
        options.Cookie.SecurePolicy = CookieSecurePolicy.SameAsRequest;
        options.Cookie.SameSite = SameSiteMode.Strict;
        options.ExpireTimeSpan = TimeSpan.FromHours(8);
        options.SlidingExpiration = true;
    });

builder.Services.AddAntiforgery();

// Kestrel limita el cuerpo a ~30 MB por defecto. Si la configuración de
// documentos supera ese valor, se amplía el límite de la petición y del
// formulario multipart de forma coordinada.
var documentsOptions = builder.Configuration
    .GetSection(DocumentsOptions.SectionName)
    .Get<DocumentsOptions>() ?? new DocumentsOptions();

if (documentsOptions.MaxSizeBytes > 30_000_000)
{
    var requestLimit = documentsOptions.MaxSizeBytes + 1_048_576;
    builder.Services.Configure<KestrelServerOptions>(options =>
        options.Limits.MaxRequestBodySize = requestLimit);
    builder.Services.Configure<FormOptions>(options =>
        options.MultipartBodyLengthLimit = requestLimit);
}

var app = builder.Build();

// ─── Inicialización de índices MongoDB (startup asíncrono) ───────────────────
using (var scope = app.Services.CreateScope())
{
    var ctx = scope.ServiceProvider.GetRequiredService<MongoDbContext>();

    // Antes de escribir nada: fuera de producción, la base no puede ser la de producción.
    var mongoSettings = scope.ServiceProvider.GetRequiredService<IOptions<MongoDbSettings>>().Value;
    try
    {
        var environmentStatus = await DatabaseEnvironmentGuard.EnsureAsync(
            ctx.Database, app.Environment.IsProduction(), mongoSettings.ClaimAsDevelopment);
        app.Logger.LogInformation("{DatabaseEnvironment}", environmentStatus);
    }
    catch (DatabaseEnvironmentGuardException ex)
    {
        app.Logger.LogCritical("{Reason}", ex.Message);
        throw;
    }

    await MongoDbIndexer.EnsureIndexesAsync(ctx);

    // Migración idempotente: páginas informativas con el campo legado "Content" (HTML) → "Blocks"
    var migratedPages = await MongoDbIndexer.MigrateLegacyPageContentAsync(ctx);
    if (migratedPages > 0)
    {
        app.Logger.LogInformation(
            "Migración de páginas informativas: {Count} documento(s) convertidos del campo legado 'Content' a bloques estructurados.",
            migratedPages);
    }

    await MongoDbIndexer.EnsureSeedDataAsync(ctx);
}

// ─── Pipeline HTTP ────────────────────────────────────────────────────────────
// El proxy de Dokploy termina el TLS y reenvía X-Forwarded-Proto/For. Sin esto,
// Request.Scheme es "http" y las URLs absolutas (canonical, JSON-LD, og:image)
// se generan con el esquema equivocado.
var forwardedHeaders = new ForwardedHeadersOptions
{
    ForwardedHeaders = ForwardedHeaders.XForwardedProto | ForwardedHeaders.XForwardedFor
};
forwardedHeaders.KnownIPNetworks.Clear();
forwardedHeaders.KnownProxies.Clear();
app.UseForwardedHeaders(forwardedHeaders);

if (!app.Environment.IsDevelopment())
    app.UseExceptionHandler("/Home/Error");

app.UseResponseCompression();

// Si se configuró una ruta física para LocalStorage en VPS fuera de wwwroot, servirla bajo RequestPath
var customUploadsPath = app.Configuration["LocalStorage:BasePath"];
var customUploadsUrl = app.Configuration["LocalStorage:BaseUrl"] ?? "/uploads";
var uploadsRequestPath = new PathString(customUploadsUrl.StartsWith('/') ? customUploadsUrl : "/" + customUploadsUrl);

// Las imágenes subidas incluyen un identificador único en el nombre, por lo que
// se pueden cachear de forma agresiva sin riesgo de servir contenido obsoleto.
void ApplyStaticFileCache(StaticFileResponseContext ctx)
{
    var headers = ctx.Context.Response.Headers;
    if (headers.CacheControl.Count > 0)
        return;

    if (ctx.Context.Request.Path.StartsWithSegments(uploadsRequestPath))
        headers.CacheControl = "public, max-age=31536000, immutable";
    else if (!app.Environment.IsDevelopment())
        headers.CacheControl = "public, max-age=604800";
}

app.UseStaticFiles(new StaticFileOptions
{
    OnPrepareResponse = ApplyStaticFileCache
});

if (!string.IsNullOrWhiteSpace(customUploadsPath))
{
    var resolvedPath = Path.IsPathRooted(customUploadsPath)
        ? customUploadsPath
        : Path.Combine(app.Environment.ContentRootPath, customUploadsPath);

    Directory.CreateDirectory(resolvedPath);

    app.UseStaticFiles(new StaticFileOptions
    {
        FileProvider = new Microsoft.Extensions.FileProviders.PhysicalFileProvider(resolvedPath),
        RequestPath = uploadsRequestPath,
        OnPrepareResponse = ApplyStaticFileCache
    });
}

app.UseRouting();
app.UseAuthentication();
app.UseAuthorization();
app.UseAntiforgery();
app.MapStaticAssets();

// Salud: /health/live no consulta dependencias; /health/ready comprueba MongoDB.
app.MapHealthChecks("/health/live", new HealthCheckOptions { Predicate = _ => false });
app.MapHealthChecks("/health/ready", new HealthCheckOptions { Predicate = check => check.Tags.Contains("ready") });

// Circuito de Blazor Server para las islas interactivas del Admin.
app.MapBlazorHub().RequireAuthorization();

// Ruta del área Admin
app.MapControllerRoute(
    name: "admin",
    pattern: "admin/{controller=Dashboard}/{action=Index}/{id?}",
    defaults: new { area = "Admin" })
    .WithStaticAssets();

// Ruta pública por defecto
app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();

app.Run();
