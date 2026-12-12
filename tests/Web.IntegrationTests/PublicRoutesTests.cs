using System.Net;
using Web.IntegrationTests.Infraestructura;

namespace Web.IntegrationTests;

[Collection(SiteCollection.Name)]
public sealed class PublicRoutesTests(SiteFactory factory)
{
    [Theory]
    [InlineData("/")]
    [InlineData("/articulos/" + TestData.ArticuloSlug)]
    [InlineData("/categoria/" + TestData.CategoriaSlug)]
    [InlineData("/publicaciones")]
    [InlineData("/publicaciones?q=paneles")]
    [InlineData("/info/politica-de-privacidad")]
    [InlineData("/info/politica-de-cookies")]
    [InlineData("/info/aviso-legal")]
    [InlineData("/quienes-somos")]
    [InlineData("/contacto")]
    public async Task Las_paginas_publicas_responden_con_html(string path)
    {
        using var client = factory.CreatePublicClient();

        var response = await client.GetAsync(path);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("text/html", response.Content.Headers.ContentType?.MediaType);
    }

    [Theory]
    [InlineData("/robots.txt", "text/plain")]
    [InlineData("/ads.txt", "text/plain")]
    [InlineData("/sitemap.xml", "application/xml")]
    [InlineData("/sitemaps/paginas.xml", "application/xml")]
    [InlineData("/sitemaps/blog.xml", "application/xml")]
    [InlineData("/sitemaps/categorias.xml", "application/xml")]
    public async Task Los_archivos_para_buscadores_responden(string path, string mediaType)
    {
        using var client = factory.CreatePublicClient();

        var response = await client.GetAsync(path);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(mediaType, response.Content.Headers.ContentType?.MediaType);
    }

    [Theory]
    [InlineData("/articulos/no-existe")]
    [InlineData("/articulos/" + TestData.BorradorSlug)]
    [InlineData("/categoria/no-existe")]
    [InlineData("/info/no-existe")]
    public async Task Lo_que_no_existe_o_no_esta_publicado_devuelve_404(string path)
    {
        using var client = factory.CreatePublicClient();

        var response = await client.GetAsync(path);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Buscar_redirige_a_publicaciones_con_la_consulta()
    {
        using var client = factory.CreatePublicClient(followRedirects: false);

        var response = await client.GetAsync("/buscar?q=paneles");

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.StartsWith("/publicaciones", response.Headers.Location?.OriginalString);
        Assert.Contains("q=paneles", response.Headers.Location?.OriginalString);
    }

    [Fact]
    public async Task Ads_txt_declara_el_editor_de_AdSense()
    {
        using var client = factory.CreatePublicClient();

        var body = await client.GetStringAsync("/ads.txt");

        Assert.Equal("google.com, pub-6449877021454477, DIRECT, f08c47fec0942fa0", body); // el archivo estático de antes
    }

    [Fact]
    public async Task El_sitemap_del_blog_incluye_publicados_y_no_borradores()
    {
        using var client = factory.CreatePublicClient();

        var body = await client.GetStringAsync("/sitemaps/blog.xml");

        Assert.Contains($"{SiteFactory.BaseUrl}/articulos/{TestData.ArticuloSlug}", body);
        Assert.DoesNotContain(TestData.BorradorSlug, body);
    }
}
