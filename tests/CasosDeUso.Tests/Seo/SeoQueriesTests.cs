using System.Reflection;
using Application.Common;
using Application.DTOs;
using Application.DTOs.ContentBlocks;
using Application.Interfaces;
using Application.Security;
using Application.Seo;
using Domain.Entities;
using Moq;
using static CasosDeUso.Tests.Seo.SeoTestData;

namespace CasosDeUso.Tests.Seo;

public class SeoQueriesTests
{
    private static readonly Uri Site = new("https://unautonomo.com");

    private readonly Mock<IArticleRepository> _articles = new();
    private readonly Mock<IRedirectRepository> _redirects = new();
    private readonly Mock<IImageService> _images = new();
    private readonly List<Article> _published = [];

    public SeoQueriesTests()
    {
        _articles.Setup(a => a.GetAllPublishedAsync()).ReturnsAsync(() => _published);
        _redirects.Setup(r => r.GetAllAsync(It.IsAny<CancellationToken>())).ReturnsAsync([]);
        _images.Setup(i => i.GetVariantsDictAsync(It.IsAny<IEnumerable<string>>())).ReturnsAsync([]);
    }

    private SeoAnalysis Analysis() => new(_articles.Object, _redirects.Object, _images.Object, new FixedClock(Now));

    private Task<Result<SeoOverview>> Overview() =>
        new GetSeoOverviewHandler(Analysis()).HandleAsync(new GetSeoOverviewQuery(Site));

    private Task<Result<ArticleSeoReview>> Review(Actor actor, string? articleId, ArticleSeoDraft draft) =>
        new ReviewArticleSeoHandler(new FakeActor(actor), _articles.Object, Analysis())
            .HandleAsync(new ReviewArticleSeoQuery(articleId, draft, Site));

    private static ArticleSeoDraft OnScreen(string title = "Baterías para autoconsumo", string? html = null, string? slug = null) =>
        new(title, new string('r', 100), slug, "c1", null, "/uploads/p.webp",
            [new ContentParagraphBlockDto { Text = html ?? "texto" }], []);

    private static readonly Actor Admin = Actor.User("u1", "ana", AdminRole.Administrador);

    // ─── Panel global ─────────────────────────────────────────────────────────

    [Fact]
    public void El_panel_global_exige_editar_todos_los_articulos() =>
        Assert.Equal(
            Permission.ArticlesEditAll,
            typeof(GetSeoOverviewQuery).GetCustomAttribute<RequiresPermissionAttribute>()?.Permission);

    [Fact]
    public async Task El_panel_lista_todos_los_publicados_con_los_mas_graves_primero()
    {
        _published.AddRange([
            Published("sano", Link("/articulos/roto")),
            Published("roto", Link("/articulos/borrado") + Link("/articulos/sano")),
            Published("solo-aviso")]);

        var overview = (await Overview()).Value;

        Assert.Equal(3, overview.Articles.Count);
        Assert.Equal("roto", overview.Articles[0].Slug);
        Assert.Contains(overview.Articles[0].Issues, i => i.Code == SeoRules.BrokenLink && i.Message.Contains("/articulos/borrado"));
        Assert.Equal(3, overview.Summary.PublishedArticles);
        Assert.Equal(1, overview.Summary.ArticlesWithErrors);
    }

    [Fact]
    public async Task El_panel_cuenta_los_enlaces_que_salen_y_los_que_llegan()
    {
        _published.AddRange([Published("a", Link("/articulos/b")), Published("b", Link("/articulos/a") + Link("/articulos/c")), Published("c")]);

        var rows = (await Overview()).Value.Articles.ToDictionary(r => r.Slug);

        Assert.Equal((1, 1), (rows["a"].OutgoingLinks, rows["a"].IncomingLinks));
        Assert.Equal((2, 1), (rows["b"].OutgoingLinks, rows["b"].IncomingLinks));
        Assert.Equal((0, 1), (rows["c"].OutgoingLinks, rows["c"].IncomingLinks));
    }

    [Fact]
    public async Task Un_articulo_desactualizado_sigue_asi_con_su_fecha()
    {
        var viejo = Published("viejo");
        viejo.UpdatedAt = Now.AddMonths(-13);
        _published.Add(viejo);

        var row = Assert.Single((await Overview()).Value.Articles);

        Assert.Contains(row.Issues, i => i.Code == SeoRules.Stale);
        Assert.Equal(Now.AddMonths(-13), row.UpdatedAt);
    }

