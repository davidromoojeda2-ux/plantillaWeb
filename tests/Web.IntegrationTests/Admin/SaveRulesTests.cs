using System.Net;
using System.Text.RegularExpressions;
using System.Xml.Linq;
using AngleSharp.Dom;
using AngleSharp.Html.Dom;
using AngleSharp.Html.Parser;
using Application.Common;
using Application.DTOs;
using Application.DTOs.ContentBlocks;
using Application.Mappers;
using Application.Pages;
using Domain.Common;
using Domain.Content;
using Domain.ContentBlocks;
using Domain.Entities;
using Domain.ValueObjects;
using Infrastructure.Persistence;
using Microsoft.Extensions.DependencyInjection;
using MongoDB.Driver;
using Web.IntegrationTests.Infraestructura;

namespace Web.IntegrationTests.Admin;

/// <summary>
/// Reglas de guardado con la base real (los formularios de página, con el caso de uso; los de artículo, con el formulario MVC actual) (cambio <c>fase-7-formularios-blazor</c>, tarea 2):
/// abrir y guardar no cambia lo público, aprobar exige decisión y una página sin subtítulo se guarda.
/// </summary>
[Collection(SiteCollection.Name)]
public class SaveRulesTests(SiteFactory factory)
{
    private MongoDbContext Db => factory.Services.GetRequiredService<MongoDbContext>();

    private static async Task<List<(string Name, string Value)>> FormAsync(HttpClient http, string path, string selector)
    {
        using var page = new HtmlParser().ParseDocument(await http.GetStringAsync(path));
        var form = page.QuerySelector(selector) ?? throw new InvalidOperationException($"{selector} no está en {path}");
        var fields = new List<(string, string)>();
        foreach (var input in form.QuerySelectorAll("input[name]").OfType<IHtmlInputElement>())
        {
            if (input.Name == "__RequestVerificationToken" || input.Type is "checkbox" or "radio" && !input.IsChecked) continue;
            fields.Add((input.Name!, input.Value));
        }

        fields.AddRange(form.QuerySelectorAll("textarea[name]").OfType<IHtmlTextAreaElement>().Select(a => (a.Name!, a.Value ?? string.Empty)));
        fields.AddRange(form.QuerySelectorAll("select[name]").OfType<IHtmlSelectElement>().Select(s => (s.Name!, s.Value ?? string.Empty)));
        return fields;
    }

    private async Task<ImageMetadata> InsertImageAsync(string name)
    {
        var image = new ImageMetadata
        {
            Id = EntityId.New(), OriginalFileName = $"{name}.jpg", Alt = $"Foto {name}", OriginalWidth = 1600, OriginalHeight = 900,
            Variants =
            [
                new ImageVariant { Width = 400, Key = $"{name}-400.webp", PublicUrl = $"/uploads/{name}-400.webp" },
                new ImageVariant { Width = 1600, Key = $"{name}-1600.webp", PublicUrl = $"/uploads/{name}-1600.webp" }
            ],
            Storage = "local"
        };
        await Db.Images.InsertOneAsync(image);
        return image;
    }

    private async Task<Article> InsertPublishedAsync(string slug, Action<Article> change)
    {
        var now = DateTime.UtcNow;
        var article = new Article
        {
            Title = "Artículo para abrir y guardar", Slug = slug, Summary = "Resumen suficientemente largo para la prueba.",
            Author = "Redacción de pruebas", AuthorId = TestData.AutorId, CategoryId = TestData.CategoriaId, Tags = ["solar"],
            Blocks = [new ContentParagraphBlock { Text = RichText.Create("<p>Texto del artículo.</p>", "Texto del artículo.") }]
        };
        change(article);
        article.Publicar(now);
        article.UpdatedAt = now;
        article.ClearDomainEvents();
        article.SearchText = article.BuildSearchText();
        await Db.Articles.InsertOneAsync(article);
        return article;
    }

    private static ContentImageBlock Photo(ImageMetadata image) => new()
    {
        ImageId = image.Id, Url = SafeUrl.CreateImageUrl(image.Variants[^1].PublicUrl!), Alt = PlainText.Create("Placas en un tejado")
    };

