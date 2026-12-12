using System.Net;
using AngleSharp.Html.Parser;
using Application.Common;
using Application.DTOs;
using Application.Pages;
using Domain.Content;
using Domain.Entities;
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
    public async Task El_admin_edita_la_pagina_y_el_cambio_se_publica()
    {
        var context = factory.Services.GetRequiredService<MongoDbContext>();
        var original = await context.Pages.Find(p => p.Slug == FixedPages.Contacto).SingleAsync();
        var parser = new HtmlParser();

        try
        {
            using (var scope = factory.CreateSystemScope())
            {
                var services = scope.ServiceProvider;
                var open = await services.GetRequiredService<IQueryHandler<GetPageForEditQuery, PageForEdit>>()
                    .HandleAsync(new GetPageForEditQuery(original.Id));
                Assert.Equal(FixedPages.Contacto, open.Value.Page.Slug);
                Assert.Equal("/contacto", open.Value.PublicPath);

                var values = new PageDto
                {
                    Title = "Escríbenos", Slug = open.Value.Page.Slug, Subtitle = open.Value.Page.Subtitle,
                    ShowInFooter = open.Value.Page.ShowInFooter, Blocks = open.Value.Page.Blocks
                };
                var saved = await services.GetRequiredService<ICommandHandler<SavePageCommand, PageResponseDto>>()
                    .HandleAsync(new SavePageCommand(original.Id, values, open.Value.Page.UpdatedAt));
                Assert.True(saved.IsSuccess, saved.Error?.Message);
            }

            await factory.ClearOutputCacheAsync();
            var page = parser.ParseDocument(await factory.CreatePublicClient().GetStringAsync("/contacto"));
            Assert.Equal("Escríbenos", page.QuerySelector("h1")?.TextContent.Trim());
            Assert.NotNull(page.QuerySelector(".callout a[href^='mailto:']"));
        }
        finally
        {
            await context.Pages.ReplaceOneAsync(p => p.Id == original.Id, original);
            await factory.ClearOutputCacheAsync();
        }
    }
}
