using System.Net;
using Application.Common;
using Application.Redirects;
using Domain.Entities;
using Infrastructure.Persistence;
using Microsoft.Extensions.DependencyInjection;
using MongoDB.Driver;
using paginaWeb.Components.Admin.Articles;
using Web.IntegrationTests.Infraestructura;

namespace Web.IntegrationTests.Admin;

/// <summary>Redirecciones 301 (cambio <c>fase-7-redirecciones-301</c>).</summary>
[Collection(SiteCollection.Name)]
public class RedirectsTests(SiteFactory factory)
{
    private MongoDbContext Db => factory.Services.GetRequiredService<MongoDbContext>();

    private async Task AddAsync(string from, string to)
    {
        using var scope = factory.CreateSystemScope();
        var result = await scope.ServiceProvider.GetRequiredService<ICommandHandler<CreateRedirectCommand, RedirectDto>>()
            .HandleAsync(new CreateRedirectCommand(from, to));
        Assert.True(result.IsSuccess, result.Error?.Message);
    }

    [Fact]
    public async Task Cambiar_el_slug_de_un_articulo_publicado_conserva_la_direccion_antigua()
    {
        var id = Guid.NewGuid().ToString("N");
        string a = $"dir-a-{id}", b = $"dir-b-{id}", c = $"dir-c-{id}";
        var editor = await AdminClient.AddUserAsync(factory, AdminRole.Editor);
        using var visitor = factory.CreatePublicClient(followRedirects: false);

        var create = await factory.OpenAsync<ArticleForm>(editor);
        create.Js.Module.Results["readBody"] = """[{"type":"paragraph","text":"Texto."}]""";
        await create.FillAndSaveAsync("Artículo que cambia de dirección", a, "Publicado");
        var article = await Db.Articles.Find(x => x.Slug == a).SingleAsync();
        try
        {
            var form = await factory.OpenAsync<ArticleForm>(editor, new() { ["Id"] = article.Id });

            async Task SaveAsync(string slug)
            {
                await form.ChangeAsync("slug", slug);
                await form.ClickAsync("saveTop");
                Assert.Equal("Artículo actualizado y publicado.", form.Text("div[role=status]"));
            }

            await SaveAsync(b);
            await SaveAsync(c);

            using var old = await visitor.GetAsync($"/articulos/{a}?utm_source=x");
            Assert.Equal(HttpStatusCode.MovedPermanently, old.StatusCode);
            Assert.Equal($"/articulos/{c}?utm_source=x", old.Headers.Location?.OriginalString); // sin pasar por b
            Assert.Equal(TimeSpan.FromDays(1), old.Headers.CacheControl?.MaxAge);
            Assert.Equal(HttpStatusCode.OK, (await visitor.GetAsync($"/articulos/{c}")).StatusCode);

            using var head = await visitor.SendAsync(new HttpRequestMessage(HttpMethod.Head, $"/articulos/{b}/"));
            Assert.Equal(HttpStatusCode.MovedPermanently, head.StatusCode);

            // Volver al slug original no deja un bucle.
            await SaveAsync(a);
            Assert.Equal(HttpStatusCode.OK, (await visitor.GetAsync($"/articulos/{a}")).StatusCode);
            Assert.Equal($"/articulos/{a}", (await visitor.GetAsync($"/articulos/{c}")).Headers.Location?.OriginalString);
        }
        finally
        {
            await Db.Articles.DeleteOneAsync(x => x.Id == article.Id);
        }
    }

    [Fact]
    public async Task Cuenta_los_usos_y_codifica_el_destino()
    {
        var from = $"/campaña-{Guid.NewGuid():N}";
        await AddAsync(from, "/categoria/energía");
        using var visitor = factory.CreatePublicClient(followRedirects: false);

        using var response = await visitor.GetAsync(from);

        Assert.Equal("/categoria/energ%C3%ADa", response.Headers.Location?.OriginalString);
        var stored = await Db.Redirects.Find(r => r.FromPath == from).SingleAsync();
        Assert.Equal(1, stored.Hits);
        Assert.NotNull(stored.LastHitAt);
    }

    [Fact]
    public async Task El_contenido_que_existe_manda_sobre_la_redireccion()
    {
        const string path = "/categoria/" + TestData.CategoriaSlug;
        await AddAsync(path, "/contacto");
        await factory.ClearOutputCacheAsync();
        try
        {
            using var visitor = factory.CreatePublicClient(followRedirects: false);
            Assert.Equal(HttpStatusCode.OK, (await visitor.GetAsync(path)).StatusCode);
        }
        finally
        {
            await Db.Redirects.DeleteOneAsync(r => r.FromPath == path);
        }
    }

    [Fact]
    public async Task Sin_redireccion_sigue_siendo_404()
    {
        using var visitor = factory.CreatePublicClient(followRedirects: false);
        Assert.Equal(HttpStatusCode.NotFound, (await visitor.GetAsync("/articulos/no-existe-ni-existio")).StatusCode);
    }
}
