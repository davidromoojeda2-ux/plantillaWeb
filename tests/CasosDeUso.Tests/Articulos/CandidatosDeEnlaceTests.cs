using Application.Interfaces;
using Application.Services;
using Domain.Entities;
using Moq;

namespace CasosDeUso.Tests.Articulos;

/// <summary>Los enlaces que se ofrecen a la IA no incluyen el propio artículo.</summary>
public class CandidatosDeEnlaceTests
{
    private readonly Mock<IArticleRepository> _repo = new();

    private static Article Article(string id) => new() { Id = id, Slug = $"slug-{id}", Title = $"Título {id}" };

    private ArticleService Service() => new(_repo.Object);

    [Fact]
    public async Task Sin_excluir_nada_devuelve_los_que_encuentra_la_busqueda()
    {
        _repo.Setup(r => r.SearchAsync("baterías", 0, 5)).ReturnsAsync([Article("a1"), Article("a2")]);

        var result = await Service().GetInternalLinkCandidatesAsync("baterías");

        Assert.Equal(["slug-a1", "slug-a2"], result.Select(c => c.Slug));
    }

    [Fact]
    public async Task Excluye_el_propio_articulo_y_completa_con_el_siguiente()
    {
        _repo.Setup(r => r.SearchAsync("baterías", 0, 3)).ReturnsAsync([Article("a1"), Article("a2"), Article("a3")]);

        var result = await Service().GetInternalLinkCandidatesAsync("baterías", take: 2, excludeArticleId: "a1");

        Assert.Equal(["slug-a2", "slug-a3"], result.Select(c => c.Slug));
    }

    [Fact]
    public async Task Excluye_el_propio_articulo_tambien_cuando_usa_los_recientes()
    {
        _repo.Setup(r => r.SearchAsync(It.IsAny<string>(), 0, It.IsAny<int>())).ReturnsAsync([]);
        _repo.Setup(r => r.GetPublishedAsync(0, 3)).ReturnsAsync([Article("a1"), Article("a2"), Article("a3")]);

        var result = await Service().GetInternalLinkCandidatesAsync("nada", take: 2, excludeArticleId: "a2");

        Assert.Equal(["slug-a1", "slug-a3"], result.Select(c => c.Slug));
    }

    [Fact]
    public async Task Si_la_busqueda_falla_usa_los_recientes_sin_el_propio_articulo()
    {
        _repo.Setup(r => r.SearchAsync(It.IsAny<string>(), 0, It.IsAny<int>())).ThrowsAsync(new InvalidOperationException());
        _repo.Setup(r => r.GetPublishedAsync(0, 6)).ReturnsAsync([Article("a1"), Article("a2")]);

        var result = await Service().GetInternalLinkCandidatesAsync("x", excludeArticleId: "a1");

        Assert.Equal(["slug-a2"], result.Select(c => c.Slug));
    }
}
