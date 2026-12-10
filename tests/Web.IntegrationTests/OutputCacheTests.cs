using System.Text.RegularExpressions;
using Application.Realtime;
using Microsoft.Extensions.DependencyInjection;
using Web.IntegrationTests.Infraestructura;

namespace Web.IntegrationTests;

/// <summary>Caché de salida del sitio público (cambio <c>fase-3-vistas-publicas</c>).</summary>
[Collection(SiteCollection.Name)]
public sealed partial class OutputCacheTests(SiteFactory factory)
{
    [Theory]
    [InlineData("/")]
    [InlineData("/categoria/" + TestData.CategoriaSlug)]
    [InlineData("/publicaciones")]
    [InlineData("/info/politica-de-cookies")]
    [InlineData("/quienes-somos")]
    [InlineData("/contacto")]
    public async Task La_segunda_visita_sale_de_la_cache(string path)
    {
        await factory.ClearOutputCacheAsync();
        using var client = factory.CreatePublicClient();

        using var primera = await client.GetAsync(path);
        using var segunda = await client.GetAsync(path);

        Assert.False(primera.Headers.Age.HasValue, "La primera visita no debe salir de la caché.");
        Assert.True(segunda.Headers.Age.HasValue, "La segunda visita debe salir de la caché.");
        Assert.Equal(await primera.Content.ReadAsStringAsync(), await segunda.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task Cada_busqueda_tiene_su_propia_respuesta()
    {
        await factory.ClearOutputCacheAsync();
        using var client = factory.CreatePublicClient();

        await client.GetAsync("/publicaciones?q=paneles");
        using var otra = await client.GetAsync("/publicaciones?q=baterias");

        Assert.False(otra.Headers.Age.HasValue);
    }

    [Fact]
    public async Task El_articulo_no_se_cachea_y_suma_lecturas()
    {
        await factory.ResetViewCountsAsync();
        using var client = factory.CreatePublicClient();
        var path = "/articulos/" + TestData.ArticuloSlug;

        using var primera = await client.GetAsync(path);
        using var segunda = await client.GetAsync(path);

        Assert.False(segunda.Headers.Age.HasValue);
        var antes = Lecturas(await primera.Content.ReadAsStringAsync());
        var despues = Lecturas(await segunda.Content.ReadAsStringAsync());
        Assert.Equal(antes + 1, despues);

        await factory.ResetViewCountsAsync();
    }

    [Fact]
    public async Task Un_cambio_de_articulos_vacia_la_portada()
    {
        await factory.ClearOutputCacheAsync();
        using var client = factory.CreatePublicClient();
        await client.GetAsync("/");
        using (var cacheada = await client.GetAsync("/"))
            Assert.True(cacheada.Headers.Age.HasValue);

        factory.Services.GetRequiredService<ICmsChangePublisher>()
            .Publish(CmsModule.Articles, entityId: null, CmsChangeOperation.Updated);

        // El bus agrupa los avisos (250 ms) y los entrega en segundo plano.
        var vaciada = false;
        for (var intento = 0; intento < 40 && !vaciada; intento++)
        {
            await Task.Delay(100);
            using var respuesta = await client.GetAsync("/");
            vaciada = !respuesta.Headers.Age.HasValue;
        }

        Assert.True(vaciada, "La portada debería generarse de nuevo tras un cambio de artículos.");
    }

    private static int Lecturas(string html) =>
        int.Parse(LecturasDelArticulo().Match(html).Groups["n"].Value);

    [GeneratedRegex(@"<span class=""block text-\[11px\] text-slate-400"">(?<n>\d+) lecturas</span>")]
    private static partial Regex LecturasDelArticulo();
}
