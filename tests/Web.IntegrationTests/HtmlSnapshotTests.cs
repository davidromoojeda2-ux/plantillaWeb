using Web.IntegrationTests.Infraestructura;

namespace Web.IntegrationTests;

/// <summary>
/// Instantáneas del HTML público. Si una fase cambia el HTML a propósito, revisa el archivo
/// <c>.received.html</c> y, si el cambio es correcto, sustituye con él el <c>.verified.html</c>.
/// </summary>
[Collection(SiteCollection.Name)]
public sealed class HtmlSnapshotTests(SiteFactory factory)
{
    [Theory]
    [InlineData("portada", "/")]
    [InlineData("articulo", "/articulos/" + TestData.ArticuloSlug)]
    [InlineData("autor", "/autores/redaccion-de-pruebas")]
    [InlineData("categoria", "/categoria/" + TestData.CategoriaSlug)]
    [InlineData("publicaciones", "/publicaciones")]
    [InlineData("politica-de-privacidad", "/info/politica-de-privacidad")]
    [InlineData("politica-de-cookies", "/info/politica-de-cookies")]
    [InlineData("quienes-somos", "/quienes-somos")]
    [InlineData("contacto", "/contacto")]
    public async Task El_HTML_publico_no_cambia_sin_revisarlo(string name, string path)
    {
        // Otras pruebas suman lecturas; se devuelven a su valor inicial para que el HTML sea estable.
        await factory.ResetViewCountsAsync();
        using var client = factory.CreatePublicClient();

        var html = await client.GetStringAsync(path);

        await Verify(HtmlNormalizer.Normalize(html), extension: "html")
            .UseDirectory("Instantaneas")
            .UseFileName(name);
    }
}
