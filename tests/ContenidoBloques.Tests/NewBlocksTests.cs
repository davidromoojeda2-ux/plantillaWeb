using System.Text.Json;
using Application.Configuration;
using Application.DTOs.ContentBlocks;
using Application.Mappers;
using Application.Services;
using Domain.ContentBlocks;
using Domain.Entities;
using Domain.Exceptions;
using Domain.ValueObjects;
using Infrastructure.Security;
using Microsoft.Extensions.Options;
using MongoDB.Bson;
using MongoDB.Bson.Serialization;
using paginaWeb.Seo;

namespace ContenidoBloques.Tests;

/// <summary>Preguntas, llamada a la acción, vídeo, anuncio y fuente de las citas (cambio fase-7-bloques-nuevos).</summary>
public sealed class NewBlocksTests
{
    private static readonly ContentBodySanitizer Sanitizer =
        new(new GanssHtmlSanitizer(), Options.Create(new ContentSecurityOptions()));

    private static List<ContentBlockDto> All() =>
    [
        new ContentFaqBlockDto { Questions = [new() { Question = "¿Cuánto dura?", Answer = "Unos <strong>25 años</strong>" }] },
        new ContentCtaBlockDto { Title = "Calcula", Text = "Es gratis", ButtonText = "Abrir", Url = "/calculadora-solar" },
        new ContentVideoBlockDto { VideoId = "M7lc1UVf-VE", Title = "Un vídeo" },
        new ContentAdBlockDto(),
        new ContentQuoteBlockDto { Text = "Una cita", Attribution = "IDAE", SourceUrl = "https://www.idae.es/" }
    ];

    [Fact]
    public void Guardar_y_leer_de_la_base_no_cambia_nada()
    {
        var article = new Article { Blocks = [.. Sanitizer.Sanitize(All())] };

        var read = BsonSerializer.Deserialize<Article>(article.ToBson());

        static string Json(IEnumerable<ContentBlockDto> blocks) => JsonSerializer.Serialize(blocks);
        Assert.Equal(Json(All()), Json(read.Blocks.Select(ContentBlockMapper.ToDto)));
    }

    // Una versión anterior de la aplicación no sabe leer SourceUrl.
    [Fact]
    public void Una_cita_sin_fuente_se_guarda_como_antes()
    {
        var quote = new ContentQuoteBlock { Text = RichText.Create("a", "a") };

        Assert.False(quote.ToBsonDocument<ContentBlock>().Contains(nameof(ContentQuoteBlock.SourceUrl)));
    }

    [Theory]
    [InlineData("M7lc1UVf-VE")]
    [InlineData("https://www.youtube.com/watch?v=M7lc1UVf-VE")]
    [InlineData("https://www.youtube.com/watch?list=PL1&v=M7lc1UVf-VE&t=30s")]
    [InlineData("https://youtu.be/M7lc1UVf-VE?si=abc")]
    [InlineData("https://m.youtube.com/shorts/M7lc1UVf-VE")]
    [InlineData("https://www.youtube.com/live/M7lc1UVf-VE")]
    [InlineData(" https://www.youtube-nocookie.com/embed/M7lc1UVf-VE ")]
    public void Acepta_las_direcciones_de_YouTube(string value) =>
        Assert.Equal("M7lc1UVf-VE", YouTubeVideoId.Parse(value));

    [Theory]
    [InlineData(null)]
    [InlineData("https://vimeo.com/123456789")]
    [InlineData("https://youtube.com.otro.com/watch?v=M7lc1UVf-VE")]
    [InlineData("https://www.youtube.com/@canal")]
    [InlineData("M7lc1UVf-VE\"><script>")]
    [InlineData("javascript:M7lc1UVf-VE")]
    public void Rechaza_lo_que_no_es_un_video_de_YouTube(string? value) => Assert.Null(YouTubeVideoId.Parse(value));