    /// <summary>Lo público que depende de la portada y las imágenes: cabecera, Open Graph, JSON-LD, tarjeta y sitemap de imágenes.</summary>
    private async Task<string> PublicImagesAsync(HttpClient visitor, string slug)
    {
        await factory.ClearOutputCacheAsync();
        var parser = new HtmlParser();
        var page = parser.ParseDocument(await visitor.GetStringAsync($"/articulos/{slug}"));
        var list = parser.ParseDocument(await visitor.GetStringAsync("/publicaciones"));

        var card = list.QuerySelectorAll($"a[href='/articulos/{slug}']").Select(a => a.Closest("article")?.OuterHtml).FirstOrDefault(c => c is not null);
        var sitemap = XDocument.Parse(await visitor.GetStringAsync("/sitemaps/blog.xml"));
        var entry = sitemap.Descendants().First(e => e.Name.LocalName == "url" && e.Elements().First().Value.EndsWith($"/{slug}"));

        var jsonLd = string.Join("\n", page.QuerySelectorAll("script[type='application/ld+json']").Select(s => s.TextContent));
        return string.Join("\n---\n",
            string.Join("\n", page.QuerySelectorAll("img").Select(i => i.OuterHtml)),
            page.QuerySelector("meta[property='og:image']")?.GetAttribute("content"),
            page.QuerySelector("meta[name='twitter:image']")?.GetAttribute("content"),
            Regex.Replace(jsonLd, "\"dateModified\":\"[^\"]*\"", string.Empty),
            Regex.Replace(card ?? string.Empty, @"\d+ lecturas", "N lecturas"),
            string.Join("\n", entry.Descendants().Where(e => e.Name.LocalName == "image").Select(e => e.ToString())));
    }

    private async Task AssertSaveKeepsPublicHtmlAsync(Article article)
    {
        using var editor = await AdminClient.SignInAsync(factory, AdminRole.Editor);
        using var visitor = factory.CreatePublicClient();
        var before = await PublicImagesAsync(visitor, article.Slug);
        Assert.Contains($"/articulos/{article.Slug}", before); // la tarjeta está

        var edit = $"/admin/articulos/editar/{article.Id}";
        using var saved = await editor.PostFormAsync(edit, edit, [.. await FormAsync(editor, edit, "#articleForm")]);
        Assert.Equal(HttpStatusCode.Redirect, saved.StatusCode);

        Assert.Equal(before, await PublicImagesAsync(visitor, article.Slug));
    }

    [Fact]
    public async Task Abrir_y_guardar_un_articulo_con_portada_de_la_biblioteca_no_cambia_lo_publico()
    {
        var cover = await InsertImageAsync("portada-" + Guid.NewGuid().ToString("N")[..8]);
        var body = await InsertImageAsync("cuerpo-" + Guid.NewGuid().ToString("N")[..8]);
        var article = await InsertPublishedAsync($"guardar-portada-{Guid.NewGuid():N}", a =>
        {
            a.CoverImageId = cover.Id;
            a.ImageIds = [cover.Id]; // como lo deja MCP
            a.Blocks.Add(Photo(body));
        });
        try
        {
            await AssertSaveKeepsPublicHtmlAsync(article);

            var stored = await Db.Articles.Find(a => a.Id == article.Id).SingleAsync();
            Assert.Equal(cover.Id, stored.CoverImageId);
            Assert.Null(stored.CoverImageUrl);
            Assert.Equal([body.Id, cover.Id], stored.ImageIds);
            Assert.Equal(["solar"], stored.Tags);
        }
        finally
        {
            await Db.Articles.DeleteOneAsync(a => a.Id == article.Id);
            await Db.ContentVersions.DeleteManyAsync(v => v.ContentId == article.Id);
            await Db.Images.DeleteManyAsync(i => i.Id == cover.Id || i.Id == body.Id);
        }
    }

    [Fact]
    public async Task Abrir_y_guardar_un_articulo_sin_portada_no_convierte_la_imagen_del_cuerpo_en_portada()
    {
        var body = await InsertImageAsync("cuerpo-" + Guid.NewGuid().ToString("N")[..8]);
        var article = await InsertPublishedAsync($"guardar-sin-portada-{Guid.NewGuid():N}", a => a.Blocks.Add(Photo(body)));
        try
        {
            await AssertSaveKeepsPublicHtmlAsync(article);

            var stored = await Db.Articles.Find(a => a.Id == article.Id).SingleAsync();
            Assert.Null(stored.CoverImageUrl);
            Assert.Null(stored.CoverImageId);
        }
        finally
        {
            await Db.Articles.DeleteOneAsync(a => a.Id == article.Id);
            await Db.ContentVersions.DeleteManyAsync(v => v.ContentId == article.Id);
            await Db.Images.DeleteOneAsync(i => i.Id == body.Id);
        }
    }