    [Fact]
    public async Task El_resumen_cuenta_los_articulos_por_tipo_de_aviso()
    {
        _published.AddRange([Published("a"), Published("b")]);

        var summary = (await Overview()).Value.Summary;

        Assert.Equal(2, summary.ByType.Single(c => c.Type.Code == SeoRules.NoCategory).Articles);
        Assert.DoesNotContain(summary.ByType, c => c.Type.Code == SeoRules.Stale);
    }

    [Fact]
    public async Task El_panel_y_el_formulario_avisan_de_un_enlace_repetido()
    {
        const string twice = "Un texto largo que explica <a href=\"/articulos/b\">la guía</a> y más tarde <a href=\"/articulos/b\">la repite</a>.";
        _published.AddRange([Published("a", twice), Published("b")]);

        var overview = (await Overview()).Value;
        var review = (await Review(Admin, null, OnScreen(html: twice))).Value;

        Assert.Equal(1, overview.Summary.ByType.Single(c => c.Type.Code == SeoRules.RepeatedLink).Articles);
        Assert.Single(review.Issues, i => i.Code == SeoRules.RepeatedLink);
    }

    [Fact]
    public async Task El_panel_y_el_formulario_avisan_de_un_resumen_repetido()
    {
        _published.AddRange(Enumerable.Range(0, 5).Select(i =>
        {
            var article = Published($"a{i}");
            article.Summary = $"Descubre cómo ahorrar tema{i} distinto{i}";
            return article;
        }));

        var overview = (await Overview()).Value;
        var draft = OnScreen() with { Summary = "Descubre cómo ahorrar en tu casa" };
        var review = (await Review(Admin, null, draft)).Value;

        Assert.Equal(5, overview.Summary.ByType.Single(c => c.Type.Code == SeoRules.SummaryRepeated).Articles);
        var issue = Assert.Single(review.Issues, i => i.Code == SeoRules.SummaryRepeated);
        Assert.Equal(("Summary", SeoSeverity.Warning), (issue.Field, issue.Severity));
        Assert.Contains("6 artículos empiezan con «descubre como ahorrar»", issue.Message);
    }

    [Fact]
    public async Task Carga_una_sola_vez_los_articulos_las_redirecciones_y_las_imagenes()
    {
        _published.AddRange(Enumerable.Range(0, 30).Select(i => Published($"a{i}", Link($"/articulos/a{(i + 1) % 30}"))));

        await Overview();

        _articles.Verify(a => a.GetAllPublishedAsync(), Times.Once);
        _articles.Verify(a => a.GetByIdAsync(It.IsAny<string>()), Times.Never);
        _redirects.Verify(r => r.GetAllAsync(It.IsAny<CancellationToken>()), Times.Once);
        _images.Verify(i => i.GetVariantsDictAsync(It.IsAny<IEnumerable<string>>()), Times.Once);
    }

    // ─── Revisión de un artículo ──────────────────────────────────────────────

    [Fact]
    public async Task Sin_sesion_no_revisa_nada() =>
        Assert.Equal(ErrorType.Forbidden, (await Review(Actor.Anonymous, null, OnScreen())).Error!.Type);

    [Fact]
    public async Task Quien_no_puede_escribir_no_revisa_un_articulo_nuevo() =>
        Assert.Equal(ErrorType.Forbidden, (await Review(Actor.User("u2", "rev", AdminRole.Revisor), null, OnScreen())).Error!.Type);

    [Fact]
    public async Task Un_autor_revisa_su_borrador_pero_no_el_de_otro()
    {
        var suyo = SeoTestData.Draft("suyo");
        suyo.CreatedById = "u2";
        var ajeno = SeoTestData.Draft("ajeno");
        ajeno.CreatedById = "otro";
        _articles.Setup(a => a.GetByIdAsync(suyo.Id)).ReturnsAsync(suyo);
        _articles.Setup(a => a.GetByIdAsync(ajeno.Id)).ReturnsAsync(ajeno);
        var autor = Actor.User("u2", "autor", AdminRole.Autor);

        Assert.True((await Review(autor, suyo.Id, OnScreen())).IsSuccess);
        Assert.Equal(ErrorType.Forbidden, (await Review(autor, ajeno.Id, OnScreen())).Error!.Type);
    }

