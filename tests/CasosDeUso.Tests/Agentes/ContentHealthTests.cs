using Application.Agents;
using Application.DTOs;
using Application.Interfaces;
using Application.Seo;
using Application.Services;
using Domain.ContentBlocks;
using Domain.Entities;
using Domain.ValueObjects;
using Moq;

namespace CasosDeUso.Tests.Agentes;

/// <summary>Fija los textos de <c>content_health</c>: los lee un agente y no pueden cambiar.</summary>
public class ContentHealthTests
{
    private static readonly DateTime Now = new(2026, 12, 1, 10, 0, 0, DateTimeKind.Utc);

    private static ContentHeadingBlock Heading() => new() { Text = PlainText.Create("Un subtítulo") };

    private static ContentImageBlock Image(string alt, string? imageId = null) =>
        new() { ImageId = imageId, Url = SafeUrl.CreateImageUrl("/uploads/a.webp"), Alt = PlainText.Create(alt) };

    private static ContentParagraphBlock Words(int count) =>
        new() { Text = RichText.Create(null, string.Join(' ', Enumerable.Repeat("palabra", count))) };

    private static ContentParagraphBlock LinkTo(string slug) =>
        new() { Text = RichText.Create($"<a href=\"/articulos/{slug}\">enlace</a>", string.Empty) };

    /// <summary>Artículo sin avisos: se le cambia un solo dato en cada prueba. Enlaza al otro y el otro lo enlaza.</summary>
    private static Article Healthy(Action<Article>? change = null)
    {
        var article = new Article
        {
            Id = "a1",
            Title = "Baterías para autoconsumo",
            Slug = "baterias-para-autoconsumo",
            Summary = new string('r', 100),
            CategoryId = "c1",
            CoverImageUrl = "/uploads/portada.webp",
            Blocks = [Heading(), Words(320)]
        };
        change?.Invoke(article);
        article.Blocks.Add(LinkTo("otro"));
        article.Publicar(Now);
        article.UpdatedAt = Now;
        return article;
    }

    private static async Task<IReadOnlyList<string>> IssuesOfAsync(Article article, params (string Id, string Alt)[] library)
    {
        var repo = new Mock<IArticleRepository>();
        var other = new Article { Id = "a2", Slug = "otro", Title = "Otro", Summary = "Resumen", Blocks = [LinkTo("baterias-para-autoconsumo")] };
        other.Publicar(Now);
        repo.Setup(r => r.GetAllPublishedAsync()).ReturnsAsync([article, other]);
        var search = new Mock<IAgentArticleSearch>();
        search.Setup(s => s.SearchAsync(null, ArticleStatus.EnRevision, 0, 1, It.IsAny<CancellationToken>()))
            .ReturnsAsync(([], 2));
        var comments = new Mock<ICommentService>();
        comments.Setup(c => c.GetPendingAsync()).ReturnsAsync([]);

        var redirects = new Mock<IRedirectRepository>();
        redirects.Setup(r => r.GetAllAsync(It.IsAny<CancellationToken>())).ReturnsAsync([]);
        var images = new Mock<IImageService>();
        images.Setup(i => i.GetVariantsDictAsync(It.IsAny<IEnumerable<string>>()))
            .ReturnsAsync(library.ToDictionary(l => l.Id, l => new ImageMetadataResponseDto { Id = l.Id, Alt = l.Alt }));

        var report = (await new GetContentHealthHandler(
                new SeoAnalysis(repo.Object, redirects.Object, images.Object, new FixedClock(Now)), search.Object, comments.Object)
            .HandleAsync(new GetContentHealthQuery())).Value;
        return report.Articles.SingleOrDefault(a => a.Id == "a1")?.Issues ?? [];
    }

    [Fact]
    public async Task Un_articulo_sano_no_tiene_avisos() => Assert.Empty(await IssuesOfAsync(Healthy()));

    [Fact]
    public async Task Avisa_de_un_titulo_de_mas_de_65_caracteres()
    {
        var title = new string('t', 66);
        Assert.Equal(
            [$"Título de 66 caracteres: Google puede cortarlo (máximo recomendado 65)."],
            await IssuesOfAsync(Healthy(a => a.Title = title)));
    }

    [Theory]
    [InlineData(69)]
    [InlineData(161)]
    public async Task Avisa_de_un_resumen_fuera_de_70_a_160(int length) =>
        Assert.Equal(
            [$"Resumen de {length} caracteres (recomendado entre 70 y 160)."],
            await IssuesOfAsync(Healthy(a => a.Summary = new string('r', length))));

    [Theory]
    [InlineData(70)]
    [InlineData(160)]
    public async Task Acepta_un_resumen_en_el_limite(int length) =>
        Assert.Empty(await IssuesOfAsync(Healthy(a => a.Summary = new string('r', length))));

    [Fact]
    public async Task Avisa_si_no_hay_ninguna_imagen() =>
        Assert.Equal(["Sin imágenes."], await IssuesOfAsync(Healthy(a => a.CoverImageUrl = null)));

    [Fact]
    public async Task Avisa_de_una_imagen_sin_texto_alternativo() =>
        Assert.Equal(
            ["Tiene imágenes sin texto alternativo."],
            await IssuesOfAsync(Healthy(a => a.Blocks = [Heading(), Words(320), Image("")])));

