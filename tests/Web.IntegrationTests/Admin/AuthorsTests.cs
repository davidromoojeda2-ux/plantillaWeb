using System.Net;
using Application.Authors;
using Application.Common;
using Application.Content;
using Application.DTOs;
using Domain.Entities;
using Infrastructure.Persistence;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using MongoDB.Bson;
using MongoDB.Driver;
using paginaWeb.Components.Admin.Articles;
using Web.IntegrationTests.Infraestructura;

namespace Web.IntegrationTests.Admin;

/// <summary>Autores: página pública, formulario y migración (cambio <c>fase-7-autores</c>).</summary>
[Collection(SiteCollection.Name)]
public class AuthorsTests(SiteFactory factory)
{
    private const string AuthorPath = "/autores/" + TestData.AutorSlug;

    private async Task<AuthorDto> SaveAsync(string? id, AuthorProfile profile)
    {
        using var scope = factory.CreateSystemScope();
        var result = await scope.ServiceProvider.GetRequiredService<ICommandHandler<SaveAuthorCommand, AuthorDto>>()
            .HandleAsync(new SaveAuthorCommand(id, profile));
        Assert.True(result.IsSuccess, result.Error?.Message);
        return result.Value;
    }

    private async Task DeleteAsync(string id)
    {
        using var scope = factory.CreateSystemScope();
        var result = await scope.ServiceProvider.GetRequiredService<ICommandHandler<DeleteAuthorCommand, Unit>>()
            .HandleAsync(new DeleteAuthorCommand(id));
        Assert.True(result.IsSuccess, result.Error?.Message);
    }

    [Fact]
    public async Task La_pagina_de_autor_muestra_biografia_y_solo_articulos_publicados()
    {
        using var http = factory.CreatePublicClient();
        var html = WebUtility.HtmlDecode(await http.GetStringAsync(AuthorPath));

        Assert.Contains("<h1 class=\"page-hero__title\">Redacción de pruebas</h1>", html);
        Assert.Contains("Equipo que escribe y contrasta las guías de prueba.", html);
        Assert.Contains($"/articulos/{TestData.ArticuloSlug}", html);
        Assert.DoesNotContain(TestData.BorradorSlug, html);
        Assert.Contains($"<link rel=\"canonical\" href=\"{SiteFactory.BaseUrl}{AuthorPath}\" />", html);
        Assert.Contains("\"ProfilePage\"", html);
        Assert.DoesNotContain("noindex", html);
    }

    [Theory]
    [InlineData("/autores/no-existe")]
    [InlineData(AuthorPath + "?page=99")]
    public async Task Lo_que_no_existe_responde_404(string path)
    {
        using var http = factory.CreatePublicClient();
        Assert.Equal(HttpStatusCode.NotFound, (await http.GetAsync(path)).StatusCode);
    }

    [Fact]
    public async Task El_articulo_enlaza_con_su_autor()
    {
        using var http = factory.CreatePublicClient();
        var html = await http.GetStringAsync($"/articulos/{TestData.ArticuloSlug}");
        Assert.Contains($"href=\"{AuthorPath}\"", html);
        Assert.Contains($"{SiteFactory.BaseUrl}{AuthorPath}", html);
    }

    [Fact]
    public async Task El_sitemap_solo_incluye_autores_con_articulos_publicados()
    {
        using var http = factory.CreatePublicClient();
        var xml = await http.GetStringAsync("/sitemaps/paginas.xml");
        Assert.Contains($"<loc>{SiteFactory.BaseUrl}{AuthorPath}</loc>", xml);
        Assert.DoesNotContain("kely-pantoja", xml);
    }

    [Fact]
    public async Task Cambiar_la_direccion_de_un_autor_redirige_la_anterior()
    {
        var id = Guid.NewGuid().ToString("N")[..8];
        var author = await SaveAsync(null, new AuthorProfile($"Ana {id}", null, Bio: "Biografía."));
        try
        {
            await SaveAsync(author.Id, new AuthorProfile(author.Name, $"nueva-{id}", Bio: "Biografía."));

            using var http = factory.CreatePublicClient(followRedirects: false);
            using var old = await http.GetAsync($"/autores/ana-{id}");
            Assert.Equal(HttpStatusCode.MovedPermanently, old.StatusCode);
            Assert.Equal($"/autores/nueva-{id}", old.Headers.Location?.OriginalString);
            // Sin artículos: existe, pero no se ofrece a Google.
            Assert.Contains("noindex", await http.GetStringAsync($"/autores/nueva-{id}"));
        }
        finally
        {
            await DeleteAsync(author.Id!);
        }
    }

