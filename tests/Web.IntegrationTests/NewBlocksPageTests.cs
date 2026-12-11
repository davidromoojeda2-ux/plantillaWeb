using Application.Advertising;
using Application.Common;
using Domain.ContentBlocks;
using Domain.Entities;
using Domain.ValueObjects;
using Infrastructure.Persistence;
using Microsoft.Extensions.DependencyInjection;
using MongoDB.Driver;
using Web.IntegrationTests.Infraestructura;

namespace Web.IntegrationTests;

/// <summary>Los bloques del cambio <c>fase-7-bloques-nuevos</c> en la página de un artículo.</summary>
[Collection(SiteCollection.Name)]
public sealed class NewBlocksPageTests(SiteFactory factory) : IAsyncLifetime
{
    private const string Slug = "articulo-con-bloques-nuevos";
    private readonly Article _article = new()
    {
        Title = "Artículo con los bloques nuevos",
        Slug = Slug,
        Summary = "Un artículo de prueba con preguntas, botón, vídeo y anuncio.",
        CategoryId = TestData.CategoriaId,
        Blocks =
        [
            Paragraph("Primer párrafo"),
            new ContentAdBlock(),
            new ContentCtaBlock { ButtonText = PlainText.Create("Abrir la calculadora"), Url = SafeUrl.CreateLinkUrl("/calculadora-solar") },
            new ContentVideoBlock { VideoId = "M7lc1UVf-VE", Title = PlainText.Create("Vídeo de prueba") },
            new ContentQuoteBlock { Text = Rich("Una cita"), Attribution = PlainText.Create("IDAE"), SourceUrl = SafeUrl.CreateLinkUrl("https://www.idae.es/") },
            new ContentFaqBlock { Questions = [new() { Question = PlainText.Create("¿Cuánto dura?"), Answer = Rich("Unos 25 años") }] }
        ]
    };

    private static RichText Rich(string text) => RichText.Create(text, text);
    private static ContentParagraphBlock Paragraph(string text) => new() { Text = Rich(text) };

    private IMongoCollection<Article> Articles(IServiceScope scope) =>
        scope.ServiceProvider.GetRequiredService<MongoDbContext>().Articles;

    public async Task InitializeAsync()
    {
        _article.Publicar(DateTime.UtcNow);
        using var scope = factory.CreateSystemScope();
        await Articles(scope).InsertOneAsync(_article);
    }

    public async Task DisposeAsync()
    {
        using var scope = factory.CreateSystemScope();
        await Articles(scope).DeleteOneAsync(a => a.Id == _article.Id);
        await SaveUnitsAsync(scope, []);
    }

    private static async Task SaveUnitsAsync(IServiceScope scope, List<AdUnit> units)
    {
        var current = await scope.ServiceProvider.GetRequiredService<IQueryHandler<GetAdvertisingQuery, AdvertisingAdminView>>()
            .HandleAsync(new GetAdvertisingQuery());
        var config = AdvertisingConfig.Initial with { Units = units };
        if (AdvertisingChanges.Describe(current.Value.Current.Config, config).Count == 0) return;

        var saved = await scope.ServiceProvider.GetRequiredService<ICommandHandler<SaveAdvertisingCommand, AdvertisingVersion>>()
            .HandleAsync(new SaveAdvertisingCommand(current.Value.Current.Number, config));
        Assert.True(saved.IsSuccess, saved.Error?.Message);
    }

    private async Task<string> GetAsync()
    {
        using var client = factory.CreatePublicClient();
        return await client.GetStringAsync($"/articulos/{Slug}");
    }

    [Fact]
    public async Task Pinta_los_bloques_sin_contactar_con_YouTube()
    {
        var html = await GetAsync();

        Assert.Contains("<summary>&#xBF;Cu&#xE1;nto dura?</summary>", html);
        Assert.Contains("\"@type\":\"FAQPage\"", html);
        Assert.Contains("<a class=\"article-cta__button\" href=\"/calculadora-solar\">Abrir la calculadora</a>", html);
        Assert.Contains("<cite><a href=\"https://www.idae.es/\" target=\"_blank\" rel=\"noopener noreferrer\">IDAE</a></cite>", html);
        Assert.Contains("data-youtube=\"M7lc1UVf-VE\"", html);
        Assert.DoesNotContain("ytimg", html);
        Assert.DoesNotContain("youtube-nocookie", html);
        Assert.DoesNotContain("<iframe src=\"https://www.youtube", html);
        Assert.DoesNotContain("ad-slot--in-article", html);
    }

    [Fact]
    public async Task El_bloque_anuncio_sustituye_al_automatico()
    {
        using var scope = factory.CreateSystemScope();
        AdUnit Unit(AdPlacement placement, string slot) => new() { Name = slot, Slot = slot, Placement = placement, Active = true };
        await SaveUnitsAsync(scope,
        [
            Unit(AdPlacement.CuerpoArticulo, "1111111111") with { AfterParagraph = 1 }, Unit(AdPlacement.BloqueAnuncio, "2222222222")
        ]);

        var html = await GetAsync();

        Assert.DoesNotContain("1111111111", html);
        Assert.True(html.IndexOf("Primer p", StringComparison.Ordinal) < html.IndexOf("2222222222", StringComparison.Ordinal));
        Assert.True(html.IndexOf("2222222222", StringComparison.Ordinal) < html.IndexOf("article-cta", StringComparison.Ordinal));
    }
}
