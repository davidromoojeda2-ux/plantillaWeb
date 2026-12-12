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

    // «a» es un bloque «Anuncio»: ni al principio, ni al final, ni dos seguidos, y tres como máximo.
    [Theory]
    [InlineData("pap", "1")]
    [InlineData("ahpap", "3")]
    [InlineData("hpa", "")]
    [InlineData("hpaa", "")]
    [InlineData("hpaap", "2")]
    [InlineData("papapapap", "1,3,5")]
    public void Los_bloques_anuncio_marcan_el_sitio(string cuerpo, string esperado)
    {
        var body = new AdUnit { Name = "automática", AfterParagraph = 1 };
        var block = new AdUnit { Name = "bloque" };

        var ads = ContentBlockViewHelpers.BodyAds(Blocks(cuerpo), [body], [block]);

        if (esperado.Length > 0) Assert.All(ads.Values, units => Assert.Equal([block], units));
        else Assert.All(ads.Values, units => Assert.Equal([body], units));
        if (esperado.Length > 0) Assert.Equal(esperado, string.Join(",", ads.Keys.Order()));
    }

    [Fact]
    public void Sin_unidad_para_el_bloque_sigue_el_anuncio_automatico()
    {
        var body = new AdUnit { AfterParagraph = 1 };

        Assert.Equal([2], ContentBlockViewHelpers.BodyAds(Blocks("hphap"), [body], []).Keys);
        Assert.Equal([2], ContentBlockViewHelpers.BodyAds(Blocks("hphp"), [body], [new AdUnit()]).Keys);
    }

    private static List<ContentBlockDto> Blocks(string cuerpo) =>
        cuerpo.Select<char, ContentBlockDto>(c => c switch
        {
            'h' => new ContentHeadingBlockDto { Level = 2, Text = "Sección" },
            '3' => new ContentHeadingBlockDto { Level = 3, Text = "Subtítulo" },
            'a' => new ContentAdBlockDto(),
            _ => new ContentParagraphBlockDto()
        }).ToList();
}
