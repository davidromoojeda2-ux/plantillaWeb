using Application.Seo;

namespace CasosDeUso.Tests.Seo;

public class SearchSnippetTests
{
    [Fact]
    public void Un_titulo_corto_se_ve_entero()
    {
        var title = SearchSnippet.Title("Cuánto cuesta una instalación solar - unautonomo");

        Assert.False(title.Truncated);
        Assert.Equal("Cuánto cuesta una instalación solar - unautonomo", title.Text);
    }

    [Fact]
    public void Un_titulo_largo_se_recorta_en_una_palabra_entera_con_puntos_suspensivos()
    {
        var full = "Guía completa para elegir una batería doméstica de litio para tu autoconsumo - unautonomo";

        var title = SearchSnippet.Title(full);

        Assert.True(title.Truncated);
        Assert.EndsWith("…", title.Text);
        Assert.StartsWith("Guía completa para elegir", title.Text);
        Assert.True(SearchSnippet.TitleWidth(title.Text) <= SearchSnippet.TitleMaxWidth);
        Assert.StartsWith(title.Text[..^1], full);
        Assert.DoesNotContain(" - unautonomo", title.Text);
    }

    [Fact]
    public void Las_letras_anchas_ocupan_mas_que_las_estrechas()
    {
        Assert.True(SearchSnippet.TitleWidth(new string('W', 20)) > SearchSnippet.TitleWidth(new string('i', 20)));
    }

    [Fact]
    public void Una_letra_con_tilde_mide_como_su_letra_base()
    {
        Assert.Equal(SearchSnippet.TitleWidth("aeioun"), SearchSnippet.TitleWidth("áéíóúñ"));
    }

    [Fact]
    public void El_limite_de_ancho_no_depende_de_cuantos_caracteres_hay()
    {
        Assert.False(SearchSnippet.Title(new string('i', 60)).Truncated);
        Assert.True(SearchSnippet.Title(new string('W', 40)).Truncated);
    }

    [Fact]
    public void Una_descripcion_de_hasta_160_caracteres_no_se_recorta()
    {
        var text = new string('a', SeoRules.MaxSummary);

        var description = SearchSnippet.Description(text);

        Assert.False(description.Truncated);
        Assert.Equal(text, description.Text);
    }

    [Fact]
    public void Una_descripcion_larga_se_recorta_sin_partir_palabras()
    {
        var text = string.Join(' ', Enumerable.Repeat("autoconsumo", 20));

        var description = SearchSnippet.Description(text);

        Assert.True(description.Truncated);
        Assert.True(description.Text.Length <= SeoRules.MaxSummary);
        Assert.EndsWith("autoconsumo…", description.Text);
    }

    [Fact]
    public void Una_descripcion_sin_espacios_se_corta_por_caracteres()
    {
        var description = SearchSnippet.Description(new string('a', 300));

        Assert.True(description.Truncated);
        Assert.Equal(SeoRules.MaxSummary, description.Text.Length);
    }
}
