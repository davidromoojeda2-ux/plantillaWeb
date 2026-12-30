using Application.Advertising;
using Application.DTOs.ContentBlocks;
using Application.Seo;
using Domain.Entities;
using static CasosDeUso.Tests.Seo.SeoTestData;

namespace CasosDeUso.Tests.Seo;

/// <summary>Reparto de los enlaces internos (cambio calidad-contenido-ia-y-anuncios).</summary>
public class InternalLinkPlacementTests
{
    private static readonly Uri Site = new("https://unautonomo.com");
    private static readonly IReadOnlySet<int> NoAds = new HashSet<int>();

    private static readonly InternalLinkGraph Graph = new(
        "abcde".Select(c => Published(c.ToString())), [Redirect("/articulos/antiguo", "/articulos/a")], Site);

    /// <summary>
    /// «h» encabezado, «3» subtítulo, «p» párrafo, «-» separador, «#» anuncio; «A» a «E», bloque de enlace a ese
    /// artículo; «a» a «e», párrafo largo que lo enlaza.
    /// </summary>
    private static List<ContentBlockDto> Blocks(string body) => [.. body.Select<char, ContentBlockDto>(c => c switch
    {
        'h' => new ContentHeadingBlockDto { Level = 2, Text = "Sección" },
        '3' => new ContentHeadingBlockDto { Level = 3, Text = "Subtítulo" },
        '-' => new ContentDividerBlockDto(),
        '#' => new ContentAdBlockDto(),
        >= 'A' and <= 'E' => Paragraph($"Lee también: {To(char.ToLower(c))}"),
        >= 'a' and <= 'e' => Paragraph($"Un párrafo con bastantes palabras que explica {To(c)} con su contexto."),
        _ => Paragraph("Texto normal")
    })];

    private static ContentParagraphBlockDto Paragraph(string html) => new() { Text = html };
    private static string To(char slug) => $"<a href=\"/articulos/{slug}\">la guía {slug}</a>";

    private static (int, LinkPlacementRule)[] Check(string body, params int[] ads) =>
        [.. InternalLinkPlacement.Check(Blocks(body), Graph.TargetOf, ads.ToHashSet()).Select(i => (i.Block, i.Rule))];

    [Theory]
    [InlineData("ppAhppppBhppppC")]      // uno por sección y separados
    [InlineData("pabhcdhe")]             // en el texto no hay límite
    [InlineData("hpppp")]
    public void Un_reparto_correcto_no_avisa(string body) => Assert.Empty(Check(body));

    [Fact]
    public void Avisa_de_cada_regla()
    {
        Assert.Equal([(6, LinkPlacementRule.SameSection)], Check("hAppppB"));
        Assert.Equal([(5, LinkPlacementRule.TooClose)], Check("hApphB"));
        Assert.Equal([(19, LinkPlacementRule.TooMany)], Check("hApppphBpppphCpppphD"));
        Assert.Equal([(2, LinkPlacementRule.NextToAd)], Check("hpAhp", 3));
        Assert.Equal([(3, LinkPlacementRule.NextToAd)], Check("hppAhp", 3));
        Assert.Equal([(2, LinkPlacementRule.Repeated)], Check("hpApa"));
        Assert.Equal([(3, LinkPlacementRule.Repeated)], Check("hapa"));
    }

    [Fact]
    public void Los_encabezados_separadores_y_anuncios_no_cuentan_como_separacion() =>
        Assert.Equal([(8, LinkPlacementRule.TooClose)], Check("hAp-3#phB"));

    [Theory]
    [InlineData("hp#Ap", 3)]
    [InlineData("hpA#p", 2)]
    public void El_bloque_anuncio_tampoco_admite_un_enlace_al_lado(string body, int block)
    {
        var ads = ArticleAdPositions.Of(Blocks(body), Advertising(AdPlacement.BloqueAnuncio));

        var issue = Assert.Single(InternalLinkPlacement.Check(Blocks(body), Graph.TargetOf, ads));

        Assert.Equal((block, LinkPlacementRule.NextToAd), (issue.Block, issue.Rule));
    }

