using Application.Common;
using Application.Dashboard;
using Application.DTOs;
using Application.DTOs.Automation;
using Application.Interfaces;
using Application.PublicSite;
using Application.Security;
using Application.Services;
using Application.Solar;
using CasosDeUso.Tests.Comun;
using Domain.Entities;
using Domain.Solar;
using Microsoft.Extensions.Options;
using Moq;

namespace CasosDeUso.Tests.Inicio;

public class ResumenDelSitioTests
{
    private readonly Mock<IAdvertisingRepository> _advertising = new();
    private readonly Mock<IAutomationService> _automation = new();

    private Task<Result<SiteOverview>> GetAsync(Actor actor)
    {
        var articles = new Mock<IArticleService>();
        articles.Setup(a => a.GetAllAdminAsync(1, It.IsAny<int>())).ReturnsAsync(
        [
            new ArticleResponseDto { Id = "a1", Status = "Publicado", Origin = "Manual" },
            new ArticleResponseDto { Id = "a2", Status = "Publicado", Origin = "Ia" },
            new ArticleResponseDto { Id = "a3", Status = "EnRevision", Origin = "Ia" },
            new ArticleResponseDto { Id = "a4", Status = "Borrador", Origin = "Manual" },
            new ArticleResponseDto { Id = "a5", Status = "Programado", Origin = "Manual" }
        ]);
        articles.Setup(a => a.GetCategoriesWithPublishedArticlesAsync()).ReturnsAsync(["c1"]);
        var categories = new Mock<ICategoryService>();
        categories.Setup(c => c.GetAllAsync()).ReturnsAsync(
        [
            new CategoryResponseDto { Id = "c1", IsActive = true },
            new CategoryResponseDto { Id = "c2", IsActive = true },
            new CategoryResponseDto { Id = "c3", IsActive = false }
        ]);
        var pages = new Mock<IPageService>();
        pages.Setup(p => p.GetAllAsync()).ReturnsAsync([new PageResponseDto(), new PageResponseDto()]);
        var reader = new Mock<IPublicContentReader>();
        reader.Setup(r => r.GetAuthorsWithPublishedArticlesAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync([new AuthorDto { PublicPath = "/autores/ana" }, new AuthorDto()]);
        _advertising.Setup(a => a.GetLatestAsync(It.IsAny<CancellationToken>())).ReturnsAsync((AdvertisingVersion?)null);
        _automation.Setup(a => a.GetSettingsAsync(It.IsAny<CancellationToken>())).ReturnsAsync(new AutomationSettings { Enabled = true });
        _automation.Setup(a => a.GetStatusAsync(It.IsAny<CancellationToken>())).ReturnsAsync(new AutomationStatusDto { Paused = true });

        var calculator = new SolarCalculatorAvailability(
            Options.Create(new SolarCalculatorOptions()), new Mock<ISolarParametersSource>().Object);

        return new GetSiteOverviewHandler(new FakeActor(actor), articles.Object, categories.Object, pages.Object, reader.Object,
                calculator, _advertising.Object, _automation.Object)
            .HandleAsync(new GetSiteOverviewQuery());
    }

    [Fact]
    public async Task Cuenta_los_articulos_por_estado_y_origen()
    {
        var data = (await GetAsync(Actor.User("u1", "ana", AdminRole.Administrador))).Value;

        Assert.Equal(new ArticleCounts(5, 2, 1, 1, 1, 3, 2), data.Articles);
        Assert.Equal(2, data.ActiveCategories);
    }

    [Fact]
    public async Task El_sitemap_cuenta_las_mismas_fuentes_que_los_sitemaps()
    {
        var data = (await GetAsync(Actor.User("u1", "ana", AdminRole.Administrador))).Value;

        // Portada y publicaciones, 2 páginas, 1 autor con página, 2 artículos publicados y 1 categoría con artículos.
        Assert.Equal(2 + 2 + 1 + 2 + 1, data.SitemapUrls);
        Assert.Equal("En pausa", data.Automation);
    }

    [Fact]
    public async Task Sin_configuracion_de_publicidad_los_pasos_quedan_pendientes_sin_inventar_nada()
    {
        var adsense = (await GetAsync(Actor.User("u1", "ana", AdminRole.Administrador))).Value.AdSense!;

        Assert.Equal(5, adsense.Steps.Count);
        Assert.Equal(AdvertisingVersion.Initial.AdsEnabled, adsense.AdsEnabled);
        Assert.Equal(adsense.Steps.Count(s => s.Done), adsense.Done);
    }

    [Fact]
    public async Task Un_autor_no_recibe_sitemap_publicidad_ni_automatizacion()
    {
        var data = (await GetAsync(Actor.User("u1", "ana", AdminRole.Autor))).Value;

        Assert.Null(data.SitemapUrls);
        Assert.Null(data.AdSense);
        Assert.Null(data.Automation);
        _advertising.Verify(a => a.GetLatestAsync(It.IsAny<CancellationToken>()), Times.Never);
        _automation.Verify(a => a.GetSettingsAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Sin_sesion_no_devuelve_nada() =>
        Assert.Equal(ErrorType.Forbidden, (await GetAsync(Actor.Anonymous)).Error!.Type);
}
