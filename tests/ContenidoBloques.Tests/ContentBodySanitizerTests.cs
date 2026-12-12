using Application.Configuration;
using Application.Content;
using Application.DTOs;
using Application.DTOs.ContentBlocks;
using Application.Mappers;
using Application.Services;
using Domain.ContentBlocks;
using Domain.Exceptions;
using Infrastructure.Security;
using Microsoft.Extensions.Options;
using MongoDB.Bson;

namespace ContenidoBloques.Tests;

public class ContentBodySanitizerTests
{
    private static ContentBodySanitizer CreateSanitizer(Action<ContentSecurityOptions>? configure = null)
    {
        var options = new ContentSecurityOptions
        {
            MaxBlocks = 5,
            MaxJsonBytes = 1024 * 1024,
            MaxRichTextHtmlLength = 4000,
            MaxTextLength = 2000,
            MaxListItems = 3,
            MaxTableRows = 4,
            MaxTableColumns = 3,
            MaxUrlLength = 500,
            AllowedImageHosts = ["images.example.com"]
        };
        configure?.Invoke(options);
        return new ContentBodySanitizer(new GanssHtmlSanitizer(), Options.Create(options));
    }

    [Fact]
    public void Sanitize_ConvertsRichTextToDomainAndStripsDangerousMarkup()
    {
        var sanitizer = CreateSanitizer();

        var blocks = sanitizer.Sanitize(
        [
            new ContentParagraphBlockDto
            {
                Text = "<strong>Hola</strong><script>alert(1)</script> mundo"
            }
        ]);

        var paragraph = Assert.IsType<ContentParagraphBlock>(Assert.Single(blocks));
        Assert.Equal("Hola mundo", paragraph.Text.Text);
        Assert.DoesNotContain("<script", paragraph.Text.Html, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Sanitize_PreservesInlineHighlightWithoutStyles()
    {
        var sanitizer = CreateSanitizer();

        var blocks = sanitizer.Sanitize(
        [
            new ContentParagraphBlockDto
            {
                Text = "<mark style=\"background:red\" onclick=\"alert(1)\">resaltado</mark>"
            }
        ]);

        var paragraph = Assert.IsType<ContentParagraphBlock>(Assert.Single(blocks));
        Assert.Equal("<mark>resaltado</mark>", paragraph.Text.Html);
        Assert.Equal("resaltado", paragraph.Text.Text);
    }

    [Fact]
    public void Sanitize_AcceptsDocumentBlockAndSanitizesOptionalTexts()
    {
        var documentId = ObjectId.GenerateNewId().ToString();
        var sanitizer = CreateSanitizer();

        var block = Assert.IsType<ContentDocumentBlock>(Assert.Single(sanitizer.Sanitize(
        [
            new ContentDocumentBlockDto
            {
                DocumentId = documentId,
                Title = "  Informe anual  ",
                Description = "  Memoria del ejercicio  "
            }
        ])));

        Assert.Equal(documentId, block.DocumentId);
        Assert.Equal("Informe anual", block.Title!.Value);
        Assert.Equal("Memoria del ejercicio", block.Description!.Value);
    }

    [Fact]
    public void Sanitize_RejectsDocumentBlockWithoutValidId()
    {
        var sanitizer = CreateSanitizer();

        Assert.Throws<DomainValidationException>(() => sanitizer.Sanitize(
        [
            new ContentDocumentBlockDto { DocumentId = "no-es-un-objectid" }
        ]));
    }

    [Fact]
    public void Sanitize_RejectsTooManyBlocksAndEmptyParagraphs()
    {
        var sanitizer = CreateSanitizer(o => o.MaxBlocks = 1);

        Assert.Throws<DomainValidationException>(() => sanitizer.Sanitize(
        [
            new ContentParagraphBlockDto { Text = "uno" },
            new ContentParagraphBlockDto { Text = "dos" }
        ]));

        Assert.Throws<DomainValidationException>(() => sanitizer.Sanitize(
        [
            new ContentParagraphBlockDto { Text = "<br>" }
        ]));
    }

    [Fact]
    public void Sanitize_ValidatesImageHostsAndRequiresAlt()
    {
        var sanitizer = CreateSanitizer();

        var allowed = sanitizer.Sanitize(
        [
            new ContentImageBlockDto
            {
                Url = "https://images.example.com/foto.webp",
                Alt = "Foto permitida"
            }
        ]);
        Assert.IsType<ContentImageBlock>(Assert.Single(allowed));

        Assert.Throws<DomainValidationException>(() => sanitizer.Sanitize(
        [
            new ContentImageBlockDto
            {
                Url = "https://evil.example/foto.webp",
                Alt = "Foto bloqueada"
            }
        ]));

        Assert.Throws<DomainValidationException>(() => sanitizer.Sanitize(
        [
            new ContentImageBlockDto { Url = "/uploads/foto.webp" }
        ]));

        var relative = sanitizer.Sanitize(
        [
            new ContentImageBlockDto { Url = "/uploads/foto.webp", Alt = "Foto local" }
        ]);
        Assert.True(Assert.IsType<ContentImageBlock>(Assert.Single(relative)).Url!.IsRelative);
    }

    [Fact]
    public void Sanitize_ValidatesTableShapeAndLimits()
    {
        var sanitizer = CreateSanitizer();

        Assert.Throws<DomainValidationException>(() => sanitizer.Sanitize(
        [
            new ContentTableBlockDto
            {
                Headers = ["A", "B"],
                Rows = [["1"]]
            }
        ]));

        Assert.Throws<DomainValidationException>(() => sanitizer.Sanitize(
        [
            new ContentTableBlockDto
            {
                Headers = ["A", "B", "C", "D"]
            }
        ]));

        Assert.Throws<DomainValidationException>(() => sanitizer.Sanitize(
        [
            new ContentTableBlockDto
            {
                Headers = ["A"],
                Rows = [null!]
            }
        ]));

        var table = sanitizer.Sanitize(
        [
            new ContentTableBlockDto
            {
                Headers = ["A", "B"],
                Rows = [["1", "2"]],
                Caption = "Datos"
            }
        ]);
        var block = Assert.IsType<ContentTableBlock>(Assert.Single(table));
        Assert.Equal(2, block.Headers.Count);
        Assert.Equal("Datos", block.Caption!.Value);
    }

    [Fact]
    public void Sanitize_ValidatesCalloutVariantAndListLimits()
    {
        var sanitizer = CreateSanitizer();

        var callout = sanitizer.Sanitize(
        [
            new ContentCalloutBlockDto { Variant = "warning", Text = "Cuidado" }
        ]);
        Assert.Equal(CalloutVariant.Warning, Assert.IsType<ContentCalloutBlock>(Assert.Single(callout)).Variant);

        Assert.Throws<DomainValidationException>(() => sanitizer.Sanitize(
        [
            new ContentCalloutBlockDto { Variant = "fatal", Text = "Cuidado" }
        ]));

        Assert.Throws<DomainValidationException>(() => sanitizer.Sanitize(
        [
            new ContentBulletListBlockDto { Items = ["1", "2", "3", "4"] }
        ]));
    }

    [Fact]
    public void ImageResolver_FindsFirstBodyImageAndHandlesMissingImages()
    {
        Assert.False(ContentImageResolver.HasImage([new ContentParagraphBlockDto { Text = "Sin imagen" }]));
        Assert.Null(ContentImageResolver.FindFirstImage([new ContentDividerBlockDto()]));

        var image = new ContentImageBlockDto { ImageId = "507f1f77bcf86cd799439011", Alt = "Foto" };
        var blocks = new List<ContentBlockDto>
        {
            new ContentParagraphBlockDto { Text = "Antes" },
            image
        };

        Assert.True(ContentImageResolver.HasImage(blocks));
        Assert.Same(image, ContentImageResolver.FindFirstImage(blocks));
    }

    [Fact]
    public void Mapper_RoundTripsRichTextAndStructuredBlocks()
    {
        var sanitizer = CreateSanitizer();
        var domain = sanitizer.Sanitize(
        [
            new ContentHeadingBlockDto { Level = 2, Text = "Sección" },
            new ContentParagraphBlockDto { Text = "<em>Texto</em>" },
            new ContentImageBlockDto { Url = "/uploads/foto.webp", Alt = "Foto" },
            new ContentDividerBlockDto()
        ]);

        var dto = ContentBlockMapper.ToDtoList(domain);

        Assert.Collection(
            dto,
            b => Assert.Equal("Sección", Assert.IsType<ContentHeadingBlockDto>(b).Text),
            b => Assert.Equal("<em>Texto</em>", Assert.IsType<ContentParagraphBlockDto>(b).Text),
            b => Assert.Equal("/uploads/foto.webp", Assert.IsType<ContentImageBlockDto>(b).Url),
            b => Assert.IsType<ContentDividerBlockDto>(b));

        var articleDto = new ArticleDto
        {
            Title = "Título",
            Slug = "titulo",
            Summary = "Resumen válido de más de veinte caracteres.",
            Author = "Autor",
            Blocks = dto
        };

        var article = ArticleMapper.ToEntity(articleDto, domain);
        var response = ArticleMapper.ToDto(article);
        var edit = ArticleMapper.ToEditDto(response);

        Assert.Equal(4, response.Blocks.Count);
        Assert.Equal(4, edit.Blocks.Count);
        Assert.IsType<ContentParagraphBlockDto>(edit.Blocks[1]);
    }

    [Fact]
    public void Guarda_como_ruta_relativa_un_enlace_a_localhost()
    {
        var sanitizer = CreateSanitizer();

        var blocks = sanitizer.Sanitize(
        [
            new ContentParagraphBlockDto { Text = "Lee <a href=\"http://localhost:5034/articulos/x?ref=1#a\" target=\"_blank\">la guía</a>." }
        ]);

        var paragraph = Assert.IsType<ContentParagraphBlock>(Assert.Single(blocks));
        Assert.Contains("href=\"/articulos/x?ref=1#a\"", paragraph.Text.Html);
        Assert.DoesNotContain("localhost", paragraph.Text.Html);
        Assert.DoesNotContain("_blank", paragraph.Text.Html);
    }

    [Theory]
    [InlineData("https://unautonomo.com/articulos/x")]
    [InlineData("https://www.unautonomo.com/articulos/x")]
    [InlineData("http://unautonomo.com/articulos/x")]
    public void Guarda_como_ruta_relativa_un_enlace_al_propio_dominio(string href)
    {
        var sanitizer = CreateSanitizer(o => o.SiteBaseUrl = "https://unautonomo.com");

        var blocks = sanitizer.Sanitize([new ContentParagraphBlockDto { Text = $"<a href=\"{href}\">guía</a>" }]);

        var paragraph = Assert.IsType<ContentParagraphBlock>(Assert.Single(blocks));
        Assert.Contains("href=\"/articulos/x\"", paragraph.Text.Html);
    }

    [Fact]
    public void Sin_la_direccion_del_sitio_conserva_los_enlaces_absolutos_propios()
    {
        var sanitizer = CreateSanitizer();

        var blocks = sanitizer.Sanitize([new ContentParagraphBlockDto { Text = "<a href=\"https://unautonomo.com/articulos/x\">guía</a>" }]);

        var paragraph = Assert.IsType<ContentParagraphBlock>(Assert.Single(blocks));
        Assert.Contains("https://unautonomo.com/articulos/x", paragraph.Text.Html);
    }

    [Fact]
    public void No_toca_los_enlaces_externos()
    {
        var sanitizer = CreateSanitizer(o => o.SiteBaseUrl = "https://unautonomo.com");

        var blocks = sanitizer.Sanitize(
            [new ContentParagraphBlockDto { Text = "<a href=\"https://www.idae.es/ayudas-y-financiacion\">IDAE</a> y <a href=\"mailto:hola@unautonomo.com\">correo</a>" }]);

        var paragraph = Assert.IsType<ContentParagraphBlock>(Assert.Single(blocks));
        Assert.Contains("href=\"https://www.idae.es/ayudas-y-financiacion\"", paragraph.Text.Html);
        Assert.Contains("mailto:hola@unautonomo.com", paragraph.Text.Html);
    }

    [Theory]
    [InlineData("https://www.unautonomo.com/calculadora-solar", "/calculadora-solar")]
    [InlineData("http://localhost:5034/calculadora-solar?x=1", "/calculadora-solar?x=1")]
    [InlineData("https://www.idae.es/", "https://www.idae.es/")]
    public void Normaliza_las_direcciones_de_botones_y_citas(string url, string expected)
    {
        var sanitizer = CreateSanitizer(o => o.SiteBaseUrl = "https://unautonomo.com");

        var blocks = sanitizer.Sanitize(
        [
            new ContentCtaBlockDto { ButtonText = "Abrir", Url = url },
            new ContentQuoteBlockDto { Text = "Cita", SourceUrl = url }
        ]);

        Assert.Equal(expected, Assert.IsType<ContentCtaBlock>(blocks[0]).Url.Value);
        Assert.Equal(expected, Assert.IsType<ContentQuoteBlock>(blocks[1]).SourceUrl!.Value);
    }
}
