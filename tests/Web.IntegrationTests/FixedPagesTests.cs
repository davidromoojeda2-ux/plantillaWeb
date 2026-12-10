using System.Net;
using AngleSharp.Html.Dom;
using AngleSharp.Html.Parser;
using Domain.Content;
using Infrastructure.Persistence;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using MongoDB.Driver;
using Web.IntegrationTests.Infraestructura;

namespace Web.IntegrationTests;

/// <summary>«Quiénes somos» y «Contacto» salen de la base de datos y conservan su dirección.</summary>
[Collection(SiteCollection.Name)]
public sealed class FixedPagesTests(SiteFactory factory)
{
    [Theory]
    [InlineData("/info/quienes-somos", "/quienes-somos")]
    [InlineData("/info/contacto", "/contacto")]
    public async Task La_ruta_de_paginas_informativas_redirige_a_la_direccion_fija(string path, string expected)
    {
        using var client = factory.CreatePublicClient(followRedirects: false);

        var response = await client.GetAsync(path);

        Assert.Equal(HttpStatusCode.MovedPermanently, response.StatusCode);
        Assert.Equal(expected, response.Headers.Location?.ToString());
    }

    [Fact]
    public async Task El_sitemap_lista_cada_pagina_fija_una_sola_vez()
    {
        using var client = factory.CreatePublicClient();

        var xml = await client.GetStringAsync("/sitemaps/paginas.xml");

        foreach (var slug in new[] { FixedPages.QuienesSomos, FixedPages.Contacto })
        {
            Assert.Single(xml.Split($"<loc>{SiteFactory.BaseUrl}/{slug}</loc>").Skip(1));
            Assert.DoesNotContain($"/info/{slug}", xml);
        }
        Assert.Contains("/info/politica-de-privacidad", xml);
    }

    [Fact]
    public async Task La_siembra_crea_lo_que_falta_y_respeta_lo_editado()
    {
        var connectionString = factory.Services.GetRequiredService<IConfiguration>()["MongoDB:ConnectionString"]!;
        var context = new MongoDbContext(Options.Create(new MongoDbSettings
        {
            ConnectionString = connectionString,
            DatabaseName = "paginas_fijas_pruebas"
        }));
        await context.Database.Client.DropDatabaseAsync("paginas_fijas_pruebas");

        Assert.Equal(2, await FixedPagesSeed.EnsureAsync(context, "correo@example.com"));

        await context.Pages.UpdateOneAsync(
            p => p.Slug == FixedPages.Contacto,
            Builders<Domain.Entities.InformativePage>.Update.Set(p => p.Title, "Escríbenos"));

        Assert.Equal(0, await FixedPagesSeed.EnsureAsync(context, "otro@example.com"));
        var contacto = await context.Pages.Find(p => p.Slug == FixedPages.Contacto).SingleAsync();
        Assert.Equal("Escríbenos", contacto.Title);
    }

    [Fact]
    public async Task El_admin_edita_la_pagina_pero_no_puede_eliminarla()
    {
        var context = factory.Services.GetRequiredService<MongoDbContext>();
        var original = await context.Pages.Find(p => p.Slug == FixedPages.Contacto).SingleAsync();
        using var client = factory.CreatePublicClient();
        var parser = new HtmlParser();

        async Task<Dictionary<string, string>> FormAsync(string path, string selector)
        {
            var document = parser.ParseDocument(await client.GetStringAsync(path));
            var form = document.QuerySelector(selector);
            Assert.NotNull(form);
            var values = new Dictionary<string, string>();
            foreach (var input in form.QuerySelectorAll("input[name]").OfType<IHtmlInputElement>())
                values.TryAdd(input.Name!, input.Value);
            foreach (var area in form.QuerySelectorAll("textarea[name]").OfType<IHtmlTextAreaElement>())
                values.TryAdd(area.Name!, area.Value);
            return values;
        }

        try
        {
            // Usuario inicial que siembra MongoDbIndexer en una base vacía.
            var login = await FormAsync("/admin/login", "form");
            login["Username"] = "admin";
            login["Password"] = "Admin123!";
            (await client.PostAsync("/admin/login", new FormUrlEncodedContent(login))).EnsureSuccessStatusCode();

            var list = await client.GetStringAsync("/admin/secciones");
            Assert.Contains($"/admin/secciones/editar/{original.Id}", list);
            Assert.DoesNotContain($"/admin/secciones/eliminar/{original.Id}", list);

            var edit = await FormAsync($"/admin/secciones/editar/{original.Id}", "#pageForm");
            Assert.Equal(FixedPages.Contacto, edit["Slug"]);
            edit["Title"] = "Escríbenos";
            (await client.PostAsync($"/admin/secciones/editar/{original.Id}", new FormUrlEncodedContent(edit))).EnsureSuccessStatusCode();

            await factory.ClearOutputCacheAsync();
            var page = parser.ParseDocument(await client.GetStringAsync("/contacto"));
            Assert.Equal("Escríbenos", page.QuerySelector("h1")?.TextContent.Trim());
            Assert.NotNull(page.QuerySelector(".callout a[href^='mailto:']"));

            var delete = new Dictionary<string, string> { ["__RequestVerificationToken"] = edit["__RequestVerificationToken"] };
            var response = await client.PostAsync($"/admin/secciones/eliminar/{original.Id}", new FormUrlEncodedContent(delete));
            Assert.Contains("no se puede eliminar", WebUtility.HtmlDecode(await response.Content.ReadAsStringAsync()));
            Assert.True(await context.Pages.Find(p => p.Id == original.Id).AnyAsync());
        }
        finally
        {
            await context.Pages.ReplaceOneAsync(p => p.Id == original.Id, original);
            await factory.ClearOutputCacheAsync();
        }
    }
}
