using Application;
using Application.Configuration;
using Application.Interfaces;
using Application.Realtime;
using Hangfire;
using Infrastructure;
using Infrastructure.BackgroundJobs;
using Infrastructure.Persistence;
using Infrastructure.Security;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.ResponseCompression;
using Microsoft.AspNetCore.Server.Kestrel.Core;
using Microsoft.AspNetCore.StaticFiles;
using paginaWeb.Mcp;
using paginaWeb.PublicSite;
using paginaWeb.Realtime;
using paginaWeb.Security;

var builder = WebApplication.CreateBuilder(args);

// ─── Servicios de MVC ────────────────────────────────────────────────────────
builder.Services.AddControllersWithViews();
builder.Services.AddMemoryCache();
builder.Services.AddPublicSite(); // lectura pública, contexto de vistas y caché de salida
builder.Services.AddSolarCalculator(builder.Configuration, builder.Environment);

// ─── Compresión de respuestas (HTML, CSS, JS, JSON…) ─────────────────────────
builder.Services.AddResponseCompression(options =>
{
    options.EnableForHttps = true;
    options.MimeTypes = ResponseCompressionDefaults.MimeTypes.Concat(
        ["image/svg+xml", "application/manifest+json"]);
});

// ─── Capas de aplicación e infraestructura ──────────────────────────────────
// Servicios de aplicación, opciones, MongoDB y su health check, repositorios,
// almacenamiento, IA y Serper. Ver Application/ e Infrastructure/DependencyInjection.cs.
builder.Services.AddApplication();
builder.Services.AddInfrastructure(builder.Configuration);
builder.Services.AddOutboxDispatcher();
builder.Services.Configure<AdSlotOptions>(builder.Configuration.GetSection(AdSlotOptions.SectionName));

// ─── Cambios en vivo del panel administrativo ────────────────────────────────
builder.Services.Configure<CmsRealtimeOptions>(builder.Configuration.GetSection("CmsRealtime"));
builder.Services.AddSingleton<CmsChangeBus>();
builder.Services.AddSingleton<ICmsChangePublisher>(sp => sp.GetRequiredService<CmsChangeBus>());
builder.Services.AddSingleton<ICmsChangeStream>(sp => sp.GetRequiredService<CmsChangeBus>());
builder.Services.AddServerSideBlazor();
builder.Services.AddScoped<paginaWeb.Components.Admin.Media.MediaModule>();
builder.Services.AddScoped<AuthenticationStateProvider, RevalidatingAdminAuthenticationStateProvider>();
builder.Services.AddCascadingAuthenticationState();

// ─── Trabajos en segundo plano (Hangfire, ADR-004) ───────────────────────────
// Worker:Mode=InProcess (defecto): la web ejecuta la automatización y la publicación de programados.
// Worker:Mode=External: los ejecuta el proceso Worker y la web solo encola. Ver docs/operacion/worker.md.
var workerMode = builder.Configuration.GetValue(BackgroundJobsRegistration.ConfigurationKey, WorkerMode.InProcess);
builder.Services.AddBackgroundJobs(runJobs: workerMode == WorkerMode.InProcess);
builder.Services.Configure<HostOptions>(options =>
    options.BackgroundServiceExceptionBehavior = BackgroundServiceExceptionBehavior.Ignore);


// ─── Sesión, roles y permisos del panel ───────────────────────────────────────
// Las claves que cifran la cookie, los formularios y Blazor viven en MongoDB: un despliegue no cierra la sesión (ADR-015).
builder.Services.AddSharedDataProtection(builder.Configuration, builder.Environment.IsProduction());
builder.Services.AddAdminSecurity();

// ─── Servidor MCP en /mcp, con claves de API propias (ADR-008) ────────────────
builder.Services.AddCmsMcpServer(builder.Configuration);

builder.Services.AddAntiforgery();
builder.Services.AddStrictTransportSecurity(builder.Configuration);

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

// ─── Inicialización de MongoDB (guardián de entorno, índices, migración y siembra) ──
// Antes que nada que escriba en la base, incluido el almacenamiento de Hangfire.
await app.Services.InitializeDatabaseAsync(app.Environment.IsProduction(), app.Logger);
app.Logger.LogInformation("Trabajos en segundo plano: {WorkerMode}.", workerMode);
if (app.Environment.IsProduction() && !SharedDataProtection.KeysAreEncrypted(app.Configuration))
    app.Logger.LogWarning(
        "Las claves de Data Protection se guardan sin cifrar porque {AllowPlainKeys}=true: configura {Certificate} (docs/operacion/despliegue-sin-corte.md).",
        SharedDataProtection.AllowPlainKeysKey, SharedDataProtection.CertificateKey);
await app.WarnIfSolarCalculatorIsUnsignedAsync();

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
app.UseSecurityHeaders(); // antes que nada que responda: archivos, errores y redirecciones

if (!app.Environment.IsDevelopment())
    app.UseExceptionHandler("/Home/Error");

// Después de la página de error, que borra las cabeceras y repite lo que sigue.
if (app.Environment.IsProduction())
    app.UseHsts();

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
app.UsePendingPasswordRedirect();
app.UseRateLimiter(); // /mcp limita por clave, así que va después de autenticar; el login, por IP
app.UseAntiforgery();
app.UsePublicCsp(); // por fuera de la caché: cada respuesta lleva su nonce
app.UseContentRedirects(); // antes de la caché: un 301 no se guarda como página
app.UseOutputCache();
app.MapStaticAssets();

// Panel de trabajos de Hangfire, solo para administradores.
app.UseHangfireDashboard("/admin/trabajos", new DashboardOptions
{
    Authorization = [new AdminDashboardAuthorizationFilter()],
    DashboardTitle = "Trabajos en segundo plano",
    AppPath = "/admin/automatizacion",
    DisplayStorageConnectionString = false
});

// Salud: /health/live no consulta dependencias; /health/ready comprueba MongoDB.
app.MapHealthChecks("/health/live", new HealthCheckOptions { Predicate = _ => false });
app.MapHealthChecks("/health/ready", new HealthCheckOptions { Predicate = check => check.Tags.Contains("ready") });

// Servidor MCP para agentes; Mcp:Enabled=false lo retira. Ver docs/operacion/mcp.md.
app.MapCmsMcpServer();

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
