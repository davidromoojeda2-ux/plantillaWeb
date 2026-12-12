using System.Text.RegularExpressions;
using Domain.ContentBlocks;
using Domain.Entities;
using Domain.ValueObjects;
using Infrastructure.Persistence;
using Microsoft.Extensions.DependencyInjection;
using MongoDB.Driver;
using Web.IntegrationTests.Infraestructura;

namespace Web.IntegrationTests.Medios;

/// <summary>
/// Punto focal y texto alternativo en el HTML público (cambio <c>fase-7-biblioteca-medios</c>).
/// Las instantáneas no llevan imágenes: aquí se siembran las que hacen falta y se limpian al acabar.
/// </summary>
[Collection(SiteCollection.Name)]
public sealed partial class ImagenesEnElSitioPublicoTests(SiteFactory factory) : IAsyncLifetime
{
    private const string FocalStyle = "object-position: 30% 20%";
    private const string ExternalUrl = "https://example.com/portada-externa.jpg";

    private readonly string _tag = Guid.NewGuid().ToString("N")[..8];
    private readonly List<ImageMetadata> _images = [];
    private readonly List<Article> _articles = [];

    private ImageMetadata _withFocal = null!;
    private ImageMetadata _withoutFocal = null!;
    private ImageMetadata _bodyFocal = null!;
    private ImageMetadata _blockWins = null!;
    private ImageMetadata _libraryWins = null!;
    private ImageMetadata _bothAutomatic = null!;
    private ImageMetadata _bothWritten = null!;
    private ImageMetadata _renamed = null!;

    [GeneratedRegex("<img[^>]*>")]
    private static partial Regex ImgTag();

    private ImageMetadata Image(string fileName, string alt, FocalPoint? focal = null, string? uploadedAs = null)
    {
        var folder = uploadedAs is null ? $"images/2025/03/sp-{_tag}-{_images.Count}" : $"images/2025/03/{uploadedAs}-{_tag}";
        var image = new ImageMetadata
        {
            OriginalFileName = fileName,
            Alt = alt,
            Focal = focal,
            Variants =
            [
                new ImageVariant { Width = 400, Key = $"{folder}-400.webp", PublicUrl = $"/uploads/{folder}-400.webp" },
                new ImageVariant { Width = 800, Key = $"{folder}-800.webp", PublicUrl = $"/uploads/{folder}-800.webp" }
            ]
        };
        _images.Add(image);
        return image;
    }

    private static string Folder(ImageMetadata image) => image.Variants[0].Key[..^"-400.webp".Length];

    private Article Published(string name, int minutesAgo, ImageMetadata? cover, string? coverUrl = null,
        bool featured = false, params ContentBlock[] blocks)
    {
        var article = new Article
        {
            Title = $"Artículo {name} {_tag}",
            Slug = $"{name}-{_tag}",
            Summary = "Un artículo de prueba para las imágenes del sitio público.",
            CategoryId = TestData.CategoriaId,
            CoverImageId = cover?.Id,
            CoverImageUrl = coverUrl,
            Featured = featured,
            Blocks = blocks.Length > 0 ? [.. blocks] : [Paragraph()]
        };
        article.Publicar(DateTime.UtcNow.AddMinutes(-minutesAgo));
        _articles.Add(article);
        return article;
    }

    private static ContentParagraphBlock Paragraph() =>
        new() { Text = RichText.Create("<p>Texto de prueba.</p>", "Texto de prueba.") };

    private static ContentImageBlock Block(ImageMetadata image, string alt) =>
        new() { ImageId = image.Id, Alt = PlainText.Create(alt) };

    private MongoDbContext Context(IServiceScope scope) => scope.ServiceProvider.GetRequiredService<MongoDbContext>();

    public async Task InitializeAsync()
    {
        _withFocal = Image("tejado.jpg", "Placas en un tejado", FocalPoint.Create(30, 20));
        _withoutFocal = Image("sin-foco.jpg", "Imagen sin punto focal");
        _bodyFocal = Image("cuerpo.jpg", "Alt de la biblioteca", FocalPoint.Create(30, 20));
        _blockWins = Image("foto-tejado.jpg", "foto tejado");
        _libraryWins = Image("cubierta.jpg", "Paneles en una cubierta");
        _bothAutomatic = Image("IMG_2031.jpg", "IMG 2031");
        _bothWritten = Image("otra.jpg", "Alt escrito en la biblioteca");
        _renamed = Image("placas-tejado.jpg", "Placas sobre un tejado de tejas", uploadedAs: "img_2034");

        // Primero en la portada: lleva la imagen con punto focal como portada, destacado y el más reciente.
        Published("destacado", 0, _withFocal, featured: true);
        Published("segundo", 1, _withFocal);
        Published("externa", 2, _withFocal, ExternalUrl);
        Published("sin-foco", 3, _withoutFocal);
        Published("cuerpo", 4, null, blocks:
        [
            Block(_bodyFocal, "Alt del bloque"),
            Block(_blockWins, "Placas en el tejado"),
            Block(_libraryWins, ""),
            Block(_bothAutomatic, "img_2031.jpg"),
            Block(_bothWritten, "Alt escrito en el bloque"),
            Block(_renamed, "IMG_2034")
        ]);

        using var scope = factory.CreateSystemScope();
        await Context(scope).Images.InsertManyAsync(_images);
        await Context(scope).Articles.InsertManyAsync(_articles);
        await factory.ClearOutputCacheAsync();
    }

