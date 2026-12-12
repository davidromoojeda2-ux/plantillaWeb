using AngleSharp.Html.Dom;
using AngleSharp.Html.Parser;
using Application.Categories;
using Application.Common;
using Application.DTOs;
using Application.Services;
using Infrastructure.Persistence;
using Microsoft.Extensions.DependencyInjection;
using MongoDB.Driver;
using Web.IntegrationTests.Infraestructura;

namespace Web.IntegrationTests;

/// <summary>Menú «Categorías» de la cabecera, agrupado por objetivo (cambio <c>menu-por-objetivo</c>).</summary>
[Collection(SiteCollection.Name)]
public sealed class CategoryMenuTests(SiteFactory factory)
{
    private static async Task<IHtmlDocument> OpenAsync(HttpClient client) =>
        await new HtmlParser().ParseDocumentAsync(await client.GetStringAsync("/"));

    private static string[] Texts(IHtmlDocument page, string selector) =>
        [.. page.QuerySelectorAll(selector).Select(e => e.TextContent.Trim())];

    [Fact]
    public async Task Cada_categoria_sale_bajo_su_objetivo_con_su_texto_y_sus_subcategorias()
    {
        using var client = factory.CreatePublicClient();

        var page = await OpenAsync(client);

        var list = page.QuerySelector("#nav-categorias ul")!;
        var title = page.GetElementById(list.GetAttribute("aria-labelledby")!)!;
        Assert.Equal(("P", "Instalar y cuidar mis placas"), (title.TagName, title.TextContent));
        var link = list.QuerySelector($"a[href='/categoria/{TestData.CategoriaSlug}']")!;
        Assert.Equal("Energía solar", link.TextContent);
        Assert.Equal(TestData.CategoriaTextoMenu, page.GetElementById(link.GetAttribute("aria-describedby")!)!.TextContent);
        Assert.Equal("Autoconsumo", list.QuerySelector($"ul a[href='/categoria/{TestData.SubcategoriaSlug}']")!.TextContent);
        Assert.Empty(page.QuerySelectorAll(".site-nav :is(h1, h2, h3, h4)"));
    }

    [Fact]
    public async Task La_franja_de_la_calculadora_solo_sale_si_esta_disponible()
    {
        using var without = factory.CreatePublicClient();
        using var with = factory.WithSolarCalculator().CreatePublic();

        Assert.Null((await OpenAsync(without)).QuerySelector("#nav-categorias a[href='/calculadora-solar']"));
        Assert.Equal("Abrir la calculadora",
            (await OpenAsync(with)).QuerySelector("#nav-categorias a[href='/calculadora-solar']")?.TextContent);
    }

    [Fact]
    public async Task Las_categorias_sin_grupo_siguen_en_el_menu()
    {
        using var client = factory.CreatePublicClient();
        using var scope = factory.CreateSystemScope();
        var db = factory.Services.GetRequiredService<MongoDbContext>();
        var save = scope.ServiceProvider.GetRequiredService<ICommandHandler<SaveCategoryCommand, CategoryResponseDto>>();
        var original = await db.Categories.Find(c => c.Id == TestData.CategoriaId).SingleAsync();
        try
        {
            Assert.True((await save.HandleAsync(new SaveCategoryCommand(null,
                new CategoryDto { Name = "Eólica", Description = "Frase de los buscadores", Order = 2 }))).IsSuccess);
            await factory.ClearOutputCacheAsync();
            var mixed = await OpenAsync(client);
            Assert.Equal(["Instalar y cuidar mis placas", "Más temas"], Texts(mixed, ".category-menu__title"));
            Assert.DoesNotContain("Frase de los buscadores", mixed.QuerySelector("#nav-categorias")!.TextContent);

            Assert.True((await save.HandleAsync(new SaveCategoryCommand(TestData.CategoriaId,
                new CategoryDto { Name = original.Name, Slug = original.Slug, Description = original.Description, Order = 1 }))).IsSuccess);
            await factory.ClearOutputCacheAsync();
            var plain = await OpenAsync(client);
            Assert.Empty(Texts(plain, ".category-menu__title"));
            Assert.Equal(["Energía solar", "Eólica"], Texts(plain, ".category-menu__link"));
            Assert.Equal("Categorías", plain.QuerySelector("#nav-categorias ul")!.GetAttribute("aria-label"));
        }
        finally
        {
            await db.Categories.ReplaceOneAsync(c => c.Id == original.Id, original);
            await db.Categories.DeleteOneAsync(c => c.Slug == "eolica");
            scope.ServiceProvider.GetRequiredService<IMenuService>().InvalidateMenu();
            await factory.ClearOutputCacheAsync();
        }
    }
}