    [Fact]
    public async Task Un_autor_no_revisa_un_articulo_publicado()
    {
        var publicado = Published("publicado");
        publicado.CreatedById = "u2";
        _articles.Setup(a => a.GetByIdAsync(publicado.Id)).ReturnsAsync(publicado);

        Assert.Equal(
            ErrorType.Forbidden,
            (await Review(Actor.User("u2", "autor", AdminRole.Autor), publicado.Id, OnScreen())).Error!.Type);
    }

    [Fact]
    public async Task Un_articulo_que_no_existe_da_no_encontrado()
    {
        _articles.Setup(a => a.GetByIdAsync("x")).ReturnsAsync((Article?)null);

        Assert.Equal(ErrorType.NotFound, (await Review(Admin, "x", OnScreen())).Error!.Type);
    }

    [Fact]
    public async Task No_sugiere_el_propio_articulo_ni_los_que_ya_enlaza()
    {
        var propio = Published("baterias-para-autoconsumo", title: "Baterías para autoconsumo");
        var enlazado = Published("baterias-de-litio", title: "Baterías de litio");
        var libre = Published("baterias-de-plomo", title: "Baterías de plomo");
        _published.AddRange([propio, enlazado, libre]);
        _articles.Setup(a => a.GetByIdAsync(propio.Id)).ReturnsAsync(propio);

        var review = (await Review(Admin, propio.Id, OnScreen(html: Link("/articulos/baterias-de-litio")))).Value;

        Assert.Equal(["baterias-de-plomo"], review.Suggestions.Select(s => s.Slug));
        Assert.Equal(["baterias-de-litio"], review.Links.Outgoing);
    }

    [Fact]
    public async Task Sin_coincidencias_la_lista_de_sugerencias_esta_vacia()
    {
        _published.Add(Published("impuestos", title: "Impuestos"));

        var review = (await Review(Admin, null, OnScreen())).Value;

        Assert.Empty(review.Suggestions);
    }

    [Fact]
    public async Task Revisa_lo_que_hay_en_pantalla_y_no_lo_guardado()
    {
        var guardado = Published("guardado", Link("/articulos/roto"));
        guardado.Title = new string('t', 70);
        _articles.Setup(a => a.GetByIdAsync(guardado.Id)).ReturnsAsync(guardado);
        _published.Add(guardado);

        var review = (await Review(Admin, guardado.Id, OnScreen(title: "Un título bueno de verdad", html: "texto"))).Value;

        Assert.DoesNotContain(review.Issues, i => i.Code is SeoRules.TitleLong or SeoRules.BrokenLink);
        Assert.Contains(review.Issues, i => i.Code == SeoRules.NoInternalLinks);
        Assert.Equal(1, review.Words);
    }

    [Fact]
    public async Task Un_articulo_nuevo_no_avisa_de_desactualizado_ni_de_que_nadie_lo_enlaza()
    {
        var review = (await Review(Admin, null, OnScreen())).Value;

        Assert.DoesNotContain(review.Issues, i => i.Code is SeoRules.Stale or SeoRules.NotLinked);
    }

    [Theory]
    [InlineData("", "IMG_2031.webp")]
    [InlineData("IMG 2031", "IMG_2031")]
    [InlineData("img-2031.jpg", "")]
    public async Task El_nombre_del_archivo_no_cuenta_como_texto_alternativo(string blockAlt, string libraryAlt)
    {
        _images.Setup(i => i.GetVariantsDictAsync(It.IsAny<IEnumerable<string>>()))
            .ReturnsAsync(new Dictionary<string, ImageMetadataResponseDto>
            {
                ["img1"] = new() { Id = "img1", Alt = libraryAlt, OriginalFileName = "IMG_2031.jpg" }
            });
        var draft = OnScreen() with
        {
            Blocks = [new ContentImageBlockDto { ImageId = "img1", Url = "/uploads/a.webp", Alt = blockAlt }]
        };

        Assert.Contains((await Review(Admin, null, draft)).Value.Issues, i => i.Code == SeoRules.ImageAlt);
    }

