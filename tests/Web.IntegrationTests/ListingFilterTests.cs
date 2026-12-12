using AngleSharp.Html.Parser;
using Domain.Entities;
using Infrastructure.Persistence;
using Microsoft.Extensions.DependencyInjection;
using MongoDB.Driver;
using paginaWeb.Models;
using Web.IntegrationTests.Infraestructura;

namespace Web.IntegrationTests;

/// <summary>Filtros y selector «Ordenar» de los listados, y pie (cambio <c>filtros-listados-y-pie</c>).</summary>
[Collection(SiteCollection.Name)]
public sealed class ListingFilterTests(SiteFactory factory)
{
    private const string Ruta = "/categoria/" + TestData.CategoriaSlug;

    [Theory]
    [InlineData("", "", TestData.ArticuloSlug, TestData.ArticuloDestacadoSlug, TestData.ArticuloSubcategoriaSlug)]
    [InlineData("?orden=mas-leidos", "mas-leidos", TestData.ArticuloDestacadoSlug, TestData.ArticuloSlug, TestData.ArticuloSubcategoriaSlug)]
    [InlineData("?orden=inventado", "", TestData.ArticuloSlug, TestData.ArticuloDestacadoSlug, TestData.ArticuloSubcategoriaSlug)]
    public async Task El_listado_sigue_el_orden_elegido(string consulta, string opcion, params string[] slugs)
    {
        await factory.ResetViewCountsAsync();
        await factory.ClearOutputCacheAsync();
        using var client = factory.CreatePublicClient();

        // La visita sin orden deja la página en la caché: el orden debe tener su propia entrada.
        await client.GetAsync(Ruta);
        var documento = await AbrirAsync(client, Ruta + consulta);

        var enlaces = documento.QuerySelectorAll(".page-hero__headline a, .post-grid .post-card h3 a").Select(a => a.GetAttribute("href"));
        Assert.Equal(slugs.Select(slug => "/articulos/" + slug), enlaces);
        Assert.Equal(opcion, documento.QuerySelector("#orden option[selected]")?.GetAttribute("value"));
    }

    [Fact]
    public async Task El_orden_no_cambia_la_canonical()
    {
        using var client = factory.CreatePublicClient();

        var documento = await AbrirAsync(client, Ruta + "?orden=mas-leidos");

        Assert.EndsWith(Ruta, documento.QuerySelector("link[rel=canonical]")?.GetAttribute("href"));
    }

    [Fact]
    public void La_paginacion_conserva_el_orden()
    {
        Assert.Equal("mas-leidos", PaginationViewModel.ForCategory(1, 3, "x", "mas-leidos").GetRouteData(2)["orden"]);
        Assert.DoesNotContain("orden", PaginationViewModel.ForCategory(1, 3, "x").GetRouteData(2).Keys);
    }

    [Theory]
    [InlineData("/categoria/" + TestData.CategoriaSlug, "Todas")]
    [InlineData("/categoria/" + TestData.SubcategoriaSlug, "Autoconsumo")]
    public async Task La_categoria_filtra_por_sus_subcategorias(string ruta, string activo)
    {
        using var client = factory.CreatePublicClient();

        var documento = await AbrirAsync(client, ruta);

        Assert.Equal([Ruta, "/categoria/" + TestData.SubcategoriaSlug], documento.QuerySelectorAll(".filter-chip").Select(a => a.GetAttribute("href")));
        Assert.Equal(activo, documento.QuerySelector(".filter-chip[aria-current=page]")?.TextContent);
        Assert.Null(documento.QuerySelector(".page-hero aside"));
    }

    [Fact]
    public async Task Una_categoria_sin_subcategorias_no_muestra_filtros()
    {
        var categorias = factory.Services.GetRequiredService<MongoDbContext>().Categories;
        var sola = new Category { Id = "c00000000000000000000099", Name = "Sin hijas", Slug = "sin-hijas", Order = 9 };
        await categorias.InsertOneAsync(sola);
        try
        {
            using var client = factory.CreatePublicClient();

            var documento = await AbrirAsync(client, "/categoria/sin-hijas");

            Assert.Equal("Sin hijas", documento.QuerySelector("h1")?.TextContent);
            Assert.Null(documento.QuerySelector(".filter-bar"));
        }
        finally
        {
            await categorias.DeleteOneAsync(c => c.Id == sola.Id);
            await factory.ClearOutputCacheAsync();
        }
    }

    [Fact]
    public async Task Publicaciones_filtra_y_ordena_sin_indexar_la_vista_filtrada()
    {
        await factory.ResetViewCountsAsync();
        await factory.ClearOutputCacheAsync();
        using var client = factory.CreatePublicClient();

        var todas = await AbrirAsync(client, "/publicaciones");
        var filtrada = await AbrirAsync(client, $"/publicaciones?categoria={TestData.CategoriaSlug}&orden=mas-leidos");

        Assert.Equal("Todas", todas.QuerySelector(".filter-chip[aria-current]")?.TextContent);
        Assert.Null(todas.QuerySelector("meta[name=robots]"));
        Assert.Equal("Energía solar", filtrada.QuerySelector(".filter-chip[aria-current]")?.TextContent);
        Assert.Equal("/articulos/" + TestData.ArticuloDestacadoSlug, filtrada.QuerySelector(".post-grid h3 a")?.GetAttribute("href"));
        Assert.Equal("noindex, follow", filtrada.QuerySelector("meta[name=robots]")?.GetAttribute("content"));
        // El formulario conserva el filtro aunque no haya JavaScript.
        Assert.Equal(TestData.CategoriaSlug, filtrada.QuerySelector(".sort-form input[name=categoria]")?.GetAttribute("value"));
    }

    [Fact]
    public async Task La_busqueda_no_muestra_filtros_ni_orden()
    {
        using var client = factory.CreatePublicClient();

        var documento = await AbrirAsync(client, "/publicaciones?q=paneles");

        Assert.Null(documento.QuerySelector(".filter-bar"));
    }

    [Fact]
    public async Task Quienes_somos_y_Contacto_van_bajo_la_descripcion_del_pie()
    {
        using var client = factory.CreatePublicClient();

        var documento = await AbrirAsync(client, "/");

        foreach (var ruta in new[] { "/quienes-somos", "/contacto" })
            Assert.NotNull(Assert.Single(documento.QuerySelectorAll($".site-footer a[href='{ruta}']")).Closest(".site-footer__brand"));
    }

    private static async Task<AngleSharp.Html.Dom.IHtmlDocument> AbrirAsync(HttpClient client, string ruta) =>
        new HtmlParser().ParseDocument(await client.GetStringAsync(ruta));
}
