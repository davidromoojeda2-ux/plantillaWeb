using System.Net;
using Microsoft.AspNetCore.Hosting;
using Web.IntegrationTests.Infraestructura;

namespace Web.IntegrationTests;

/// <summary>Catálogo de componentes en <c>/dev/componentes</c> (ADR-005): solo en desarrollo.</summary>
[Collection(SiteCollection.Name)]
public sealed class ComponentCatalogTests(SiteFactory factory)
{
    [Fact]
    public async Task No_existe_fuera_de_desarrollo()
    {
        using var client = factory.CreatePublicClient();

        using var respuesta = await client.GetAsync("/dev/componentes");

        Assert.Equal(HttpStatusCode.NotFound, respuesta.StatusCode);
    }

    [Fact]
    public async Task En_desarrollo_pinta_los_componentes_sin_indexar()
    {
        // La fábrica padre libera la derivada al terminar la colección. Liberarla aquí dispara un fallo ya
        // existente de CmsChangeBus.DisposeAsync (cancela un CancellationTokenSource ya liberado).
        var desarrollo = factory.WithWebHostBuilder(builder => builder.UseEnvironment("Development"));
        using var client = desarrollo.CreateClient(new() { BaseAddress = new Uri(SiteFactory.BaseUrl) });

        using var respuesta = await client.GetAsync("/dev/componentes");
        var html = await respuesta.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, respuesta.StatusCode);
        Assert.Contains("<meta name=\"robots\" content=\"noindex, nofollow\" />", html);
        foreach (var seccion in new[] { "tarjetas", "anuncios", "busqueda", "vacio", "paginacion", "bloques", "compartir", "autor", "comentarios" })
            Assert.Contains($"id=\"{seccion}\"", html);
    }
}
