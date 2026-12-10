using Application.Configuration;
using Application.DTOs;
using paginaWeb.Models.Home;

namespace ContenidoBloques.Tests;

public class HomePageViewModelTests
{
    [Fact]
    public void El_hero_completa_los_cupos_con_los_ultimos_articulos()
    {
        var recent = Enumerable.Range(1, 7)
            .Select(i => Article($"reciente-{i}", DateTime.Today.AddDays(-i)))
            .ToList();

        var featured = new List<ArticleResponseDto>
        {
            Article("destacado-1", DateTime.Today.AddDays(-10), featured: true)
        };

        var model = CreateModel(recent, featured);

        Assert.Equal(ArticleDisplayLimits.HeroFeaturedLimit, model.Hero.Images.Count);
        Assert.Equal("/img/destacado-1.jpg", model.Hero.Images[0].Url);
        Assert.Contains(model.Hero.Images, img => img.Url == "/img/reciente-1.jpg");
        Assert.Contains(model.Hero.Images, img => img.Url == "/img/reciente-4.jpg");
    }

    [Fact]
    public void El_hero_no_supera_el_limite_configurado()
    {
        var featured = Enumerable.Range(1, 8)
            .Select(i => Article($"destacado-{i}", DateTime.Today.AddDays(-i), featured: true))
            .ToList();

        var model = CreateModel([], featured);

        Assert.Equal(ArticleDisplayLimits.HeroFeaturedLimit, model.Hero.Images.Count);
        Assert.Equal("/img/destacado-1.jpg", model.Hero.Images[0].Url);
    }

    [Fact]
    public void El_hero_omite_los_articulos_sin_portada()
    {
        var featured = new List<ArticleResponseDto>
        {
            Article("con-portada", DateTime.Today, featured: true),
            Article("sin-portada", DateTime.Today.AddDays(-1), featured: true, withCover: false)
        };

        var model = CreateModel([], featured);

        var image = Assert.Single(model.Hero.Images);
        Assert.Equal("/img/con-portada.jpg", image.Url);
    }

    [Fact]
    public void Lo_ultimo_tiene_una_destacada_y_cuatro_en_la_rejilla()
    {
        var recent = Enumerable.Range(1, 7).Select(i => Article($"r{i}", DateTime.Today.AddDays(-i))).ToList();

        var model = CreateModel(recent, []);

        Assert.Equal("r1", model.Lead!.Title);
        Assert.Equal(["r2", "r3", "r4", "r5"], model.Latest.Select(p => p.Title));
        Assert.Empty(model.Guides);
    }

    [Fact]
    public void Las_guias_dejan_para_el_final_lo_que_ya_esta_en_lo_ultimo()
    {
        var repetido = Article("repetido", DateTime.Today, featured: true);
        var otros = Enumerable.Range(1, 3).Select(i => Article($"d{i}", DateTime.Today.AddDays(-i), featured: true));

        var model = CreateModel([repetido], [repetido, .. otros]);

        Assert.Equal(["d1", "d2", "d3"], model.Guides.Select(g => g.Title));
    }

    [Fact]
    public void Los_temas_son_categorias_principales_activas_con_articulos()
    {
        CategoryResponseDto[] categories =
        [
            new() { Id = "b", Name = "Baterías", IsActive = true, Order = 2 },
            new() { Id = "a", Name = "Solar", IsActive = true, Order = 1 },
            new() { Id = "a1", Name = "Autoconsumo", IsActive = true, ParentId = "a" },
            new() { Id = "c", Name = "Vacía", IsActive = true },
            new() { Id = "d", Name = "Inactiva", IsActive = false }
        ];
        var counts = new Dictionary<string, long> { ["a"] = 5, ["b"] = 2, ["d"] = 9 };

        var model = HomePageViewModelFactory.Create(
            [], [], categories, new Dictionary<string, ImageMetadataResponseDto>(), slug => slug, articleCounts: counts);

        Assert.Equal([("Solar", 5L), ("Baterías", 2L)], model.Topics.Select(t => (t.Name, t.ArticleCount)));
        Assert.Null(model.Lead);
    }

    private static HomePageViewModel CreateModel(
        IReadOnlyList<ArticleResponseDto> recent,
        IReadOnlyList<ArticleResponseDto> featured) =>
        HomePageViewModelFactory.Create(
            recent,
            featured,
            [],
            new Dictionary<string, ImageMetadataResponseDto>(),
            slug => $"/articulos/{slug}");

    private static ArticleResponseDto Article(string slug, DateTime publishedAt, bool featured = false, bool withCover = true) => new()
    {
        Id = slug,
        Title = slug,
        Slug = slug,
        Summary = "Resumen de prueba",
        Author = "Redacción",
        Status = "Publicado",
        PublishedAt = publishedAt,
        Featured = featured,
        CoverImageUrl = withCover ? $"/img/{slug}.jpg" : null
    };
}