    [Fact]
    public async Task El_formulario_ofrece_los_autores_activos_y_exige_uno()
    {
        var editor = await AdminClient.AddUserAsync(factory, AdminRole.Editor);
        var form = await factory.OpenAsync<ArticleForm>(editor);
        Assert.Equal("Redacción de pruebas", form.Html().QuerySelector($"#authorId option[value='{TestData.AutorId}']")!.TextContent);

        form.Js.Module.Results["readBody"] = """[{"type":"paragraph","text":"Texto."}]""";
        await form.ChangeAsync("title", "Artículo sin autor");
        await form.ChangeAsync("summary", "Resumen suficientemente largo para la prueba.");
        await form.ClickAsync("saveTop");

        Assert.Equal("Elige quién firma el artículo.", form.Text("#authorId-error"));
        Assert.Equal("authorId-error", form.Html().QuerySelector("#authorId")!.GetAttribute("aria-describedby"));
        Assert.False(await ArticleExistsAsync("articulo-sin-autor"));
    }

    private Task<bool> ArticleExistsAsync(string slug) =>
        factory.Services.GetRequiredService<MongoDbContext>().Articles.Find(a => a.Slug == slug).AnyAsync();

    [Fact]
    public async Task La_migracion_enlaza_cada_firma_con_un_autor_y_se_puede_repetir()
    {
        var context = new MongoDbContext(Options.Create(new MongoDbSettings
        {
            ConnectionString = await MongoServer.GetConnectionStringAsync(),
            DatabaseName = $"autores_{Guid.NewGuid():N}"[..30]
        }));
        try
        {
            await MongoDbIndexer.EnsureIndexesAsync(context);
            var raw = context.Database.GetCollection<BsonDocument>("articles");
            var updated = new DateTime(2025, 1, 1, 0, 0, 0, DateTimeKind.Utc);
            BsonDocument Legacy(string slug, string author, int days, string? bio, string? social = null) => new()
            {
                { "Title", slug }, { "Slug", slug }, { "Author", author }, { "AuthorRole", "Redactora" },
                { "AuthorBio", bio is null ? BsonNull.Value : bio }, { "AuthorSocialUrl", social is null ? BsonNull.Value : social },
                { "UpdatedAt", updated.AddDays(days) }
            };
            await raw.InsertManyAsync(
            [
                Legacy("a", "Ana Pérez", 0, "Biografía antigua", "javascript:alert(1)"), Legacy("b", " ana pérez ", 5, "Biografía nueva"),
                Legacy("c", "Kely Pantoja", 1, "Copia", "https://x.com/kely"), Legacy("d", "", 2, null)
            ]);

            await AuthorsSetup.EnsureAsync(context, NullLogger.Instance);

            var authors = await context.Authors.Find(_ => true).ToListAsync();
            Assert.Equal(3, authors.Count); // los dos de la automatización y Ana
            var ana = authors.Single(a => a.Slug == "ana-perez");
            Assert.Equal("Biografía nueva", ana.Bio);
            Assert.Empty(ana.ProfileUrls); // el enlace no seguro se descarta
            var kely = authors.Single(a => a.Id == EditorialAuthors.KelyPantoja.Id);
            Assert.Equal(EditorialAuthors.KelyPantoja.Bio, kely.Bio);
            Assert.Equal(["https://x.com/kely"], kely.ProfileUrls);

            var articles = await context.Articles.Find(_ => true).ToListAsync();
            Assert.Equal(ana.Id, articles.Single(a => a.Slug == "a").AuthorId);
            Assert.Equal(ana.Id, articles.Single(a => a.Slug == "b").AuthorId);
            Assert.Equal(kely.Id, articles.Single(a => a.Slug == "c").AuthorId);
            Assert.Null(articles.Single(a => a.Slug == "d").AuthorId);
            Assert.Equal(updated, articles.Single(a => a.Slug == "a").UpdatedAt);
            Assert.Equal("Biografía antigua", (await raw.Find(new BsonDocument("Slug", "a")).SingleAsync())["AuthorBio"].AsString);

            // Renombrado en el panel, un artículo de la versión anterior se enlaza sin duplicar ni deshacer el cambio.
            kely.Update(new AuthorProfile("Kely Pantoja", "kely", Bio: "Editada"), DateTime.UtcNow);
            await context.Authors.ReplaceOneAsync(a => a.Id == kely.Id, kely);
            await raw.InsertOneAsync(Legacy("e", "Kely Pantoja", 9, "Copia"));
            await AuthorsSetup.EnsureAsync(context, NullLogger.Instance);

            Assert.Equal(3, await context.Authors.CountDocumentsAsync(_ => true));
            Assert.Equal("Editada", (await context.Authors.Find(a => a.Id == kely.Id).SingleAsync()).Bio);
            Assert.Equal(kely.Id, (await context.Articles.Find(a => a.Slug == "e").SingleAsync()).AuthorId);
        }
        finally
        {
            await context.Database.Client.DropDatabaseAsync(context.Database.DatabaseNamespace.DatabaseName);
        }
    }
}
