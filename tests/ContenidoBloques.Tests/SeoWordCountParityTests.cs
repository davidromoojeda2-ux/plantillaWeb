using Application.DTOs.ContentBlocks;
using Application.Seo;
using Infrastructure.Security;

namespace ContenidoBloques.Tests;

/// <summary>
/// El formulario cuenta las palabras de lo que escribe la persona y el panel, las del texto guardado
/// (<c>Article.SearchText</c>, que sale de <c>ToPlainText</c>). Tienen que dar lo mismo.
/// </summary>
public class SeoWordCountParityTests
{
    private static readonly GanssHtmlSanitizer Sanitizer = new();

    [Theory]
    [InlineData("Una <strong>batería</strong>, otra <a href=\"/articulos/a\">guía</a>. Fin")]
    [InlineData("Ahorra <em>10</em>&nbsp;kW al día y <b>más</b>.")]
    [InlineData("<strong>uno</strong><em>dos</em> tres")]
    [InlineData("Primera línea<br>segunda<br/>tercera")]
    [InlineData("<p>Hola</p><p>mundo</p>")]
    [InlineData("a &amp; b &lt; c")]
    public void El_formulario_cuenta_las_mismas_palabras_que_el_texto_guardado(string html)
    {
        var saved = Sanitizer.ToPlainText(html).Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries).Length;
        var draft = new ArticleSeoDraft("Título", "Resumen", "slug", null, null, null);

        var content = SeoContent.From(
            draft, [new ContentParagraphBlockDto { Text = html }], null, new InternalLinks([], [], null), new Dictionary<string, Application.DTOs.ImageMetadataResponseDto>());

        Assert.Equal(saved, content.WordCount);
    }
}
