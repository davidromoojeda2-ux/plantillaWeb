using System.Net;
using System.Text.RegularExpressions;
using System.Xml.Linq;
using AngleSharp.Dom;
using AngleSharp.Html.Dom;
using AngleSharp.Html.Parser;
using Application.Articles;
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
using paginaWeb.Components.Admin.Articles;
using Web.IntegrationTests.Infraestructura;

namespace Web.IntegrationTests.Admin;

/// <summary>
/// Reglas de guardado con la base real (los formularios de página y de artículo, con el componente y los servicios reales) (cambio <c>fase-7-formularios-blazor</c>, tarea 2):
/// abrir y guardar no cambia lo público, aprobar exige decisión y una página sin subtítulo se guarda.
/// </summary>
[Collection(SiteCollection.Name)]
public class SaveRulesTests(SiteFactory factory)
{
    private MongoDbContext Db => factory.Services.GetRequiredService<MongoDbContext>();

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
        var editor = await AdminClient.AddUserAsync(factory, AdminRole.Editor);
        using var visitor = factory.CreatePublicClient();
        var before = await PublicImagesAsync(visitor, article.Slug);
        Assert.Contains($"/articulos/{article.Slug}", before); // la tarjeta está

        // Abrir el formulario y guardar sin tocar nada: el editor devuelve el cuerpo con el que se montó.
        var form = await factory.OpenAsync<ArticleForm>(editor, new() { ["Id"] = article.Id });
        await form.ClickAsync("saveTop");
        Assert.Equal("Artículo actualizado y publicado.", form.Text("div[role=status]"));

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
    public async Task Abrir_y_guardar_un_articulo_cuya_subcategoria_se_borro_conserva_la_categoria()
    {
        var article = await InsertPublishedAsync($"guardar-sin-subcategoria-{Guid.NewGuid():N}", a =>
        {
            a.CategoryId = TestData.CategoriaId;
            a.SubcategoryId = "c000000000000000000000ff"; // ya no existe
        });
        try
        {
            var form = await factory.OpenAsync<ArticleForm>(await AdminClient.AddUserAsync(factory, AdminRole.Editor), new() { ["Id"] = article.Id });
            await form.ClickAsync("saveTop");

            Assert.Equal("Artículo actualizado y publicado.", form.Text("div[role=status]"));
            var stored = await Db.Articles.Find(a => a.Id == article.Id).SingleAsync();
            Assert.Equal((TestData.CategoriaId, null), (stored.CategoryId, stored.SubcategoryId));
        }
        finally
        {
            await Db.Articles.DeleteOneAsync(a => a.Id == article.Id);
            await Db.ContentVersions.DeleteManyAsync(v => v.ContentId == article.Id);
        }
    }

    [Fact]
    public async Task Aprobar_de_todas_formas_publica_el_texto_de_la_pantalla_y_no_el_de_otra_persona()
    {
        var article = await SendToReviewAsync($"aprobar-encima-{Guid.NewGuid():N}");
        try
        {
            var form = await factory.OpenAsync<ArticleForm>(await AdminClient.AddUserAsync(factory, AdminRole.Editor), new() { ["Id"] = article.Id });
            form.Js.Module.Results["readBody"] = """[{"type":"paragraph","text":"Texto que ve quien aprueba."}]""";
            await Db.Articles.UpdateOneAsync(a => a.Id == article.Id, Builders<Article>.Update
                .Set(a => a.Title, "Título que nadie ha revisado").Set(a => a.UpdatedAt, DateTime.UtcNow.AddMinutes(1)));
            await form.ChangeAsync("decisionPublish", "on");

            await form.ClickAsync("approve");
            Assert.Equal(ArticleStatus.EnRevision, (await Db.Articles.Find(a => a.Id == article.Id).SingleAsync()).Status);
            await form.ClickTextAsync("Aprobar de todas formas");

            Assert.Equal("Artículo aprobado y publicado.", form.Text("div[role=status]"));
            var stored = await Db.Articles.Find(a => a.Id == article.Id).SingleAsync();
            Assert.Equal((article.Title, ArticleStatus.Publicado), (stored.Title, stored.Status));
            Assert.Contains("Texto que ve quien aprueba.", Assert.IsType<ContentParagraphBlock>(Assert.Single(stored.Blocks)).Text.Html);
        }
        finally
        {
            await Db.Articles.DeleteOneAsync(a => a.Id == article.Id);
            await Db.ContentVersions.DeleteManyAsync(v => v.ContentId == article.Id);
        }
    }