    [Fact]
    public async Task Una_imagen_renombrada_con_el_nombre_antiguo_en_el_bloque_usa_el_texto_bueno_de_la_biblioteca()
    {
        _images.Setup(i => i.GetVariantsDictAsync(It.IsAny<IEnumerable<string>>()))
            .ReturnsAsync(new Dictionary<string, ImageMetadataResponseDto>
            {
                ["img1"] = new()
                {
                    Id = "img1", Alt = "Placas solares sobre un tejado", OriginalFileName = "placas-tejado.jpg",
                    Variants = [new ImageVariantDto { Width = 800, Key = "images/2025/03/img_2034-ab12cd34-800.webp" }]
                }
            });
        var draft = OnScreen() with
        {
            Blocks = [new ContentImageBlockDto { ImageId = "img1", Url = "/uploads/a.webp", Alt = "IMG_2034" }]
        };

        Assert.DoesNotContain((await Review(Admin, null, draft)).Value.Issues, i => i.Code == SeoRules.ImageAlt);
    }

    [Fact]
    public async Task Una_imagen_renombrada_cuyo_texto_sigue_siendo_el_nombre_de_subida_sigue_avisando()
    {
        _images.Setup(i => i.GetVariantsDictAsync(It.IsAny<IEnumerable<string>>()))
            .ReturnsAsync(new Dictionary<string, ImageMetadataResponseDto>
            {
                ["img1"] = new()
                {
                    Id = "img1", Alt = "IMG_2034", OriginalFileName = "placas-tejado.jpg",
                    Variants = [new ImageVariantDto { Width = 800, Key = "images/2025/03/img_2034-ab12cd34-800.webp" }]
                }
            });
        var draft = OnScreen() with
        {
            CoverImageId = "img1",
            Blocks = [new ContentImageBlockDto { ImageId = "img1", Url = "/uploads/a.webp", Alt = "IMG_2034" }]
        };

        var issues = (await Review(Admin, null, draft)).Value.Issues;
        Assert.Contains(issues, i => i.Code == SeoRules.ImageAlt);
        Assert.Contains(issues, i => i.Code == SeoRules.CoverAlt);
    }

    [Fact]
    public async Task Usa_el_texto_alternativo_de_la_biblioteca_de_las_imagenes_del_borrador()
    {
        _images.Setup(i => i.GetVariantsDictAsync(It.Is<IEnumerable<string>>(ids => ids.Contains("img1"))))
            .ReturnsAsync(new Dictionary<string, ImageMetadataResponseDto> { ["img1"] = new() { Id = "img1", Alt = "Paneles" } });
        var draft = OnScreen() with
        {
            Blocks = [new ContentImageBlockDto { ImageId = "img1", Url = "/uploads/a.webp", Alt = "" }]
        };

        var review = (await Review(Admin, null, draft)).Value;

        Assert.DoesNotContain(review.Issues, i => i.Code == SeoRules.ImageAlt);
    }

    [Fact]
    public async Task Rechaza_un_borrador_fuera_de_limites()
    {
        var blocks = Enumerable.Range(0, 101).Select(_ => (ContentBlockDto)new ContentParagraphBlockDto { Text = "x" }).ToList();

        Assert.Equal(ErrorType.Validation, (await Review(Admin, null, OnScreen() with { Blocks = blocks })).Error!.Type);
        Assert.Equal(ErrorType.Validation, (await Review(Admin, null, OnScreen(title: new string('t', 251)))).Error!.Type);
        Assert.Equal(ErrorType.Validation, (await Review(Admin, null, OnScreen() with { Summary = new string('r', 501) })).Error!.Type);
        Assert.Equal(ErrorType.Validation, (await Review(Admin, null, OnScreen() with { Tags = Enumerable.Repeat("t", 31).ToList() })).Error!.Type);
        _articles.Verify(a => a.GetAllPublishedAsync(), Times.Never);
    }

    [Fact]
    public async Task La_revision_carga_una_sola_vez_cada_coleccion()
    {
        _published.AddRange(Enumerable.Range(0, 30).Select(i => Published($"a{i}", Link($"/articulos/a{(i + 1) % 30}"))));

        await Review(Admin, null, OnScreen());

        _articles.Verify(a => a.GetAllPublishedAsync(), Times.Once);
        _redirects.Verify(r => r.GetAllAsync(It.IsAny<CancellationToken>()), Times.Once);
        _images.Verify(i => i.GetVariantsDictAsync(It.IsAny<IEnumerable<string>>()), Times.Once);
    }
}
