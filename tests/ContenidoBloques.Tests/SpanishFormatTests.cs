using paginaWeb.Helpers;

namespace ContenidoBloques.Tests;

public class SpanishFormatTests
{
    [Theory]
    [InlineData(1, "05 ene. 2025")]
    [InlineData(2, "05 feb. 2025")]
    [InlineData(3, "05 mar. 2025")]
    [InlineData(9, "05 sept. 2025")]
    [InlineData(12, "05 dic. 2025")]
    public void La_fecha_corta_lleva_el_mes_abreviado_con_punto_en_cualquier_sistema(int month, string expected)
    {
        Assert.Equal(expected, SpanishFormat.ShortDate(new DateTime(2025, month, 5)));
    }

    [Fact]
    public void La_fecha_con_hora_usa_el_mismo_mes_abreviado()
    {
        Assert.Equal("10 mar. 2025, 14:05", SpanishFormat.ShortDateTime(new DateTime(2025, 3, 10, 14, 5, 0)));
    }

    [Fact]
    public void El_recuento_separa_los_miles_con_punto()
    {
        Assert.Equal("1.234.567", SpanishFormat.Count(1_234_567));
    }
}