    [Fact]
    public async Task Una_imagen_sin_texto_en_el_bloque_pero_con_texto_en_la_biblioteca_no_avisa() =>
        Assert.Empty(await IssuesOfAsync(
            Healthy(a => a.Blocks = [Heading(), Words(320), Image("", "img1")]),
            ("img1", "Paneles en un tejado")));

    [Fact]
    public async Task Una_imagen_sin_texto_en_el_bloque_ni_en_la_biblioteca_avisa() =>
        Assert.Equal(
            ["Tiene imágenes sin texto alternativo."],
            await IssuesOfAsync(
                Healthy(a => a.Blocks = [Heading(), Words(320), Image("", "img1")]),
                ("img1", "")));

    [Fact]
    public async Task Avisa_si_no_hay_categoria() =>
        Assert.Equal(["Sin categoría."], await IssuesOfAsync(Healthy(a => a.CategoryId = null)));

    [Fact]
    public async Task Avisa_si_no_hay_subtitulos() =>
        Assert.Equal(["Sin subtítulos."], await IssuesOfAsync(Healthy(a => a.Blocks = [Words(320)])));

    [Fact]
    public async Task Avisa_de_un_texto_de_menos_de_300_palabras() =>
        Assert.Equal(
            ["Texto corto: 12 palabras."],
            await IssuesOfAsync(Healthy(a => a.Blocks = [Heading(), Words(10)])));

    [Fact]
    public async Task Avisa_de_un_articulo_sin_editar_en_mas_de_12_meses()
    {
        var article = Healthy();
        article.UpdatedAt = Now.AddMonths(-12).AddDays(-1);
        Assert.Equal(["Sin actualizar desde hace más de 12 meses."], await IssuesOfAsync(article));
    }

    [Fact]
    public async Task Un_articulo_de_justo_12_meses_no_esta_desactualizado()
    {
        var article = Healthy();
        article.UpdatedAt = Now.AddMonths(-12);
        Assert.Empty(await IssuesOfAsync(article));
    }

    [Fact]
    public async Task Los_avisos_salen_en_el_orden_de_siempre()
    {
        var article = Healthy(a =>
        {
            a.Title = new string('t', 70);
            a.Summary = "corto";
            a.CategoryId = null;
            a.Blocks = [Words(5)];
            a.CoverImageUrl = null;
        });

        Assert.Equal(
        [
            "Título de 70 caracteres: Google puede cortarlo (máximo recomendado 65).",
            "Resumen de 5 caracteres (recomendado entre 70 y 160).",
            "Sin imágenes.",
            "Sin categoría.",
            "Sin subtítulos.",
            "Texto corto: 5 palabras."
        ], await IssuesOfAsync(article));
    }

    [Fact]
    public async Task Al_recortar_salen_primero_los_articulos_con_errores_y_despues_los_de_mas_avisos()
    {
        // GetAllPublishedAsync da del más nuevo al más antiguo: los peores son los últimos.
        List<Article> published = [];
        for (var i = 0; i < 60; i++)
        {
            var article = Healthy(a => (a.Id, a.Slug, a.CategoryId) = ($"r{i}", $"reciente-{i}", null));
            published.Add(article);
        }

        // Muchos avisos y ningún error; el otro, menos avisos pero con un error. Manda el error.
        var manyWarnings = Healthy(a =>
            (a.Id, a.Slug, a.Title, a.CategoryId, a.CoverImageUrl, a.Blocks) = ("muchos", "otro", "Muchos", null, null, [Words(5)]));
        var withError = Healthy(a => (a.Id, a.Slug, a.Summary) = ("error", "con-error", ""));
        published.AddRange([manyWarnings, withError]);

        var repo = new Mock<IArticleRepository>();
        repo.Setup(r => r.GetAllPublishedAsync()).ReturnsAsync(published);
        var search = new Mock<IAgentArticleSearch>();
        search.Setup(s => s.SearchAsync(null, ArticleStatus.EnRevision, 0, 1, It.IsAny<CancellationToken>())).ReturnsAsync(([], 0));
        var comments = new Mock<ICommentService>();
        comments.Setup(c => c.GetPendingAsync()).ReturnsAsync([]);
        var redirects = new Mock<IRedirectRepository>();
        redirects.Setup(r => r.GetAllAsync(It.IsAny<CancellationToken>())).ReturnsAsync([]);
        var images = new Mock<IImageService>();
        images.Setup(i => i.GetVariantsDictAsync(It.IsAny<IEnumerable<string>>())).ReturnsAsync([]);

        var report = (await new GetContentHealthHandler(
                new SeoAnalysis(repo.Object, redirects.Object, images.Object, new FixedClock(Now)), search.Object, comments.Object)
            .HandleAsync(new GetContentHealthQuery(Take: 5))).Value;

        Assert.Equal(62, report.ArticlesWithIssues);
        Assert.Equal(5, report.Articles.Count);
        Assert.Equal(["error", "muchos", "r0"], report.Articles.Take(3).Select(a => a.Id));
        Assert.True(report.Articles[0].Issues.Count < report.Articles[1].Issues.Count);
    }
}
