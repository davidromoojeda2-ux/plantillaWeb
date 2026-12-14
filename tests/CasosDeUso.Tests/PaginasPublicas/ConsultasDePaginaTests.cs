using Application.Common;
using Application.DTOs;
using Application.DTOs.ContentBlocks;
using Application.PublicSite;
using Moq;

namespace CasosDeUso.Tests.PaginasPublicas;

public sealed class ConsultasDePaginaTests
{
    private readonly Mock<IPublicContentReader> _reader = new();

    public ConsultasDePaginaTests()
    {
        _reader.Setup(r => r.GetSiteChromeAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(new SiteChromeData([], [], [Pagina("aviso-legal")], [], [], ["whatsapp", "x"]));
        _reader.Setup(r => r.GetImagesAsync(It.IsAny<IEnumerable<string>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((IEnumerable<string> ids, CancellationToken _) =>
                ids.ToDictionary(id => id, id => new ImageMetadataResponseDto { Id = id }));
        _reader.Setup(r => r.GetDocumentsAsync(It.IsAny<IEnumerable<string>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((IEnumerable<string> ids, CancellationToken _) =>
                ids.Select(id => new DocumentResponseDto { Id = id }).ToList());
        _reader.Setup(r => r.GetCategoriesAsync(It.IsAny<CancellationToken>())).ReturnsAsync([]);
        _reader.Setup(r => r.GetArticleCountsByCategoryAsync(It.IsAny<CancellationToken>())).ReturnsAsync([]);
    }

    [Fact]
    public async Task El_articulo_que_no_esta_publicado_no_se_encuentra_ni_suma_lecturas()
    {
        var result = await new GetArticlePageHandler(_reader.Object).HandleAsync(new GetArticlePageQuery("borrador"));

        Assert.True(result.IsFailure);
        Assert.Equal(ErrorType.NotFound, result.Error!.Type);
        _reader.Verify(r => r.RegisterArticleViewAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task El_articulo_suma_una_lectura_y_reune_todo_lo_que_pinta_la_pagina()
    {
        var article = Articulo("a1", categoryId: "cat");
        article.CoverImageId = "portada";
        article.DocumentIds = ["adjunto", "en-bloque"];
        article.Blocks =
        [
            new ContentImageBlockDto { ImageId = "img-cuerpo" },
            new ContentDocumentBlockDto { DocumentId = "en-bloque" }
        ];
        var recomendado = Articulo("r1");
        recomendado.CoverImageId = "img-recomendado";
        var anterior = Articulo("p1");
        anterior.CoverImageId = "img-anterior";

        _reader.Setup(r => r.GetPublishedArticleAsync("slug", It.IsAny<CancellationToken>())).ReturnsAsync(article);
        _reader.Setup(r => r.GetCategoryByIdAsync("cat", It.IsAny<CancellationToken>())).ReturnsAsync(new CategoryResponseDto { Id = "cat", Name = "Energía" });
        _reader.Setup(r => r.GetImageAsync("portada", It.IsAny<CancellationToken>())).ReturnsAsync(new ImageMetadataResponseDto { Id = "portada" });
        _reader.Setup(r => r.GetApprovedCommentsAsync("a1", It.IsAny<CancellationToken>())).ReturnsAsync([new CommentResponseDto { Id = "c1" }]);
        _reader.Setup(r => r.GetRecommendedArticlesAsync("a1", "cat", GetArticlePageHandler.RecommendedCount, It.IsAny<CancellationToken>())).ReturnsAsync([recomendado]);
        _reader.Setup(r => r.GetAdjacentArticlesAsync("a1", article.PublishedAt, It.IsAny<CancellationToken>())).ReturnsAsync((anterior, null));

        var page = (await new GetArticlePageHandler(_reader.Object).HandleAsync(new GetArticlePageQuery("slug"))).Value;

        _reader.Verify(r => r.RegisterArticleViewAsync("a1", It.IsAny<CancellationToken>()), Times.Once);
        Assert.Equal("Energía", page.Category!.Name);
        Assert.Null(page.Subcategory);
        Assert.Equal("portada", page.CoverImage!.Id);
        Assert.Single(page.Comments);
        Assert.Equal(["img-recomendado", "img-anterior", "img-cuerpo"], page.Images.Keys);
        Assert.Equal(["adjunto"], page.Documents.Select(d => d.Id));
        Assert.Equal(2, page.BodyDocuments.Count);
        Assert.Equal(["whatsapp", "x"], page.ShareNetworks);
    }

    [Fact]
    public async Task La_subcategoria_muestra_a_su_padre_y_a_sus_hermanas_activas_en_orden()
    {
        var raiz = new CategoryResponseDto { Id = "raiz", Name = "Energía", Slug = "energia", IsActive = true };
        var sub = new CategoryResponseDto { Id = "sub", Name = "Autoconsumo", Slug = "autoconsumo", ParentId = "raiz", IsActive = true, Order = 2 };
        var hermana = new CategoryResponseDto { Id = "her", Name = "Baterías", ParentId = "raiz", IsActive = true, Order = 1 };
        var inactiva = new CategoryResponseDto { Id = "ina", Name = "Vieja", ParentId = "raiz", IsActive = false };
        _reader.Setup(r => r.GetCategoryBySlugAsync("autoconsumo", It.IsAny<CancellationToken>())).ReturnsAsync(sub);
        _reader.Setup(r => r.GetCategoriesAsync(It.IsAny<CancellationToken>())).ReturnsAsync([raiz, sub, hermana, inactiva]);
        _reader.Setup(r => r.GetArticlesByCategoryAsync("sub", 2, GetCategoryPageHandler.PageSize, ArticleListOrder.Newest, It.IsAny<CancellationToken>()))
            .ReturnsAsync(([Articulo("a1")], 21L));

        var page = (await new GetCategoryPageHandler(_reader.Object).HandleAsync(new GetCategoryPageQuery("autoconsumo", 2))).Value;

        Assert.Equal("raiz", page.ParentCategory!.Id);
        Assert.Equal(["her", "sub"], page.Subcategories.Select(c => c.Id));
        Assert.Equal(3, page.TotalPages);
        Assert.Equal(2, page.CurrentPage);
    }

    [Fact]
    public async Task La_categoria_raiz_muestra_sus_hijas()
    {
        var raiz = new CategoryResponseDto { Id = "raiz", Slug = "energia", IsActive = true };
        var hija = new CategoryResponseDto { Id = "hija", ParentId = "raiz", IsActive = true };
        _reader.Setup(r => r.GetCategoryBySlugAsync("energia", It.IsAny<CancellationToken>())).ReturnsAsync(raiz);
        _reader.Setup(r => r.GetCategoriesAsync(It.IsAny<CancellationToken>())).ReturnsAsync([raiz, hija]);
        _reader.Setup(r => r.GetArticlesByCategoryAsync("raiz", 1, GetCategoryPageHandler.PageSize, ArticleListOrder.Newest, It.IsAny<CancellationToken>()))
            .ReturnsAsync((new List<ArticleResponseDto>(), 0L));

        var page = (await new GetCategoryPageHandler(_reader.Object).HandleAsync(new GetCategoryPageQuery("energia"))).Value;

        Assert.Null(page.ParentCategory);
        Assert.Equal(["hija"], page.Subcategories.Select(c => c.Id));
    }

    [Fact]
    public async Task La_categoria_inexistente_no_se_encuentra()
    {
        var result = await new GetCategoryPageHandler(_reader.Object).HandleAsync(new GetCategoryPageQuery("no-existe"));

        Assert.Equal(ErrorType.NotFound, result.Error!.Type);
    }

    [Fact]
    public async Task Las_publicaciones_buscan_con_el_texto_recortado()
    {
        _reader.Setup(r => r.SearchArticlesAsync("paneles", 1, GetPublicationsPageHandler.PageSize, It.IsAny<CancellationToken>()))
            .ReturnsAsync(([Articulo("a1")], 1L));

        var page = (await new GetPublicationsPageHandler(_reader.Object).HandleAsync(new GetPublicationsPageQuery("  paneles "))).Value;

        Assert.Equal("paneles", page.Query);
        Assert.Single(page.Items);
        _reader.Verify(r => r.GetPublishedArticlesAsync(It.IsAny<int>(), It.IsAny<int>(), It.IsAny<ArticleListOrder>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Sin_texto_las_publicaciones_listan_lo_publicado()
    {
        _reader.Setup(r => r.GetPublishedArticlesAsync(2, GetPublicationsPageHandler.PageSize, ArticleListOrder.Newest, It.IsAny<CancellationToken>()))
            .ReturnsAsync(([Articulo("a1")], 10L));

        var page = (await new GetPublicationsPageHandler(_reader.Object).HandleAsync(new GetPublicationsPageQuery(null, 2))).Value;

        Assert.Equal(string.Empty, page.Query);
        Assert.Equal(2, page.TotalPages);
    }

    // Una página menor que 1 en la URL (?page=0, ?page=-1) daba un salto negativo y un error 500.
    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public async Task Las_publicaciones_tratan_una_pagina_menor_que_1_como_la_primera(int pagina)
    {
        _reader.Setup(r => r.GetPublishedArticlesAsync(1, GetPublicationsPageHandler.PageSize, ArticleListOrder.Newest, It.IsAny<CancellationToken>()))
            .ReturnsAsync(([Articulo("a1")], 1L));

        var page = (await new GetPublicationsPageHandler(_reader.Object).HandleAsync(new GetPublicationsPageQuery(null, pagina))).Value;

        Assert.Equal(1, page.CurrentPage);
        Assert.Single(page.Items);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public async Task La_busqueda_trata_una_pagina_menor_que_1_como_la_primera(int pagina)
    {
        _reader.Setup(r => r.SearchArticlesAsync("bateria", 1, GetPublicationsPageHandler.PageSize, It.IsAny<CancellationToken>()))
            .ReturnsAsync(([Articulo("a1")], 1L));

        var page = (await new GetPublicationsPageHandler(_reader.Object).HandleAsync(new GetPublicationsPageQuery("bateria", pagina))).Value;

        Assert.Equal(1, page.CurrentPage);
        Assert.Single(page.Items);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public async Task La_categoria_trata_una_pagina_menor_que_1_como_la_primera(int pagina)
    {
        var raiz = new CategoryResponseDto { Id = "raiz", Slug = "energia", IsActive = true };
        _reader.Setup(r => r.GetCategoryBySlugAsync("energia", It.IsAny<CancellationToken>())).ReturnsAsync(raiz);
        _reader.Setup(r => r.GetArticlesByCategoryAsync("raiz", 1, GetCategoryPageHandler.PageSize, ArticleListOrder.Newest, It.IsAny<CancellationToken>()))
            .ReturnsAsync(([Articulo("a1", "raiz")], 1L));
        _reader.Setup(r => r.GetMostReadArticlesByCategoryAsync("raiz", GetCategoryPageHandler.MostReadCount, It.IsAny<CancellationToken>()))
            .ReturnsAsync([Articulo("leido", "raiz")]);

        var page = (await new GetCategoryPageHandler(_reader.Object).HandleAsync(new GetCategoryPageQuery("energia", pagina))).Value;

        Assert.Equal(1, page.CurrentPage);
        Assert.Single(page.Articles);
        Assert.Single(page.MostRead);
    }

    [Fact]
    public async Task La_pagina_informativa_trae_las_demas_paginas_del_pie()
    {
        _reader.Setup(r => r.GetPageAsync("politica-de-cookies", It.IsAny<CancellationToken>())).ReturnsAsync(Pagina("politica-de-cookies"));

        var page = (await new GetInfoPageHandler(_reader.Object).HandleAsync(new GetInfoPageQuery("politica-de-cookies"))).Value;

        Assert.Equal("politica-de-cookies", page.Page.Slug);
        Assert.Equal(["aviso-legal"], page.OtherPages.Select(p => p.Slug));
        Assert.Empty(page.BodyImages);
    }

    [Fact]
    public async Task La_pagina_informativa_inexistente_no_se_encuentra()
    {
        var result = await new GetInfoPageHandler(_reader.Object).HandleAsync(new GetInfoPageQuery("no-existe"));

        Assert.Equal(ErrorType.NotFound, result.Error!.Type);
    }

    [Fact]
    public async Task La_portada_pide_las_imagenes_de_portada_de_todos_los_listados()
    {
        var destacado = Articulo("d1"); destacado.CoverImageId = "img-d";
        var leido = Articulo("m1"); leido.CoverImageId = "img-m";
        var reciente = Articulo("r1"); reciente.CoverImageId = "img-r";
        _reader.Setup(r => r.GetFeaturedArticlesAsync(It.IsAny<int>(), It.IsAny<CancellationToken>())).ReturnsAsync([destacado]);
        _reader.Setup(r => r.GetMostReadArticlesAsync(GetHomePageHandler.MostReadCount, It.IsAny<CancellationToken>())).ReturnsAsync([leido]);
        _reader.Setup(r => r.GetPublishedArticlesAsync(1, GetHomePageHandler.RecentCount, ArticleListOrder.Newest, It.IsAny<CancellationToken>())).ReturnsAsync(([reciente], 7L));
        _reader.Setup(r => r.GetArticleCountsByCategoryAsync(It.IsAny<CancellationToken>())).ReturnsAsync(new Dictionary<string, long> { ["cat"] = 7 });

        var page = (await new GetHomePageHandler(_reader.Object).HandleAsync(new GetHomePageQuery())).Value;

        Assert.Equal(7, page.ArticleCounts["cat"]);
        Assert.Equal(["img-r", "img-d", "img-m"], page.Images.Keys);
    }

    [Theory]
    [InlineData(1, 1)]
    [InlineData(2, 0)]
    public async Task Los_mas_leidos_de_la_categoria_solo_van_en_la_primera_pagina(int pagina, int esperados)
    {
        _reader.Setup(r => r.GetCategoryBySlugAsync("energia", It.IsAny<CancellationToken>()))
            .ReturnsAsync(new CategoryResponseDto { Id = "raiz", Slug = "energia", IsActive = true });
        _reader.Setup(r => r.GetArticlesByCategoryAsync("raiz", pagina, GetCategoryPageHandler.PageSize, ArticleListOrder.Newest, It.IsAny<CancellationToken>()))
            .ReturnsAsync((new List<ArticleResponseDto>(), 0L));
        _reader.Setup(r => r.GetMostReadArticlesByCategoryAsync("raiz", GetCategoryPageHandler.MostReadCount, It.IsAny<CancellationToken>()))
            .ReturnsAsync([Articulo("m1")]);

        var page = (await new GetCategoryPageHandler(_reader.Object).HandleAsync(new GetCategoryPageQuery("energia", pagina))).Value;

        Assert.Equal(esperados, page.MostRead.Count);
    }

    [Fact]
    public async Task La_categoria_se_lista_en_el_orden_pedido()
    {
        _reader.Setup(r => r.GetCategoryBySlugAsync("energia", It.IsAny<CancellationToken>()))
            .ReturnsAsync(new CategoryResponseDto { Id = "raiz", Slug = "energia", IsActive = true });
        _reader.Setup(r => r.GetArticlesByCategoryAsync("raiz", 1, GetCategoryPageHandler.PageSize, ArticleListOrder.MostRead, It.IsAny<CancellationToken>()))
            .ReturnsAsync(([Articulo("m1")], 1L));

        var page = (await new GetCategoryPageHandler(_reader.Object)
            .HandleAsync(new GetCategoryPageQuery("energia", Order: ArticleListOrder.MostRead))).Value;

        Assert.Equal("m1", Assert.Single(page.Articles).Id);
        Assert.Equal(ArticleListOrder.MostRead, page.Order);
    }

    [Theory]
    [InlineData(0, 1)]
    [InlineData(3, 0)]
    public async Task Solo_la_busqueda_sin_resultados_propone_los_mas_leidos(long total, int sugerencias)
    {
        _reader.Setup(r => r.SearchArticlesAsync("paneles", 1, GetPublicationsPageHandler.PageSize, It.IsAny<CancellationToken>()))
            .ReturnsAsync((new List<ArticleResponseDto>(), total));
        _reader.Setup(r => r.GetMostReadArticlesAsync(GetPublicationsPageHandler.SuggestionCount, It.IsAny<CancellationToken>()))
            .ReturnsAsync([Articulo("m1")]);

        var page = (await new GetPublicationsPageHandler(_reader.Object).HandleAsync(new GetPublicationsPageQuery("paneles"))).Value;

        Assert.Equal(sugerencias, page.Suggestions.Count);
    }

    [Fact]
    public async Task Las_publicaciones_se_filtran_por_una_categoria_principal_con_articulos()
    {
        PrepararCategorias();
        _reader.Setup(r => r.GetArticlesByCategoryAsync("bat", 1, GetPublicationsPageHandler.PageSize, ArticleListOrder.MostRead, It.IsAny<CancellationToken>()))
            .ReturnsAsync(([Articulo("a1")], 1L));

        var page = (await new GetPublicationsPageHandler(_reader.Object)
            .HandleAsync(new GetPublicationsPageQuery(null, 1, "baterias", ArticleListOrder.MostRead))).Value;

        Assert.Equal("a1", Assert.Single(page.Items).Id);
        Assert.Equal("bat", page.Category!.Id);
        Assert.Equal(["bat", "pla"], page.Categories.Select(c => c.Id));
    }

    [Fact]
    public async Task Una_categoria_desconocida_no_filtra_las_publicaciones()
    {
        PrepararCategorias();
        _reader.Setup(r => r.GetPublishedArticlesAsync(1, GetPublicationsPageHandler.PageSize, ArticleListOrder.Newest, It.IsAny<CancellationToken>()))
            .ReturnsAsync(([Articulo("a1")], 1L));

        var page = (await new GetPublicationsPageHandler(_reader.Object).HandleAsync(new GetPublicationsPageQuery(null, 1, "inventada"))).Value;

        Assert.Null(page.Category);
        Assert.Single(page.Items);
    }

    /// <summary>Dos principales con artículos, una vacía, una inactiva y una subcategoría.</summary>
    private void PrepararCategorias()
    {
        _reader.Setup(r => r.GetCategoriesAsync(It.IsAny<CancellationToken>())).ReturnsAsync(
        [
            new CategoryResponseDto { Id = "pla", Slug = "placas", IsActive = true, Order = 2 },
            new CategoryResponseDto { Id = "bat", Slug = "baterias", IsActive = true, Order = 1 },
            new CategoryResponseDto { Id = "vac", Slug = "vacia", IsActive = true, Order = 3 },
            new CategoryResponseDto { Id = "ina", Slug = "inactiva", IsActive = false },
            new CategoryResponseDto { Id = "sub", Slug = "sub", ParentId = "pla", IsActive = true }
        ]);
        _reader.Setup(r => r.GetArticleCountsByCategoryAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Dictionary<string, long> { ["pla"] = 3, ["bat"] = 1, ["ina"] = 2 });
    }

    private static ArticleResponseDto Articulo(string id, string? categoryId = null) => new()
    {
        Id = id,
        Slug = id,
        Title = id,
        Status = "Publicado",
        CategoryId = categoryId,
        PublishedAt = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc)
    };

    private static PageResponseDto Pagina(string slug) => new() { Id = slug, Slug = slug, Title = slug };
}