    [Fact]
    public void Con_la_publicidad_apagada_o_sin_unidades_no_hay_anuncios()
    {
        var on = Advertising(AdPlacement.CuerpoArticulo);
        var blocks = Blocks("hphphp");

        Assert.Equal([2], ArticleAdPositions.Of(blocks, on));
        Assert.Empty(ArticleAdPositions.Of(blocks, on.WithAds(false, "ana", Now)));
        Assert.Empty(ArticleAdPositions.Of(blocks, Advertising(AdPlacement.Portada)));
    }

    [Fact]
    public void Una_direccion_antigua_cuenta_como_el_articulo_nuevo()
    {
        List<ContentBlockDto> blocks = [.. Blocks("ap"), Paragraph("Lee: <a href=\"https://www.unautonomo.com/articulos/antiguo\">esto</a>")];

        Assert.Equal(LinkPlacementRule.Repeated, Assert.Single(InternalLinkPlacement.Check(blocks, Graph.TargetOf, NoAds)).Rule);
    }

    [Fact]
    public void Un_boton_y_una_lista_de_enlaces_son_bloques_y_los_enlaces_externos_no()
    {
        List<ContentBlockDto> blocks =
        [
            new ContentCtaBlockDto { Title = "Un título largo de verdad para el botón", ButtonText = "Ver", Url = "/articulos/a" },
            new ContentBulletListBlockDto { Items = [To('b'), To('c')] },
            Paragraph("<a href=\"https://otra.es/articulos/x\">Otra web</a>"),
            new ContentCtaBlockDto { ButtonText = "Calcula", Url = "/calculadora-solar" }
        ];

        var issue = Assert.Single(InternalLinkPlacement.Check(blocks, Graph.TargetOf, NoAds));

        Assert.Equal((1, LinkPlacementRule.SameSection, true), (issue.Block, issue.Rule, issue.IsLinkBlock));
    }

    [Fact]
    public void Al_aplicarlas_quita_los_bloques_que_sobran_y_deja_un_enlace_por_destino()
    {
        var blocks = Blocks("aphppaphBpppphCpppphDpppphE");

        var notes = InternalLinkPlacement.Apply(blocks, Graph.TargetOf, _ => NoAds);

        Assert.Empty(InternalLinkPlacement.Check(blocks, Graph.TargetOf, NoAds));
        Assert.Equal(2, notes.Count);
        Assert.Contains("/articulos/e: hay más de 3 bloques de enlace", notes[0]);
        Assert.Contains("enlace repetido a /articulos/a", notes[1]);
        Assert.Contains("explica la guía a con su contexto", ((ContentParagraphBlockDto)blocks[5]).Text);
    }

    [Fact]
    public void Al_quitar_un_bloque_quita_tambien_el_encabezado_que_se_queda_vacio()
    {
        var blocks = Blocks("hAhBhp");

        InternalLinkPlacement.Apply(blocks, Graph.TargetOf, _ => NoAds);

        Assert.Equal(["h", "p", "h", "p"], blocks.Select(b => b is ContentHeadingBlockDto ? "h" : "p"));
    }

    [Fact]
    public void Al_aplicarlas_vuelve_a_mirar_donde_caen_los_anuncios()
    {
        var advertising = Advertising(AdPlacement.CuerpoArticulo);
        var blocks = Blocks("hppAhppBhpp");

        InternalLinkPlacement.Apply(blocks, Graph.TargetOf, b => ArticleAdPositions.Of(b, advertising));

        Assert.Empty(InternalLinkPlacement.Check(blocks, Graph.TargetOf, ArticleAdPositions.Of(blocks, advertising)));
    }

    private static AdvertisingVersion Advertising(AdPlacement placement) =>
        AdvertisingVersion.Initial.Next(
            AdvertisingVersion.Initial.Config with { Units = [new AdUnit { Name = "u", Slot = "1234567890", Placement = placement, Active = true }] },
            "ana", Now);
}