    public async Task DisposeAsync()
    {
        using var scope = factory.CreateSystemScope();
        var imageIds = _images.Select(i => i.Id).ToList();
        var articleIds = _articles.Select(a => a.Id).ToList();
        await Context(scope).Images.DeleteManyAsync(i => imageIds.Contains(i.Id));
        await Context(scope).Articles.DeleteManyAsync(a => articleIds.Contains(a.Id));
        await factory.ClearOutputCacheAsync();
    }

    private async Task<string> GetAsync(string path)
    {
        using var client = factory.CreatePublicClient();
        return await client.GetStringAsync(path);
    }

    private static IEnumerable<string> Imgs(string html) => ImgTag().Matches(html).Select(m => m.Value);

    private static string ImgWith(string html, string text) =>
        Assert.Single(Imgs(html), tag => tag.Contains(text, StringComparison.Ordinal));

    [Fact]
    public async Task El_hero_de_la_portada_lleva_el_punto_focal_de_la_imagen_elegida()
    {
        var html = await GetAsync("/");

        var hero = Imgs(html).Where(t => t.Contains("hero__slide")).ToList();
        Assert.Contains(hero, t => t.Contains(Folder(_withFocal)) && t.Contains(FocalStyle));
        Assert.DoesNotContain(hero, t => t.Contains(Folder(_withoutFocal)) && t.Contains("object-position"));
    }

    [Fact]
    public async Task La_publicacion_principal_y_las_miniaturas_de_la_portada_llevan_el_punto_focal()
    {
        var html = await GetAsync("/");

        var lead = Regex.Match(html, "latest__lead-media\">\\s*(<img[^>]*>)").Groups[1].Value;
        Assert.Contains(Folder(_withFocal), lead);
        Assert.Contains(FocalStyle, lead);

        var thumbs = Regex.Matches(html, "latest__thumb\">\\s*(<img[^>]*>)").Select(m => m.Groups[1].Value).ToList();
        Assert.Contains(thumbs, t => t.Contains(Folder(_withFocal)) && t.Contains(FocalStyle));
        Assert.DoesNotContain(thumbs, t => t.Contains(Folder(_withoutFocal)) && t.Contains("object-position"));
    }

    [Fact]
    public async Task Las_tarjetas_de_publicaciones_llevan_el_punto_focal_solo_si_se_eligio()
    {
        var html = await GetAsync("/publicaciones");

        var cards = Imgs(html).Where(t => t.Contains(Folder(_withFocal))).ToList();
        Assert.NotEmpty(cards);
        Assert.All(cards, t => Assert.Contains(FocalStyle, t));
        Assert.DoesNotContain("style=", ImgWith(html, Folder(_withoutFocal)));
    }

    [Fact]
    public async Task La_cabecera_de_categoria_lleva_el_punto_focal_de_la_primera_publicacion()
    {
        var html = await GetAsync($"/categoria/{TestData.CategoriaSlug}");

        var header = Imgs(html).Single(t => t.Contains("page-hero__bg"));
        Assert.Contains(Folder(_withFocal), header);
        Assert.Contains(FocalStyle, header);
    }

    [Fact]
    public async Task Una_portada_por_URL_externa_no_aplica_el_punto_focal_de_su_imagen()
    {
        var html = await GetAsync("/publicaciones");

        Assert.DoesNotContain("object-position", ImgWith(html, ExternalUrl));
    }

    [Fact]
    public async Task La_portada_del_articulo_no_lleva_punto_focal()
    {
        var html = await GetAsync($"/articulos/destacado-{_tag}");

        var cover = Imgs(html).Single(t => t.Contains("data-remove-figure-on-error"));
        Assert.Contains(Folder(_withFocal), cover);
        Assert.DoesNotContain("object-position", cover);
    }

    [Fact]
    public async Task Una_imagen_del_cuerpo_lleva_el_punto_focal_de_su_ficha()
    {
        var html = await GetAsync($"/articulos/cuerpo-{_tag}");

        Assert.Contains(FocalStyle, ImgWith(html, Folder(_bodyFocal)));
        Assert.DoesNotContain("object-position", ImgWith(html, Folder(_libraryWins)));
    }

    [Theory]
    [InlineData(nameof(_bodyFocal), "Alt del bloque")]
    [InlineData(nameof(_blockWins), "Placas en el tejado")]
    [InlineData(nameof(_libraryWins), "Paneles en una cubierta")]
    [InlineData(nameof(_bothAutomatic), "img_2031.jpg")]
    [InlineData(nameof(_bothWritten), "Alt escrito en el bloque")]
    [InlineData(nameof(_renamed), "Placas sobre un tejado de tejas")]
    public async Task El_texto_alternativo_del_cuerpo_sale_del_bloque_si_lo_escribio_una_persona(string field, string expected)
    {
        var image = (ImageMetadata)GetType()
            .GetField(field, System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!
            .GetValue(this)!;

        var html = await GetAsync($"/articulos/cuerpo-{_tag}");

        Assert.Contains($"alt=\"{expected}\"", ImgWith(html, Folder(image)));
    }
}
