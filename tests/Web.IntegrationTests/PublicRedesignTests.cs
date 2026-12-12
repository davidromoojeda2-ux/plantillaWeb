using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using paginaWeb.PublicSite;
using Web.IntegrationTests.Infraestructura;

namespace Web.IntegrationTests;

/// <summary>Diseño público de la fase 6: estructura accesible, secciones y huecos de anuncio.</summary>
[Collection(SiteCollection.Name)]
public sealed partial class PublicRedesignTests(SiteFactory factory)
{
    [Theory]
    [InlineData("/")]
    [InlineData("/articulos/" + TestData.ArticuloSlug)]
    [InlineData("/categoria/" + TestData.CategoriaSlug)]
    [InlineData("/publicaciones")]
    [InlineData("/info/politica-de-cookies")]
    [InlineData("/quienes-somos")]
    [InlineData("/contacto")]
    public async Task Hay_un_solo_main_y_el_primer_enlace_lleva_a_el(string path)
    {
        using var client = factory.CreatePublicClient();

        var html = await client.GetStringAsync(path);

        Assert.Single(MainTag().Matches(html));
        Assert.Contains("<main id=\"contenido\"", html);
        var body = html[html.IndexOf("<body", StringComparison.Ordinal)..];
        Assert.Contains("href=\"#contenido\"", FirstLink().Match(body).Value);
    }

    [Fact]
    public async Task La_portada_muestra_sus_secciones_y_el_recuento_por_tema()
    {
        using var client = factory.CreatePublicClient();

        var html = System.Net.WebUtility.HtmlDecode(await client.GetStringAsync("/"));

        foreach (var titulo in new[] { "Lo último", "Más leídos", "Guías esenciales", "Explora por temas" })
            Assert.Contains($">{titulo}</h2>", html);
        // Dos de los tres artículos están también en la subcategoría: cuentan una vez.
        Assert.Contains("3 artículos", html);
    }

    [Fact]
    public async Task La_busqueda_sin_resultados_propone_los_mas_leidos()
    {
        using var client = factory.CreatePublicClient();

        var html = System.Net.WebUtility.HtmlDecode(await client.GetStringAsync("/publicaciones?q=zzzzinexistente"));

        Assert.Contains("Quizá te interese", html);
        Assert.Contains("/articulos/" + TestData.ArticuloDestacadoSlug, html);
    }

    [Theory]
    [InlineData("/")]
    [InlineData("/articulos/" + TestData.ArticuloSlug)]
    [InlineData("/categoria/" + TestData.CategoriaSlug)]
    [InlineData("/publicaciones")]
    public async Task Por_defecto_no_se_pinta_ningun_hueco_de_anuncio(string path)
    {
        using var client = factory.CreatePublicClient();

        Assert.DoesNotContain("ad-slot", await client.GetStringAsync(path));
    }

    [Theory]
    [InlineData("/", "ad-slot--leaderboard")]
    [InlineData("/articulos/" + TestData.ArticuloSlug, "ad-slot--sidebar")]
    public async Task Con_la_opcion_activa_se_reserva_el_hueco_etiquetado(string path, string formato)
    {
        // La fábrica padre libera la derivada (ver ComponentCatalogTests).
        var conHuecos = factory.WithWebHostBuilder(builder => builder.ConfigureTestServices(services =>
            services.Configure<AdSlotOptions>(options => options.ShowReserved = true)));
        using var client = conHuecos.CreateClient(new WebApplicationFactoryClientOptions { BaseAddress = new Uri(SiteFactory.BaseUrl) });

        var html = await client.GetStringAsync(path);

        Assert.Contains(formato, html);
        Assert.Contains("aria-label=\"Publicidad\"", html);
    }

    [GeneratedRegex("<main[ >]")]
    private static partial Regex MainTag();

    [GeneratedRegex("<a [^>]*>")]
    private static partial Regex FirstLink();
}
