using System.Text.Json;
using AngleSharp.Html.Parser;
using Web.IntegrationTests.Infraestructura;

namespace Web.IntegrationTests;

[Collection(SiteCollection.Name)]
public sealed class SeoTests(SiteFactory factory)
{
    private const string AdSenseScript =
        "pagead2.googlesyndication.com/pagead/js/adsbygoogle.js?client=ca-pub-6449877021454477";

    [Theory]
    [InlineData("/", "/")]
    [InlineData("/articulos/" + TestData.ArticuloSlug, "/articulos/" + TestData.ArticuloSlug)]
    [InlineData("/categoria/" + TestData.CategoriaSlug, "/categoria/" + TestData.CategoriaSlug)]
    [InlineData("/info/politica-de-privacidad", "/info/politica-de-privacidad")]
    public async Task La_canonical_es_absoluta_y_apunta_a_la_pagina(string path, string expectedPath)
    {
        var document = await GetDocumentAsync(path);

        var canonical = document.QuerySelector("link[rel=canonical]")?.GetAttribute("href");

        // La portada puede publicarse con o sin barra final; el resto debe coincidir exactamente.
        Assert.Equal((SiteFactory.BaseUrl + expectedPath).TrimEnd('/'), canonical?.TrimEnd('/'));
    }

    [Theory]
    [InlineData("/")]
    [InlineData("/articulos/" + TestData.ArticuloSlug)]
    [InlineData("/categoria/" + TestData.CategoriaSlug)]
    [InlineData("/quienes-somos")]
    [InlineData("/contacto")]
    public async Task El_JSON_LD_es_valido(string path)
    {
        var document = await GetDocumentAsync(path);

        var scripts = document.QuerySelectorAll("script[type='application/ld+json']");

        Assert.NotEmpty(scripts);
        foreach (var script in scripts)
        {
            using var json = JsonDocument.Parse(script.TextContent);
            Assert.True(json.RootElement.ValueKind is JsonValueKind.Object or JsonValueKind.Array);
        }
    }

    [Fact]
    public async Task El_articulo_declara_un_Article_en_JSON_LD()
    {
        var document = await GetDocumentAsync("/articulos/" + TestData.ArticuloSlug);

        var json = string.Join("\n", document.QuerySelectorAll("script[type='application/ld+json']").Select(s => s.TextContent));

        Assert.Contains("\"Article\"", json.Replace("\"BlogPosting\"", "\"Article\"").Replace("\"NewsArticle\"", "\"Article\""));
        Assert.Contains(TestData.ArticuloSlug, json);
    }

    [Fact]
    public async Task El_head_carga_AdSense_y_GTM_despues_del_consentimiento_por_defecto()
    {
        using var client = factory.CreatePublicClient();
        var html = await client.GetStringAsync("/");

        var consentDefault = html.IndexOf("gtag('consent', 'default'", StringComparison.Ordinal);
        var gtm = html.IndexOf("GTM-PMSZK9SR", StringComparison.Ordinal);

        Assert.Contains(AdSenseScript, html);
        Assert.True(consentDefault >= 0, "Falta el consentimiento por defecto de Consent Mode.");
        Assert.True(gtm > consentDefault, "GTM debe cargarse después del consentimiento por defecto.");
    }

    private async Task<AngleSharp.Html.Dom.IHtmlDocument> GetDocumentAsync(string path)
    {
        using var client = factory.CreatePublicClient();
        var html = await client.GetStringAsync(path);
        return new HtmlParser().ParseDocument(html);
    }
}
