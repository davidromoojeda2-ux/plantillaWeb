using Application.DTOs;
using Application.Interfaces;
using Application.PublicSite;
using Application.Services;
using Moq;

namespace CasosDeUso.Tests.PaginasPublicas;

public sealed class LectorPublicoTests
{
    private readonly Mock<IArticleService> _articles = new();
    private readonly Mock<ICategoryService> _categories = new();
    private readonly Mock<IPageService> _pages = new();
    private readonly Mock<ISiteSettingsService> _settings = new();
    private readonly Mock<IMenuService> _menu = new();

    private PublicContentReader Lector() => new(
        _articles.Object, _categories.Object, Mock.Of<ICommentService>(), _pages.Object,
        Mock.Of<IImageService>(), Mock.Of<IDocumentService>(), _settings.Object, _menu.Object,
        Mock.Of<IAuthorRepository>(), Mock.Of<IArticleRepository>());

    [Theory]
    [InlineData("Borrador")]
    [InlineData("Programado")]
    [InlineData("EnRevision")]
    public async Task Solo_devuelve_articulos_publicados(string status)
    {
        _articles.Setup(a => a.GetBySlugAsync("slug")).ReturnsAsync(new ArticleResponseDto { Slug = "slug", Status = status });

        Assert.Null(await Lector().GetPublishedArticleAsync("slug"));
    }

    [Fact]
    public async Task Devuelve_el_articulo_publicado()
    {
        _articles.Setup(a => a.GetBySlugAsync("slug")).ReturnsAsync(new ArticleResponseDto { Slug = "slug", Status = "publicado" });

        Assert.NotNull(await Lector().GetPublishedArticleAsync("slug"));
    }

    [Fact]
    public async Task El_marco_del_sitio_se_lee_una_vez_por_peticion_y_solo_con_lo_activo()
    {
        _menu.Setup(m => m.GetMenuAsync()).ReturnsAsync([new MenuCategory { Id = "m" }]);
        _categories.Setup(c => c.GetFooterSectionsAsync(4)).ReturnsAsync([new CategoryResponseDto { Id = "s" }]);
        _pages.Setup(p => p.GetFooterPagesAsync()).ReturnsAsync([new PageResponseDto { Id = "p" }]);
        _settings.Setup(s => s.GetAsync()).ReturnsAsync(new SiteSettingsDto
        {
            SocialProfiles =
            [
                new SocialProfileDto { Platform = "x", Url = "https://x.com/u", Active = true, Order = 2 },
                new SocialProfileDto { Platform = "fb", Url = "https://facebook.com/u", Active = true, Order = 1 },
                new SocialProfileDto { Platform = "yt", Url = "https://youtube.com/u", Active = false },
                new SocialProfileDto { Platform = "ig", Url = " ", Active = true }
            ],
            WhatsAppGroups = [new WhatsAppGroupDto { Url = "https://chat.whatsapp.com/a", Active = true }, new WhatsAppGroupDto { Url = "", Active = true }],
            EnabledShareNetworks = ["whatsapp"]
        });

        var lector = Lector();
        var primero = await lector.GetSiteChromeAsync();
        var segundo = await lector.GetSiteChromeAsync();

        Assert.Same(primero, segundo);
        _settings.Verify(s => s.GetAsync(), Times.Once);
        _menu.Verify(m => m.GetMenuAsync(), Times.Once);
        Assert.Equal(["fb", "x"], primero.SocialProfiles.Select(p => p.Platform));
        Assert.Single(primero.WhatsAppGroups);
        Assert.Equal(["whatsapp"], primero.ShareNetworks);
    }
}