    [Fact]
    public async Task Abrir_y_guardar_un_articulo_con_portada_por_URL_externa_la_conserva()
    {
        var article = await InsertPublishedAsync($"guardar-url-{Guid.NewGuid():N}", a => a.CoverImageUrl = "https://imagenes.example.com/portada.jpg");
        try
        {
            await AssertSaveKeepsPublicHtmlAsync(article);

            Assert.Equal("https://imagenes.example.com/portada.jpg", (await Db.Articles.Find(a => a.Id == article.Id).SingleAsync()).CoverImageUrl);
        }
        finally
        {
            await Db.Articles.DeleteOneAsync(a => a.Id == article.Id);
            await Db.ContentVersions.DeleteManyAsync(v => v.ContentId == article.Id);
        }
    }

    [Fact]
    public async Task Aprobar_sin_decision_no_publica_el_articulo()
    {
        var author = await AdminClient.AddUserAsync(factory, AdminRole.Autor);
        using var http = await AdminClient.SignInAsync(factory, author);
        var slug = $"sin-decision-{Guid.NewGuid():N}";
        using var sent = await http.PostFormAsync("/admin/articulos/nuevo", "/admin/articulos/nuevo",
            ("Title", "Artículo pendiente de decisión"), ("Slug", slug), ("Summary", "Resumen suficientemente largo para la prueba."),
            ("AuthorId", TestData.AutorId), ("Status", "EnRevision"), ("CategoryId", TestData.CategoriaId),
            ("BlocksJson", """[{"type":"paragraph","text":"Texto."}]"""));
        Assert.Equal(HttpStatusCode.Redirect, sent.StatusCode);
        var article = await Db.Articles.Find(a => a.Slug == slug).SingleAsync();
        try
        {
            using var reviewer = await AdminClient.SignInAsync(factory, AdminRole.Revisor);
            using var approved = await reviewer.PostFormAsync($"/admin/articulos/editar/{article.Id}", $"/admin/articulos/aprobar/{article.Id}");

            Assert.Equal(HttpStatusCode.Redirect, approved.StatusCode);
            var stored = await Db.Articles.Find(a => a.Id == article.Id).SingleAsync();
            Assert.Equal(ArticleStatus.EnRevision, stored.Status);
            Assert.Null(stored.PublishedAt);
        }
        finally
        {
            await Db.Articles.DeleteOneAsync(a => a.Id == article.Id);
        }
    }

    [Fact]
    public async Task Aprobar_deja_quien_revisa_la_cuenta_de_la_sesion()
    {
        var author = await AdminClient.AddUserAsync(factory, AdminRole.Autor);
        using var http = await AdminClient.SignInAsync(factory, author);
        var slug = $"revisor-sesion-{Guid.NewGuid():N}";
        using var sent = await http.PostFormAsync("/admin/articulos/nuevo", "/admin/articulos/nuevo",
            ("Title", "Artículo que revisa otra persona"), ("Slug", slug), ("Summary", "Resumen suficientemente largo para la prueba."),
            ("AuthorId", TestData.AutorId), ("Status", "EnRevision"), ("CategoryId", TestData.CategoriaId),
            ("BlocksJson", """[{"type":"paragraph","text":"Texto."}]"""));
        var article = await Db.Articles.Find(a => a.Slug == slug).SingleAsync();
        try
        {
            var reviewerUser = await AdminClient.AddUserAsync(factory, AdminRole.Revisor);
            using var reviewer = await AdminClient.SignInAsync(factory, reviewerUser);
            using var approved = await reviewer.PostFormAsync($"/admin/articulos/editar/{article.Id}",
                $"/admin/articulos/aprobar/{article.Id}", ("decision", "KeepDraft"));

            Assert.Equal(HttpStatusCode.Redirect, approved.StatusCode);
            Assert.Equal(reviewerUser.Username, (await Db.Articles.Find(a => a.Id == article.Id).SingleAsync()).ReviewedBy);
        }
        finally
        {
            await Db.Articles.DeleteOneAsync(a => a.Id == article.Id);
        }
    }