    public static TheoryData<string, ContentBlockDto> Incomplete => new()
    {
        { "sin preguntas", new ContentFaqBlockDto() },
        { "pregunta sin texto", new ContentFaqBlockDto { Questions = [new() { Answer = "a" }] } },
        { "pregunta sin respuesta", new ContentFaqBlockDto { Questions = [new() { Question = "a" }] } },
        { "botón sin texto", new ContentCtaBlockDto { Url = "/a" } },
        { "botón sin enlace", new ContentCtaBlockDto { ButtonText = "a" } },
        { "vídeo sin título", new ContentVideoBlockDto { VideoId = "M7lc1UVf-VE" } },
        { "vídeo sin dirección", new ContentVideoBlockDto { Title = "a" } }
    };

    [Theory, MemberData(nameof(Incomplete))]
    public void Rechaza_los_bloques_incompletos(string _, ContentBlockDto block)
    {
        Assert.True(ContentBlockRules.IsEmpty(block));
        Assert.Throws<DomainValidationException>(() => Sanitizer.Sanitize([block]));
    }

    [Theory]
    [InlineData("http://ejemplo.com")]
    [InlineData("//ejemplo.com")]
    [InlineData("javascript:alert(1)")]
    [InlineData("calculadora")]
    public void Los_enlaces_solo_van_al_sitio_o_a_https(string url)
    {
        ContentBlockDto[] blocks = [new ContentCtaBlockDto { ButtonText = "a", Url = url }, new ContentQuoteBlockDto { Text = "a", SourceUrl = url }];

        Assert.All(blocks, block => Assert.Throws<DomainValidationException>(() => Sanitizer.Sanitize([block])));
    }

    [Fact]
    public void Los_enlaces_de_los_bloques_se_comprueban_y_se_corrigen()
    {
        ContentBlockDto[] blocks =
        [
            new ContentCtaBlockDto { ButtonText = "a", Url = "https://ejemplo.com/boton?a=1&b=2" },
            new ContentQuoteBlockDto { Text = "a", SourceUrl = "https://ejemplo.com/fuente" },
            new ContentFaqBlockDto { Questions = [new() { Question = "a", Answer = "<a href=\"https://ejemplo.com/respuesta\">b</a>" }] }
        ];
        Assert.Equal(
            ["https://ejemplo.com/boton?a=1&b=2", "https://ejemplo.com/fuente", "https://ejemplo.com/respuesta"],
            ArticleFormValidator.ExtractLinks(blocks));

        ArticleFormValidator.ReplaceLinks(blocks, new Dictionary<string, string> { ["https://ejemplo.com/boton?a=1&b=2"] = "/nuevo" });
        ArticleFormValidator.RemoveLinks(blocks, ["https://ejemplo.com/fuente", "https://ejemplo.com/respuesta"]);

        Assert.Equal("/nuevo", ((ContentCtaBlockDto)blocks[0]).Url);
        Assert.Null(((ContentQuoteBlockDto)blocks[1]).SourceUrl);
        Assert.Equal("b", ((ContentFaqBlockDto)blocks[2]).Questions[0].Answer);
    }

    [Fact]
    public void Las_preguntas_de_toda_la_pagina_van_en_un_solo_FAQPage()
    {
        Assert.Null(StructuredDataBuilder.BuildFaqPage([new ContentParagraphBlockDto { Text = "a" }]));

        var graph = StructuredDataBuilder.BuildFaqPage(
        [
            new ContentFaqBlockDto { Questions = [new() { Question = "¿Uno?", Answer = "<strong>Sí</strong>,<br>1 &amp; 2" }] },
            new ContentFaqBlockDto { Questions = [new() { Question = "¿Dos?", Answer = "No" }] }
        ]);

        var json = JsonSerializer.SerializeToElement(graph);
        Assert.Equal("FAQPage", json.GetProperty("@type").GetString());
        Assert.Equal(
            [("¿Uno?", "Sí, 1 & 2"), ("¿Dos?", "No")],
            json.GetProperty("mainEntity").EnumerateArray().Select(q =>
                (q.GetProperty("name").GetString()!, q.GetProperty("acceptedAnswer").GetProperty("text").GetString()!)));
    }
}
