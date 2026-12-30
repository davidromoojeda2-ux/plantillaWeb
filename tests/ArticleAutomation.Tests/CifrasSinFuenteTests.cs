using Application.DTOs.ContentBlocks;
using Application.Services;

namespace ArticleAutomation.Tests;

public class CifrasSinFuenteTests
{
    private const string Link = "<a href=\"https://sede.agenciatributaria.gob.es/x\">Agencia Tributaria</a>";

    private static ContentParagraphBlockDto P(string text) => new() { Text = text };

    private static ContentTableBlockDto Prices => new()
    {
        Headers = ["Comercializadora", "Precio"], Rows = [["A", "0,12 €/kWh"], ["B", "0,10 €/kWh"]]
    };

    [Theory]
    [InlineData("Una batería cuesta 4.500 € de media.")]
    [InlineData("La deducción llega al 40 %.")]
    [InlineData("La deducción llega al 40%.")]
    [InlineData("Pagan 0,08 €/kWh por los excedentes.")]
    [InlineData("Cuesta unos 5.000 euros con IVA.")]
    [InlineData("Pagan 8 céntimos por kWh.")]
    [InlineData("El plan reparte 300 millones de euros.")]
    [InlineData("Cuesta unos 3 mil euros.")]
    [InlineData("Cuesta 5.000 EUR.")]
    [InlineData("Cuesta € 5.000.")]
    public void Una_cifra_sin_enlace_se_marca(string text) => Assert.Equal([1], UnsourcedFigures.In([P("Hola."), P(text)]));

    [Theory]
    [InlineData("La placa produce 450 W y pesa 22 kg.")]
    [InlineData("Dura 25 años.")]
    public void Un_dato_sin_importe_ni_porcentaje_no_se_marca(string text) => Assert.Empty(UnsourcedFigures.In([P(text)]));

    [Fact]
    public void Una_cifra_con_enlace_en_su_bloque_no_se_marca() =>
        Assert.Empty(UnsourcedFigures.In([P($"La deducción llega al 40 %, según la {Link}.")]));

    [Fact]
    public void El_enlace_de_otro_parrafo_no_vale() =>
        Assert.Equal([1], UnsourcedFigures.In([P($"Lo dice la {Link}."), P("La deducción llega al 40 %.")]));

    [Fact]
    public void Una_tabla_sin_enlace_ni_en_los_bloques_de_al_lado_se_marca() =>
        Assert.Equal([1], UnsourcedFigures.In([P("Precios:"), Prices, P("Compara antes de elegir.")]));

    [Fact]
    public void A_una_tabla_le_vale_el_enlace_del_bloque_de_al_lado()
    {
        Assert.Empty(UnsourcedFigures.In([P($"Fuente: {Link}."), Prices]));
        Assert.Empty(UnsourcedFigures.In([Prices, P($"Fuente: {Link}.")]));
    }

    [Fact]
    public void Una_cita_con_su_fuente_no_se_marca() =>
        Assert.Empty(UnsourcedFigures.In([new ContentQuoteBlockDto { Text = "Baja un 40 %.", Attribution = "IDAE", SourceUrl = "https://idae.es/x" }]));

    [Fact]
    public void Las_respuestas_de_las_preguntas_frecuentes_tambien_cuentan() =>
        Assert.Equal([0], UnsourcedFigures.In([new ContentFaqBlockDto { Questions = [new() { Question = "¿Cuánto cuesta?", Answer = "Unos 5.000 €." }] }]));
}