    private async Task<Result<PageResponseDto>> SavePageAsync(string? id, Action<PageDto> change, DateTime? expected = null)
    {
        using var scope = factory.CreateSystemScope();
        var values = new PageDto { Title = "Página de prueba", Slug = $"prueba-{Guid.NewGuid():N}", Blocks = [new ContentParagraphBlockDto { Text = "Texto de la página." }] };
        change(values);
        return await scope.ServiceProvider.GetRequiredService<ICommandHandler<SavePageCommand, PageResponseDto>>()
            .HandleAsync(new SavePageCommand(id, values, expected));
    }

    [Fact]
    public async Task Una_pagina_sin_subtitulo_se_guarda()
    {
        var slug = $"sin-subtitulo-{Guid.NewGuid():N}";
        var createdId = string.Empty;

        var result = await SavePageAsync(null, page => (page.Slug, page.Title, page.Subtitle, page.ShowInFooter) = (slug, "Página sin subtítulo", "", false));

        try
        {
            Assert.True(result.IsSuccess, result.Error?.Message);
            var stored = await Db.Pages.Find(p => p.Slug == slug).SingleAsync();
            createdId = stored.Id;
            Assert.Equal(string.Empty, stored.Subtitle);
        }
        finally
        {
            await Db.Pages.DeleteManyAsync(p => p.Slug == slug);
            await Db.ContentVersions.DeleteManyAsync(v => v.ContentId == createdId);
        }
    }

    [Fact]
    public async Task Una_direccion_de_pagina_con_formato_no_valido_se_rechaza_junto_al_campo()
    {
        const string slug = "Mi Dirección";

        var result = await SavePageAsync(null, page => page.Slug = slug);

        Assert.True(result.IsFailure);
        Assert.Equal("Slug", result.Error!.Field);
        Assert.Contains("minúsculas", result.Error.Message);
        Assert.False(await Db.Pages.Find(p => p.Slug == slug).AnyAsync());
    }

    [Theory]
    [InlineData("/admin/articulos/nuevo", "mi dirección")]
    public async Task Una_direccion_con_formato_no_valido_se_rechaza_junto_al_formulario(string path, string slug)
    {
        using var editor = await AdminClient.SignInAsync(factory, AdminRole.Editor);

        using var response = await editor.PostFormAsync(path, path,
            ("Title", "Título de una prueba"), ("Slug", slug), ("Subtitle", ""), ("Summary", "Resumen suficientemente largo para la prueba."),
            ("AuthorId", TestData.AutorId), ("Status", "Borrador"), ("CategoryId", TestData.CategoriaId),
            ("BlocksJson", """[{"type":"paragraph","text":"Texto."}]"""));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode); // vuelve a pintar el formulario
        Assert.Contains("minúsculas", WebUtility.HtmlDecode(await response.Content.ReadAsStringAsync()));
        Assert.False(await Db.Articles.Find(a => a.Slug == slug).AnyAsync());
    }

    [Fact]
    public async Task Guardar_una_pagina_vacia_la_cache_publica_sin_esperar_a_que_caduque()
    {
        var original = await Db.Pages.Find(p => p.Slug == FixedPages.Contacto).SingleAsync();
        using var visitor = factory.CreatePublicClient();
        await factory.ClearOutputCacheAsync();
        try
        {
            Assert.DoesNotContain("Título cambiado desde el formulario", await visitor.GetStringAsync("/contacto"));
            var saved = await SavePageAsync(original.Id, page =>
                (page.Title, page.Slug, page.Subtitle, page.Blocks) = ("Título cambiado desde el formulario", original.Slug, original.Subtitle, PageMapper.ToDto(original).Blocks));
            Assert.True(saved.IsSuccess, saved.Error?.Message);

            var html = string.Empty;
            for (var i = 0; i < 50 && !html.Contains("Título cambiado desde el formulario"); i++)
            {
                await Task.Delay(100);
                html = await visitor.GetStringAsync("/contacto");
            }

            Assert.Contains("Título cambiado desde el formulario", html);
        }
        finally
        {
            await Db.Pages.ReplaceOneAsync(p => p.Id == original.Id, original);
            await Db.ContentVersions.DeleteManyAsync(v => v.ContentId == original.Id);
            await factory.ClearOutputCacheAsync();
        }
    }
}
