using Application.Configuration;
using Application.DTOs;
using Application.DTOs.ContentBlocks;
using Application.Seo;
using Application.Services;
using Domain.Entities;
using Infrastructure.Security;
using Microsoft.Extensions.Options;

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

        Assert.Equal(saved, WordsInForm(new ContentParagraphBlockDto { Text = html }));
    }

    // Los campos sin formato se guardan y se publican tal cual: «<br>» en un código es una palabra, no un salto.
    public static TheoryData<ContentBlockDto> Blocks() =>
    [
        new ContentParagraphBlockDto { Text = "Una <strong>batería</strong>, otra" },
        new ContentHeadingBlockDto { Level = 2, Text = "Para qué sirve <br> en HTML" },
        new ContentBulletListBlockDto { Items = ["Uno <em>solo</em>.", "dos&nbsp;tres"] },
        new ContentOrderedListBlockDto { Items = ["Uno <em>solo</em>.", "dos"] },
        new ContentQuoteBlockDto { Text = "<b>Cita</b>.", Attribution = "Ana <ana@example.com>" },
        new ContentCalloutBlockDto { Variant = "info", Title = "Etiqueta <a> suelta", Text = "Texto <b>del</b>, aviso" },
        new ContentImageBlockDto { Url = "/uploads/a.webp", Alt = "Panel <solar>", Caption = "Pie <i>", Credit = "Ana <b>" },
        new ContentDocumentBlockDto { DocumentId = "b00000000000000000000001", Title = "Guía <1>", Description = "Sobre <b> HTML" },
        new ContentTableBlockDto { Headers = ["Uso de <td>", "kW"], Rows = [["a <b> c", "&nbsp;"]], Caption = "Tabla <p>" },
        new ContentCodeBlockDto { Code = "<div class=\"caja\">Hola</div>\n<br>\nDictionary<string, int> x;" },
        new ContentFaqBlockDto { Questions = [new() { Question = "¿Qué es <head> ?", Answer = "Una <b>cabecera</b>." }] },
        new ContentCtaBlockDto { Title = "Calcula <ya>", Text = "Ahora <b> mismo", ButtonText = "Ir", Url = "/calculadora" },
        new ContentVideoBlockDto { VideoId = "dQw4w9WgXcQ", Title = "Vídeo <1> y <dos>" }
    ];

    [Theory]
    [MemberData(nameof(Blocks), DisableDiscoveryEnumeration = true)]
    public void Cada_tipo_de_bloque_cuenta_lo_mismo_en_el_formulario_y_una_vez_guardado(ContentBlockDto block)
    {
        var sanitizer = new ContentBodySanitizer(Sanitizer, Options.Create(new ContentSecurityOptions()));
        var saved = new Article { Blocks = [.. sanitizer.Sanitize([block])] };
        saved.SearchText = saved.BuildSearchText();

        var panel = SeoContent.From(saved, NoLinks, NoImages).WordCount;

        Assert.True(panel > 0);
        Assert.Equal(panel, WordsInForm(block));
    }

    // Cada campo de texto de cada bloque, con una marca pendiente.
    public static TheoryData<ContentBlockDto, int> Marked()
    {
        const string m = "[DATO PENDIENTE: precio medio con fuente]";
        return new()
        {
            { new ContentParagraphBlockDto { Text = $"Cuesta <strong>{m}</strong>." }, 1 },
            { new ContentParagraphBlockDto { Text = "Cuesta [<strong>DATO PENDIENTE:</strong> precio]." }, 1 },
            { new ContentParagraphBlockDto { Text = "Cuesta [DATO&nbsp;PENDIENTE: precio]." }, 1 },
            { new ContentHeadingBlockDto { Level = 2, Text = m }, 1 },
            { new ContentBulletListBlockDto { Items = [m, "dos", m] }, 2 },
            { new ContentOrderedListBlockDto { Items = [m] }, 1 },
            { new ContentQuoteBlockDto { Text = m, Attribution = m }, 2 },
            { new ContentCalloutBlockDto { Variant = "info", Title = m, Text = m }, 2 },
            { new ContentImageBlockDto { Url = "/uploads/a.webp", Alt = m, Caption = m, Credit = m }, 3 },
            { new ContentDocumentBlockDto { DocumentId = "b00000000000000000000001", Title = m, Description = m }, 2 },
            { new ContentTableBlockDto { Headers = [m], Rows = [[m]], Caption = m }, 3 },
            { new ContentCodeBlockDto { Code = m }, 1 },
            { new ContentFaqBlockDto { Questions = [new() { Question = m, Answer = m }] }, 2 },
            { new ContentCtaBlockDto { Title = m, Text = m, ButtonText = m, Url = "/calculadora" }, 3 },
            { new ContentVideoBlockDto { VideoId = "dQw4w9WgXcQ", Title = m }, 1 }
        };
    }

    [Theory]
    [MemberData(nameof(Marked), DisableDiscoveryEnumeration = true)]
    public void Las_marcas_pendientes_se_cuentan_igual_en_el_formulario_y_una_vez_guardadas(ContentBlockDto block, int expected)
    {
        var sanitizer = new ContentBodySanitizer(Sanitizer, Options.Create(new ContentSecurityOptions()));
        var saved = new Article { Blocks = [.. sanitizer.Sanitize([block])] };

        Assert.Equal(expected, SeoContent.From(saved, NoLinks, NoImages).PendingMarkers);
        Assert.Equal(expected, SeoContent.From(
            new ArticleSeoDraft("Título", "Resumen", "slug", null, null, null), [block], null, NoLinks, NoImages).PendingMarkers);
    }

    [Fact]
    public void Las_marcas_del_titulo_y_del_resumen_tambien_se_cuentan()
    {
        const string m = "[DATO PENDIENTE: precio]";

        Assert.Equal(2, SeoContent.From(new Article { Title = m, Summary = m }, NoLinks, NoImages).PendingMarkers);
        Assert.Equal(2, SeoContent.From(new ArticleSeoDraft(m, m, "slug", null, null, null), [], null, NoLinks, NoImages).PendingMarkers);
    }

    private static readonly InternalLinks NoLinks = new([], [], null);
    private static readonly Dictionary<string, ImageMetadataResponseDto> NoImages = [];

    private static int WordsInForm(ContentBlockDto block) =>
        SeoContent.From(new ArticleSeoDraft("Título", "Resumen", "slug", null, null, null), [block], null, NoLinks, NoImages).WordCount;
}