    [Fact]
    public async Task Guardar_encima_no_cambia_la_direccion_de_un_articulo_que_otra_persona_acaba_de_publicar()
    {
        var title = $"Guía de placas {Guid.NewGuid():N}";
        var slug = Application.Services.SlugGenerator.Slugify(title); // sale del título: lo sigue mientras no se publique
        var editor = await AdminClient.AddUserAsync(factory, AdminRole.Editor);
        var creating = await factory.OpenAsync<ArticleForm>(editor);
        creating.Js.Module.Results["readBody"] = """[{"type":"paragraph","text":"Texto."}]""";
        await creating.FillAndSaveAsync(title, slug);
        var article = await Db.Articles.Find(a => a.Slug == slug).SingleAsync();
        try
        {
            var form = await factory.OpenAsync<ArticleForm>(editor, new() { ["Id"] = article.Id });
            form.Js.Module.Results["readBody"] = """[{"type":"paragraph","text":"Texto."}]""";
            await Db.Articles.UpdateOneAsync(a => a.Id == article.Id, Builders<Article>.Update
                .Set(a => a.Status, ArticleStatus.Publicado).Set(a => a.PublishedAt, DateTime.UtcNow)
                .Set(a => a.UpdatedAt, DateTime.UtcNow.AddMinutes(1)));
            await form.ChangeAsync("title", "Nuevo titular para la guía");
            Assert.StartsWith("nuevo-titular", form.Html().QuerySelector("#slug")!.GetAttribute("value")); // aún sigue al título

            await form.ClickAsync("saveTop");
            await form.ClickTextAsync("Guardar encima");

            var stored = await Db.Articles.Find(a => a.Id == article.Id).SingleAsync();
            Assert.Equal((slug, ArticleStatus.Publicado, "Nuevo titular para la guía"), (stored.Slug, stored.Status, stored.Title));
            Assert.Equal(slug, form.Html().QuerySelector("#slug")!.GetAttribute("value"));
        }
        finally
        {
            await Db.Articles.DeleteOneAsync(a => a.Id == article.Id);
            await Db.ContentVersions.DeleteManyAsync(v => v.ContentId == article.Id);
        }
    }

    [Fact]
    public async Task Un_revisor_que_aprueba_encima_de_otra_aprobacion_lo_sabe_y_el_formulario_se_cierra()
    {
        var article = await SendToReviewAsync($"dos-revisores-{Guid.NewGuid():N}");
        try
        {
            var first = await factory.OpenAsync<ArticleForm>(await AdminClient.AddUserAsync(factory, AdminRole.Revisor), new() { ["Id"] = article.Id });
            var second = await factory.OpenAsync<ArticleForm>(await AdminClient.AddUserAsync(factory, AdminRole.Revisor), new() { ["Id"] = article.Id });
            await second.ChangeAsync("decisionPublish", "on");
            await second.ClickAsync("approve");

            await first.ChangeAsync("decisionKeep", "on");
            await first.ClickAsync("approve");
            await first.ClickTextAsync("Aprobar de todas formas");

            Assert.Contains("Otra persona ya revisó este artículo", first.Text("#formMessage"));
            Assert.False(first.Has("[data-approval]"));
            Assert.False(first.Has("#saveTop"));
            Assert.Contains("Ya no puedes editar este artículo", first.Html().Body!.TextContent);
            Assert.Equal(ArticleStatus.Publicado, (await Db.Articles.Find(a => a.Id == article.Id).SingleAsync()).Status);
        }
        finally
        {
            await Db.Articles.DeleteOneAsync(a => a.Id == article.Id);
            await Db.ContentVersions.DeleteManyAsync(v => v.ContentId == article.Id);
        }
    }

    [Fact]
    public async Task Validar_corregir_y_revisar_el_SEO_con_los_servicios_reales_leen_la_pantalla_y_no_guardan_nada()
    {
        var editor = await AdminClient.AddUserAsync(factory, AdminRole.Editor);
        var form = await factory.OpenAsync<ArticleForm>(editor);
        form.Js.Module.Results["readBody"] = """[{"type":"heading","level":1,"text":"Un título dentro del cuerpo"},{"type":"paragraph","text":"Texto."}]""";
        const string title = "Baterías de litio para tu casa";
        await form.ChangeAsync("title", title);
        await form.ChangeAsync("slug", "Con Espacios");

        await form.ClickAsync("validate");
        var result = form.Text("[data-validation-result]");
        Assert.Contains("solo admite minúsculas", result);
        Assert.Contains("No uses encabezados de nivel 1", result);
        Assert.Contains("Ir al bloque 1", result);

        // Sin clave de IA, corregir lo dice y no toca nada.
        form.Js.Confirm = true;
        await form.ClickAsync("correctAi");
        Assert.Contains("La IA no está configurada", form.Text("#validationMessage"));
        Assert.Empty(form.Js.Module.Of("replaceBody"));

        await form.ClickTextAsync("Revisar");
        Assert.True(form.Has("[data-seo-review]"));
        Assert.Equal(0, await Db.Articles.CountDocumentsAsync(a => a.Title == title));
    }

    /// <summary>Un artículo en revisión escrito por una autora, listo para que lo revise otra persona.</summary>
    private async Task<Article> SendToReviewAsync(string slug)
    {
        var author = await AdminClient.AddUserAsync(factory, AdminRole.Autor);
        var form = await factory.OpenAsync<ArticleForm>(author);
        form.Js.Module.Results["readBody"] = """[{"type":"paragraph","text":"Texto."}]""";
        await form.FillAndSaveAsync("Artículo pendiente de revisión", slug, "EnRevision");
        return await Db.Articles.Find(a => a.Slug == slug).SingleAsync();
    }

