using Application.DTOs.ContentBlocks;
using Domain.Entities;
using paginaWeb.Helpers;

namespace ContenidoBloques.Tests;

/// <summary>Posición del anuncio dentro del cuerpo del artículo (cambio fase-6-diseno-publico).</summary>
public class AdPositionTests
{
    [Theory]
    [InlineData("phphp", null)]          // dos secciones: sin anuncio
    [InlineData("h3p3p3", null)]         // los subtítulos no cuentan
    [InlineData("hphphp", 2)]
    [InlineData("phppphphp", 5)]
    [InlineData("hhhpppppp", 2)]         // nunca la primera sección
    public void Va_ante_la_seccion_mas_cercana_a_la_mitad(string cuerpo, int? esperado)
    {
        Assert.Equal(esperado, ContentBlockViewHelpers.AdPosition(Blocks(cuerpo)));
    }

    // «Tras el párrafo N»: la posición es el bloque siguiente. Sin N, la de la prueba anterior.
    [Theory]
    [InlineData("hphphp", 1, 2)]
    [InlineData("hpphp", 2, 3)]
    [InlineData("hphphp", null, 2)]
    [InlineData("hp", 1, null)]          // cerraría el artículo
    [InlineData("hphp", 5, null)]        // no llega a ese párrafo
    [InlineData("hphp", null, null)]     // sin mitad clara: menos de tres secciones
    public void Coloca_la_unidad_tras_su_parrafo(string cuerpo, int? parrafo, int? esperado)
    {
        var positions = ContentBlockViewHelpers.BodyAds(Blocks(cuerpo), [new AdUnit { AfterParagraph = parrafo }]);

        Assert.Equal(esperado is { } at ? [at] : [], positions.Keys);
    }

    [Fact]
    public void No_junta_dos_anuncios_en_el_mismo_sitio()
    {
        var fixedUnit = new AdUnit { Name = "fija", AfterParagraph = 1 };
        var middle = new AdUnit { Name = "mitad" };

        Assert.Equal([fixedUnit], ContentBlockViewHelpers.BodyAds(Blocks("hphphp"), [fixedUnit, middle])[2]);

        var (mobile, desktop) = (fixedUnit with { Devices = AdDevices.Movil }, middle with { Devices = AdDevices.Escritorio });
        Assert.Equal([mobile, desktop], ContentBlockViewHelpers.BodyAds(Blocks("hphphp"), [mobile, desktop])[2]);
    }

    private static List<ContentBlockDto> Blocks(string cuerpo) =>
        cuerpo.Select<char, ContentBlockDto>(c => c switch
        {
            'h' => new ContentHeadingBlockDto { Level = 2, Text = "Sección" },
            '3' => new ContentHeadingBlockDto { Level = 3, Text = "Subtítulo" },
            _ => new ContentParagraphBlockDto()
        }).ToList();
}
