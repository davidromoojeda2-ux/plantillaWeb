using Application.DTOs;
using Application.DTOs.ContentBlocks;
using paginaWeb.Models;

namespace Seo.Tests;

public class GoogleAdsDisclosureTests
{
    private static PageResponseDto Page(string slug, string text) => new()
    {
        Slug = slug,
        Blocks = [new ContentParagraphBlockDto { Text = text }]
    };

    [Theory]
    [InlineData("politica-de-privacidad")]
    [InlineData("politica-de-cookies")]
    public void ShouldShow_PaginaLegalSinMencionarAdSense_DevuelveTrue(string slug)
    {
        Assert.True(GoogleAdsDisclosure.ShouldShow(Page(slug, "Usamos cookies técnicas necesarias.")));
    }

    [Fact]
    public void ShouldShow_TextoGuardadoYaMencionaAdSense_DevuelveFalse()
    {
        var page = Page("politica-de-cookies", "La publicidad la sirve Google AdSense.");

        Assert.False(GoogleAdsDisclosure.ShouldShow(page));
    }

    [Theory]
    [InlineData("aviso-legal")]
    [InlineData("terminos-de-uso")]
    public void ShouldShow_OtrasPaginas_DevuelveFalse(string slug)
    {
        Assert.False(GoogleAdsDisclosure.ShouldShow(Page(slug, "Texto sin publicidad.")));
    }

    [Fact]
    public void ShouldShow_PaginaNula_DevuelveFalse()
    {
        Assert.False(GoogleAdsDisclosure.ShouldShow(null));
    }
}