    [Fact]
    public async Task Aprobar_sin_decision_no_publica_el_articulo()
    {
        var article = await SendToReviewAsync($"sin-decision-{Guid.NewGuid():N}");
        try
        {
            var reviewer = await factory.OpenAsync<ArticleForm>(await AdminClient.AddUserAsync(factory, AdminRole.Revisor), new() { ["Id"] = article.Id });
            await reviewer.ClickAsync("approve");
            Assert.Contains("Elige qué hacer con el artículo", reviewer.Text("[data-approval]")); // el panel no trae nada marcado

            // Y el caso de uso se niega a aprobar sin decisión, venga la petición de donde venga.
            using var scope = factory.CreateSystemScope();
            var result = await scope.ServiceProvider.GetRequiredService<ICommandHandler<ApproveArticleCommand, ArticleResponseDto>>()
                .HandleAsync(new ApproveArticleCommand(article.Id, null));
            Assert.Equal("Decision", result.Error!.Field);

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
        var article = await SendToReviewAsync($"revisor-sesion-{Guid.NewGuid():N}");
        try
        {
            var reviewerUser = await AdminClient.AddUserAsync(factory, AdminRole.Revisor);
            var reviewer = await factory.OpenAsync<ArticleForm>(reviewerUser, new() { ["Id"] = article.Id });

            await reviewer.ChangeAsync("decisionKeep", "on");
            await reviewer.ClickAsync("approve");

            Assert.Equal("Artículo aprobado. Queda como borrador revisado.", reviewer.Text("div[role=status]"));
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

    [Fact]
    public async Task Una_direccion_de_articulo_con_formato_no_valido_se_rechaza_junto_al_campo()
    {
        const string slug = "mi dirección";
        var editor = await AdminClient.AddUserAsync(factory, AdminRole.Editor);
        var form = await factory.OpenAsync<ArticleForm>(editor);
        form.Js.Module.Results["readBody"] = """[{"type":"paragraph","text":"Texto."}]""";

        await form.FillAndSaveAsync("Título de una prueba", slug, "Borrador");

        Assert.Contains("minúsculas", form.Text("#slug-error"));
        Assert.Equal("slug-error", form.Html().QuerySelector("#slug")!.GetAttribute("aria-describedby"));
        Assert.Equal("true", form.Html().QuerySelector("#slug")!.GetAttribute("aria-invalid"));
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

    // ─── Material de experiencia (cambio redaccion-con-experiencia) ────────────

    [Fact]
    public async Task El_material_de_experiencia_se_guarda_se_vuelve_a_mostrar_y_no_sale_en_la_web()
    {
        var article = await InsertPublishedAsync("articulo-con-caso-privado", _ => { });
        try
        {
            var user = await AdminClient.AddUserAsync(factory, AdminRole.Editor);
            var parameters = new Dictionary<string, object?> { ["Id"] = article.Id };

            var form = await factory.OpenAsync<ArticleForm>(user, parameters);
            Assert.False(form.Html().QuerySelector("[data-experience]")!.HasAttribute("open"));
            // El caso puede llevar datos de otra persona: ningún campo suyo va a la copia que dura días en el navegador.
            var fields = form.Html().QuerySelectorAll("[data-experience] [data-draft-field]");
            Assert.Equal(10, fields.Length);
            Assert.All(fields, field => Assert.True(field.HasAttribute("data-draft-private"), field.Id));
            await form.ChangeAsync("experienceSituation", "Casa secretísima con 4 kWp");
            await form.ChangeAsync("experienceSolution", "Se ajustó el inversor");
            await form.ChangeAsync("experienceOrigin", "lector");
            await form.ChangeAsync("experienceAttribution", "Marta, lectora de Getafe");
            Assert.Contains("permiso", form.Text("#experienceState"));
            await form.ClickAsync("saveTop");

            var stored = await Db.Articles.Find(a => a.Id == article.Id).SingleAsync();
            Assert.Equal("Casa secretísima con 4 kWp", stored.Experience!.Situation);
            Assert.False(stored.Experience.IsUsable);

            var again = await factory.OpenAsync<ArticleForm>(user, parameters);
            Assert.True(again.Html().QuerySelector("[data-experience]")!.HasAttribute("open"));
            Assert.Equal("Casa secretísima con 4 kWp", again.Html().QuerySelector("#experienceSituation")!.GetAttribute("value"));
            Assert.Equal("lector", again.Html().QuerySelector("#experienceOrigin")!.GetAttribute("value"));

            var visitor = factory.CreatePublicClient();
            var page = await (await visitor.GetAsync("/articulos/articulo-con-caso-privado")).Content.ReadAsStringAsync();
            Assert.Contains("Texto del artículo.", page);
            Assert.DoesNotContain("secretísima", WebUtility.HtmlDecode(page));
            Assert.DoesNotContain("Getafe", page);
            Assert.DoesNotContain("secretísima", stored.SearchText);
        }
        finally
        {
            await Db.Articles.DeleteOneAsync(a => a.Id == article.Id);
            await Db.ContentVersions.DeleteManyAsync(v => v.ContentId == article.Id);
        }
    }
}
