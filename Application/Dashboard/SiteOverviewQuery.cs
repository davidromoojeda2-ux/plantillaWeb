using Application.Common;
using Application.DTOs;
using Application.Interfaces;
using Application.PublicSite;
using Application.Security;
using Application.Services;
using Application.Solar;
using Domain.Entities;

namespace Application.Dashboard;

/// <summary>Artículos por estado. «Manual» y «Automatización» cuentan su origen.</summary>
public sealed record ArticleCounts(
    int Total, int Published, int Drafts, int InReview, int Scheduled, int Manual, int Automation);

/// <summary>Paso del camino a AdSense, deducido de la configuración de publicidad vigente.</summary>
public sealed record AdSenseStep(string Label, bool Done, string Hint);

public sealed record AdSenseReadiness(IReadOnlyList<AdSenseStep> Steps, bool AdsTxtReady, bool AdsEnabled)
{
    public int Done => Steps.Count(s => s.Done);
}

/// <summary>
/// Inicio del panel: solo datos que el sistema conoce. Cada parte es <c>null</c> si el rol no tiene su permiso; nada se
/// rellena con cifras de ejemplo.
/// </summary>
/// <param name="SitemapUrls">Direcciones que publican los sitemaps (ArticlesEditAll).</param>
/// <param name="AdSense">Pasos de AdSense y <c>ads.txt</c> (AdvertisingManage).</param>
/// <param name="Automation">Estado del worker de automatización (AutomationRun).</param>
public sealed record SiteOverview(
    ArticleCounts Articles, int ActiveCategories, int? SitemapUrls, AdSenseReadiness? AdSense, string? Automation);

[NoPermissionRequired("Lo abre todo el panel; el handler exige sesión y solo incluye lo que el rol puede ver.")]
public sealed record GetSiteOverviewQuery : IQuery<SiteOverview>;

internal sealed class GetSiteOverviewHandler(
    ICurrentActor currentActor,
    IArticleService articles,
    ICategoryService categories,
    IPageService pages,
    IPublicContentReader publicContent,
    SolarCalculatorAvailability calculator,
    IAdvertisingRepository advertising,
    IAutomationService automation) : IQueryHandler<GetSiteOverviewQuery, SiteOverview>
{
    private const int Batch = 200;

    public async Task<Result<SiteOverview>> HandleAsync(GetSiteOverviewQuery query, CancellationToken ct = default)
    {
        var actor = await currentActor.GetAsync(ct);
        if (actor.Kind == ActorKind.Anonymous) return Error.Forbidden();

        var all = await AllArticlesAsync();
        var allCategories = await categories.GetAllAsync();

        return new SiteOverview(
            Count(all),
            allCategories.Count(c => c.IsActive),
            actor.Can(Permission.ArticlesEditAll) ? await SitemapUrlsAsync(all, allCategories, ct) : null,
            actor.Can(Permission.AdvertisingManage) ? Readiness(await advertising.GetLatestAsync(ct) ?? AdvertisingVersion.Initial) : null,
            actor.Can(Permission.AutomationRun) ? await AutomationStateAsync(ct) : null);
    }

    private async Task<List<ArticleResponseDto>> AllArticlesAsync()
    {
        var items = new List<ArticleResponseDto>();
        for (var page = 1; ; page++)
        {
            var batch = await articles.GetAllAdminAsync(page, Batch);
            items.AddRange(batch);
            if (batch.Count < Batch) return items;
        }
    }

    internal static ArticleCounts Count(IReadOnlyCollection<ArticleResponseDto> all)
    {
        int Is(ArticleStatus status) => all.Count(a => string.Equals(a.Status, status.ToString(), StringComparison.OrdinalIgnoreCase));
        var automated = all.Count(a => string.Equals(a.Origin, nameof(ArticleOrigin.Ia), StringComparison.OrdinalIgnoreCase));
        return new ArticleCounts(all.Count, Is(ArticleStatus.Publicado), Is(ArticleStatus.Borrador), Is(ArticleStatus.EnRevision),
            Is(ArticleStatus.Programado), all.Count - automated, automated);
    }

    /// <summary>Las mismas fuentes que <c>SeoController</c>: portada, publicaciones, páginas, autores, calculadora, artículos y categorías.</summary>
    private async Task<int> SitemapUrlsAsync(
        IReadOnlyCollection<ArticleResponseDto> all, IReadOnlyCollection<CategoryResponseDto> allCategories, CancellationToken ct)
    {
        var published = all.Count(a => string.Equals(a.Status, nameof(ArticleStatus.Publicado), StringComparison.OrdinalIgnoreCase));
        var withArticles = await articles.GetCategoriesWithPublishedArticlesAsync();
        var authors = (await publicContent.GetAuthorsWithPublishedArticlesAsync(ct)).Count(a => a.PublicPath is not null);
        var calculatorListed = await calculator.GetCurrentAsync(ct) is { IsAvailable: true, IsPreview: false, ReviewedOn: not null } ? 1 : 0;

        return 2 + (await pages.GetAllAsync()).Count + authors + calculatorListed + published
            + allCategories.Count(c => c.IsActive && withArticles.Contains(c.Id));
    }

    internal static AdSenseReadiness Readiness(AdvertisingVersion version)
    {
        var config = version.Config;
        var hasPublisher = !string.IsNullOrWhiteSpace(config.PublisherId);
        return new AdSenseReadiness(
        [
            new("Editor de AdSense configurado", hasPublisher, "ID «pub-…» en Publicidad"),
            new("Sitio verificado para AdSense",
                config.Verifications.Any(v => v.Name is "google-adsense-account" or "google-site-verification"), "Etiqueta de verificación"),
            new("Medición conectada (GA4 o GTM)",
                !string.IsNullOrWhiteSpace(config.AnalyticsId) || !string.IsNullOrWhiteSpace(config.GtmContainerId), "ID de GA4 o contenedor de GTM"),
            new("Unidades de anuncio activas", config.Units.Any(u => u.Active), "Al menos una unidad activa"),
            new("Publicidad encendida", version.AdsEnabled, "Interruptor de emergencia apagado")
        ], hasPublisher, version.AdsEnabled);
    }

    private async Task<string> AutomationStateAsync(CancellationToken ct)
    {
        var settings = await automation.GetSettingsAsync(ct);
        if (!settings.Enabled) return "Desactivada";
        var status = await automation.GetStatusAsync(ct);
        return status.Paused ? "En pausa" : status.IsRunning ? "En marcha" : "En reposo";
    }
}
