using AngleSharp.Html.Parser;
using Domain.Entities;
using Infrastructure.Persistence;
using Microsoft.Extensions.DependencyInjection;
using MongoDB.Driver;
using Web.IntegrationTests.Infraestructura;

namespace Web.IntegrationTests.Medios;

/// <summary>Biblioteca de imágenes: pantalla actual y persistencia (cambio <c>fase-7-biblioteca-medios</c>).</summary>
[Collection(SiteCollection.Name)]
public class BibliotecaDeImagenesTests(SiteFactory factory)
{
    private MongoDbContext Context => factory.Services.GetRequiredService<MongoDbContext>();

    private static ImageMetadata Image(string name, string? articleId = null) => new()
    {
        OriginalFileName = name,
        Alt = "Texto alternativo escrito por una persona",
        ArticleId = articleId,
        Variants = [new ImageVariant { Width = 400, Key = $"images/2025/03/{Guid.NewGuid():N}-400.webp", PublicUrl = "/uploads/x-400.webp" }]
    };

    [Fact]
    public async Task El_nombre_del_archivo_no_se_mete_en_codigo_javascript_de_la_pantalla()
    {
        const string name = "l'hort\"><img src=x onerror=alert(1)>.jpg";
        var image = Image(name);
        await Context.Images.InsertOneAsync(image);
        try
        {
            using var http = await AdminClient.SignInAsync(factory, AdminRole.Editor);

            var html = await http.GetStringAsync("/admin/imagenes");
            using var page = new HtmlParser().ParseDocument(html);

            var button = page.QuerySelectorAll("[data-delete-image]").Single(b => b.GetAttribute("data-image-id") == image.Id);
            Assert.Equal(name, button.GetAttribute("data-image-name"));
            Assert.Null(button.GetAttribute("onclick"));
            Assert.DoesNotContain("confirmDeleteImage('", html);
            Assert.Empty(page.QuerySelectorAll("img[onerror]"));
        }
        finally
        {
            await Context.Images.DeleteOneAsync(i => i.Id == image.Id);
        }
    }
}
