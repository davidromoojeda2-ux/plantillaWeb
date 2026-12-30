using System.Diagnostics;
using Application.DTOs.ContentBlocks;
using Application.Services;

namespace ArticleAutomation.Tests;

/// <summary>Un texto hecho a propósito no puede bloquear el servidor mientras se buscan sus enlaces.</summary>
public class EnlacesSinCosteCuadraticoTests
{
    [Theory]
    [InlineData("<a href=x>")]
    [InlineData("<a href=")]
    [InlineData("<a ")]
    [InlineData("<a href=\"")]
    [InlineData("<a href='x' href=y ")]
    public void Buscar_y_cambiar_enlaces_tarda_poco_con_un_texto_hostil(string piece)
    {
        var html = string.Concat(Enumerable.Repeat(piece, 60_000 / piece.Length));
        var block = new ContentParagraphBlockDto { Text = html };
        var clock = Stopwatch.StartNew();

        ArticleFormValidator.RemoveAnchors(html, _ => true, keepText: true);
        _ = ArticleFormValidator.LinksOf(block).Count();
        ArticleFormValidator.ReplaceLinks([block], new Dictionary<string, string> { ["https://a.es/x"] = "https://b.es/y" });
        LinkNormalizer.NormalizeHtml(html, new Uri("https://unautonomo.com"));

        Assert.True(clock.Elapsed < TimeSpan.FromSeconds(3), $"Tardó {clock.Elapsed.TotalSeconds:0.0} s.");
    }

    [Theory]
    [InlineData("<p><a href=\"/x\">Uno <b>dos</b></a> y <a class='c' HREF='/y' rel=\"nofollow\">tres</a></p>", "<p>Uno <b>dos</b> y tres</p>")]
    [InlineData("<a data-href=\"/z\" href=/w>Línea\n uno</a > fin", "Línea\n uno fin")]
    [InlineData("<a name=\"sin-enlace\">texto</a> y <abbr href=\"/x\">no</abbr>", "<a name=\"sin-enlace\">texto</a> y <abbr href=\"/x\">no</abbr>")]
    public void Los_enlaces_normales_se_reconocen_igual(string html, string expected) =>
        Assert.Equal(expected, ArticleFormValidator.RemoveAnchors(html, _ => true, keepText: true));
}
