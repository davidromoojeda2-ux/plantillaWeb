using Application.Seo;
using Domain.Entities;
using static CasosDeUso.Tests.Seo.SeoTestData;

namespace CasosDeUso.Tests.Seo;

/// <summary>Resúmenes repetidos entre artículos (cambio calidad-contenido-ia-y-anuncios).</summary>
public class SummaryIndexTests
{
    private static Article With(string slug, string summary)
    {
        var article = Published(slug);
        article.Summary = summary;
        return article;
    }

    private static SummaryIndex Index(params string[] summaries) =>
        new([.. summaries.Select((s, i) => With($"a{i}", s))]);

    private static string[] Starting(string start, int count) =>
        [.. Enumerable.Range(0, count).Select(i => $"{start} tema{i} distinto{i}")];

    [Fact]
    public void Avisa_desde_el_quinto_arranque_igual_sin_mirar_tildes_ni_mayusculas()
    {
        string[] four = ["Descubre cómo ahorrar uno", "descubre como AHORRAR dos", "¡Descubre cómo ahorrar! tres", "Descubre cómo ahorrar cuatro"];

        Assert.Null(Index(four).Find("id-a0", four[0]));
        Assert.Equal(
            new SummaryRepetition(SummaryRepetitionReason.Start, "descubre como ahorrar", 5),
            Index([.. four, "Descubre cómo ahorrar cinco"]).Find("id-a0", four[0]));
    }

    [Fact]
    public void Con_muchos_articulos_el_limite_del_arranque_sube()
    {
        var otros = Enumerable.Range(0, 144).Select(i => $"resumen{i} propio{i} unico{i}").ToArray();

        Assert.Null(Index([.. Starting("Guía práctica para", 6), .. otros]).Find("id-a0", "Guía práctica para tema0 distinto0"));
        Assert.NotNull(Index([.. Starting("Guía práctica para", 7), .. otros]).Find("id-a0", "Guía práctica para tema0 distinto0"));
    }

    [Fact]
    public void Avisa_de_una_frase_de_seis_palabras_en_cinco_resumenes()
    {
        string[] summaries = [.. Enumerable.Range(0, 5).Select(i => $"Inicio{i} propio{i}: todo lo que necesitas saber antes, final{i}")];

        Assert.Equal(
            new SummaryRepetition(SummaryRepetitionReason.Phrase, "todo lo que necesitas saber antes", 5),
            Index(summaries).Find("id-a2", summaries[2]));
        Assert.Null(Index(summaries[..4]).Find("id-a2", summaries[2]));
    }

    [Fact]
    public void Dos_resumenes_identicos_ya_avisan() =>
        Assert.Equal(
            SummaryRepetitionReason.Identical,
            Index("Una placa produce 2 kWh.", "Una placa produce 2 kWh").Find("id-a0", "Una placa produce 2 kWh.")?.Reason);

    [Fact]
    public void Un_articulo_no_se_compara_consigo_mismo_y_uno_nuevo_cuenta()
    {
        var index = Index(Starting("Descubre cómo ahorrar", 4));

        Assert.Null(index.Find("id-a0", "Descubre cómo ahorrar con otro final"));
        Assert.Equal(5, index.Find(null, "Descubre cómo ahorrar con otro final")?.Articles);
    }

    [Theory]
    [InlineData("")]
    [InlineData(null)]
    [InlineData("Dos palabras")]
    public void Un_resumen_vacio_o_muy_corto_no_avisa(string? summary) =>
        Assert.Null(Index("Uno", "", "Tres").Find(null, summary));
}
