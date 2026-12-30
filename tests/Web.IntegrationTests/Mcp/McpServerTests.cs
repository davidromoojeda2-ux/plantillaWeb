using System.Net;
using System.Net.Http.Headers;
using System.Text;
using Application.ApiKeys;
using Application.Common;
using Domain.Entities;
using Infrastructure.Persistence;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using ModelContextProtocol;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;
using MongoDB.Driver;
using Web.IntegrationTests.Infraestructura;

namespace Web.IntegrationTests.Mcp;

/// <summary>Servidor MCP de punta a punta, con el cliente oficial (ADR-008).</summary>
[Collection(SiteCollection.Name)]
public class McpServerTests(SiteFactory factory)
{
    private static readonly Uri Endpoint = new(SiteFactory.BaseUrl + "/mcp");

    private static readonly string[] ReadTools =
        ["articles_get", "articles_search", "categories_list", "comments_list", "content_health", "pages_get", "seo_audit_url"];

    private MongoDbContext Db => factory.Services.GetRequiredService<MongoDbContext>();

    private async Task<string> CreateKeyAsync(string name, params string[] scopes)
    {
        using var scope = factory.CreateSystemScope();
        var create = scope.ServiceProvider.GetRequiredService<ICommandHandler<CreateApiKeyCommand, CreatedApiKey>>();
        return (await create.HandleAsync(new CreateApiKeyCommand(name, scopes, null))).Value.Secret;
    }

    private static HttpClient ClientFor(WebApplicationFactory<Program> site, string? secret)
    {
        var http = site.CreateClient(new WebApplicationFactoryClientOptions
        {
            BaseAddress = new Uri(SiteFactory.BaseUrl),
            AllowAutoRedirect = false
        });
        if (secret is not null)
            http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", secret);
        return http;
    }

    private async Task<McpClient> ConnectAsync(string secret) =>
        await McpClient.CreateAsync(new HttpClientTransport(
            new HttpClientTransportOptions { Endpoint = Endpoint, TransportMode = HttpTransportMode.StreamableHttp },
            ClientFor(factory, secret), ownsHttpClient: true));

    private static Task<HttpResponseMessage> PostListAsync(HttpClient http)
    {
        var request = new HttpRequestMessage(HttpMethod.Post, Endpoint)
        {
            Content = new StringContent("""{"jsonrpc":"2.0","id":1,"method":"tools/list"}""", Encoding.UTF8, "application/json")
        };
        request.Headers.Accept.ParseAdd("application/json, text/event-stream");
        return http.SendAsync(request);
    }

    private static string TextOf(CallToolResult result) =>
        string.Concat(result.Content.OfType<TextContentBlock>().Select(c => c.Text));

    private static Dictionary<string, object?> NewDraft(string title) => new()
    {
        ["title"] = title,
        ["summary"] = "Resumen del borrador creado por un agente en las pruebas.",
        ["category"] = TestData.CategoriaSlug,
        ["blocks"] = new object[]
        {
            // «type» al final a propósito: un agente no garantiza el orden de las propiedades.
            new { level = 2, text = "Primer apartado", type = "heading" },
            new { type = "paragraph", text = "Texto con <strong>énfasis</strong><script>alert(1)</script>." }
        }
    };

    [Theory]
    [InlineData(null)]
    [InlineData("una_AAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAA")]
    public async Task Sin_una_clave_valida_responde_401(string? secret)
    {
        using var response = await PostListAsync(ClientFor(factory, secret));

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.Equal("Bearer", response.Headers.WwwAuthenticate.ToString());
    }

    [Fact]
    public async Task Una_clave_revocada_responde_401()
    {
        var name = $"revocada-{Guid.NewGuid():N}";
        var http = ClientFor(factory, await CreateKeyAsync(name, ApiScopes.ContentRead));
        Assert.Equal(HttpStatusCode.OK, (await PostListAsync(http)).StatusCode);

        var id = (await Db.ApiKeys.Find(k => k.Name == name).FirstAsync()).Id;
        using (var scope = factory.CreateSystemScope())
            await scope.ServiceProvider.GetRequiredService<ICommandHandler<RevokeApiKeyCommand, Unit>>().HandleAsync(new RevokeApiKeyCommand(id));

        Assert.Equal(HttpStatusCode.Unauthorized, (await PostListAsync(http)).StatusCode);
    }

    [Fact]
    public async Task Una_clave_no_abre_el_admin_ni_la_sesion_del_admin_abre_mcp()
    {
        var key = await CreateKeyAsync("todo", [.. ApiScopes.All]);
        var admin = await ClientFor(factory, key).GetAsync("/admin/claves-api");
        Assert.Equal(HttpStatusCode.Redirect, admin.StatusCode);

        var http = await AdminClient.SignInAsync(factory, AdminRole.Administrador);
        Assert.Equal(HttpStatusCode.OK, (await http.GetAsync("/admin/claves-api")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await PostListAsync(http)).StatusCode);
    }

    [Fact]
    public async Task Una_clave_de_lectura_solo_ve_y_usa_las_herramientas_de_lectura()
    {
        var name = $"lectura-{Guid.NewGuid():N}";
        await using var client = await ConnectAsync(await CreateKeyAsync(name, ApiScopes.ContentRead));

        Assert.Equal(ReadTools, (await client.ListToolsAsync()).Select(t => t.Name).Order());

        var before = await Db.Articles.CountDocumentsAsync(_ => true);
        await Assert.ThrowsAnyAsync<McpException>(async () =>
            await client.CallToolAsync("articles_create_draft", NewDraft("Un título que no se guarda")));
        Assert.Equal(before, await Db.Articles.CountDocumentsAsync(_ => true));

        var call = await Db.ApiKeyCalls.Find(c => c.KeyName == name).SingleAsync();
        Assert.Equal("articles_create_draft", call.Tool);
        Assert.False(call.Succeeded);
    }

    [Fact]
    public async Task Cada_ambito_da_solo_sus_herramientas()
    {
        await using var write = await ConnectAsync(await CreateKeyAsync("escritura", ApiScopes.ContentWrite));
        Assert.Equal(["articles_create_draft", "articles_update_draft", "media_import_from_url"],
            (await write.ListToolsAsync()).Select(t => t.Name).Order());

        await using var settings = await ConnectAsync(await CreateKeyAsync("ajustes", ApiScopes.SettingsRead));
        Assert.Equal("automation_status", Assert.Single(await settings.ListToolsAsync()).Name);

        await using var run = await ConnectAsync(await CreateKeyAsync("automatización", ApiScopes.AutomationRun));
        Assert.Equal("automation_run", Assert.Single(await run.ListToolsAsync()).Name);
    }

    [Fact]
    public async Task Las_herramientas_de_lectura_devuelven_el_contenido()
    {
        await using var client = await ConnectAsync(await CreateKeyAsync("lectora", ApiScopes.ContentRead, ApiScopes.SettingsRead));

        async Task<string> Call(string tool, Dictionary<string, object?>? args = null)
        {
            var result = await client.CallToolAsync(tool, args);
            Assert.True(result.IsError != true, $"{tool}: {TextOf(result)}");
            return TextOf(result);
        }

        Assert.Contains(TestData.ArticuloSlug, await Call("articles_search", new() { ["text"] = "paneles solares" }));
        Assert.Contains(TestData.BorradorSlug, await Call("articles_search", new() { ["status"] = "Borrador" }));
        Assert.Contains("\"type\":\"heading\"", await Call("articles_get", new() { ["idOrSlug"] = TestData.ArticuloSlug }));
        Assert.Contains("aviso-legal", await Call("pages_get", new() { ["slug"] = "aviso-legal" }));
        Assert.Contains(TestData.SubcategoriaSlug, await Call("categories_list"));
        Assert.Contains("publishedArticles", await Call("content_health"));
        Assert.Contains("isRunning", await Call("automation_status"));
    }

    [Fact]
    public async Task Los_comentarios_llegan_sin_datos_de_quien_los_escribe()
    {
        var text = $"Comentario {Guid.NewGuid():N}";
        await Db.Comments.InsertOneAsync(new Comment
        {
            ArticleId = "a00000000000000000000001", Name = "Nombre Privado", VisitorId = "d00000000000000000000009",
            Content = text, CreatedAt = DateTime.UtcNow
        });
        await using var client = await ConnectAsync(await CreateKeyAsync("comentarios", ApiScopes.ContentRead));

        var result = TextOf(await client.CallToolAsync("comments_list"));

        Assert.Contains(text, result);
        Assert.DoesNotContain("Nombre Privado", result);
        Assert.DoesNotContain("d00000000000000000000009", result);
    }

    [Fact]
    public async Task Un_agente_crea_y_edita_un_borrador_que_sigue_en_revision_y_no_es_publico()
    {
        var name = $"redactora-{Guid.NewGuid():N}";
        var title = $"Borrador de agente {Guid.NewGuid():N}";
        await using var client = await ConnectAsync(await CreateKeyAsync(name, ApiScopes.ContentWrite));

        var created = await client.CallToolAsync("articles_create_draft", NewDraft(title));
        Assert.True(created.IsError != true, TextOf(created));

        var article = await Db.Articles.Find(a => a.Title == title).SingleAsync();
        Assert.Equal(ArticleStatus.EnRevision, article.Status);
        Assert.Equal(ArticleOrigin.Ia, article.Origin);
        Assert.Equal(2, article.Blocks.Count);
        Assert.DoesNotContain("alert(1)", System.Text.Json.JsonSerializer.Serialize(article.SearchText));

        var updated = await client.CallToolAsync("articles_update_draft",
            new Dictionary<string, object?> { ["id"] = article.Id, ["summary"] = "Un resumen nuevo escrito por el agente." });
        Assert.True(updated.IsError != true, TextOf(updated));

        article = await Db.Articles.Find(a => a.Id == article.Id).SingleAsync();
        Assert.Equal("Un resumen nuevo escrito por el agente.", article.Summary);
        Assert.Equal(title, article.Title);
        Assert.Equal(ArticleStatus.EnRevision, article.Status);

        var page = await factory.CreatePublicClient().GetAsync($"/articulos/{article.Slug}");
        Assert.Equal(HttpStatusCode.NotFound, page.StatusCode);

        // La auditoría guarda el objetivo, nunca el contenido.
        var calls = await Db.ApiKeyCalls.Find(c => c.KeyName == name).SortBy(c => c.At).ToListAsync();
        Assert.Equal([null, article.Id], calls.Select(c => c.Target));
        Assert.All(calls, c => Assert.True(c.Succeeded));
    }

    [Fact]
    public async Task Un_articulo_publicado_no_se_puede_editar()
    {
        await using var client = await ConnectAsync(await CreateKeyAsync("redactora", ApiScopes.ContentWrite));

        var result = await client.CallToolAsync("articles_update_draft",
            new Dictionary<string, object?> { ["id"] = "a00000000000000000000001", ["title"] = "Título cambiado" });

        Assert.True(result.IsError);
        Assert.Contains("publicado", TextOf(result));
        Assert.NotEqual("Título cambiado", (await Db.Articles.Find(a => a.Id == "a00000000000000000000001").SingleAsync()).Title);
    }

    [Fact]
    public async Task Un_bloque_desconocido_devuelve_un_error_que_se_entiende()
    {
        await using var client = await ConnectAsync(await CreateKeyAsync("redactora", ApiScopes.ContentWrite));
        var draft = NewDraft("Borrador con un bloque que no existe");
        draft["blocks"] = new object[] { new { type = "video", url = "x" } };

        var result = await client.CallToolAsync("articles_create_draft", draft);

        Assert.True(result.IsError);
        Assert.Contains("argumentos no son válidos", TextOf(result));
    }

    [Fact]
    public async Task El_limite_se_aplica_a_cada_clave()
    {
        await using var site = factory.WithWebHostBuilder(b => b.UseSetting("Mcp:RequestsPerMinute", "2"));
        var first = ClientFor(site, await CreateKeyAsync("límite 1", ApiScopes.ContentRead));
        var second = ClientFor(site, await CreateKeyAsync("límite 2", ApiScopes.ContentRead));

        Assert.Equal(HttpStatusCode.OK, (await PostListAsync(first)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await PostListAsync(first)).StatusCode);
        Assert.Equal(HttpStatusCode.TooManyRequests, (await PostListAsync(first)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await PostListAsync(second)).StatusCode);
    }

    [Fact]
    public async Task Desactivado_no_existe()
    {
        await using var site = factory.WithWebHostBuilder(b => b.UseSetting("Mcp:Enabled", "false"));

        var http = ClientFor(site, await CreateKeyAsync("apagado", ApiScopes.ContentRead));

        // Responde como cualquier ruta inexistente: 404, o 405 al enviar datos a la ruta de páginas por slug.
        using var response = await PostListAsync(http);
        using var unknown = await http.PostAsync("/no-existe", new StringContent("{}"));
        Assert.Equal(unknown.StatusCode, response.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await http.GetAsync("/mcp")).StatusCode);
    }

    [Fact]
    public async Task El_material_de_experiencia_se_guarda_y_solo_lo_lee_quien_puede_escribir()
    {
        var title = $"Borrador con caso {Guid.NewGuid():N}";
        await using var writer = await ConnectAsync(await CreateKeyAsync("con-caso", ApiScopes.ContentRead, ApiScopes.ContentWrite));
        var draft = NewDraft(title);
        draft["experience"] = new
        {
            situation = "Casa en Getafe con 4 kWp", solution = "Se ajustó el inversor", origin = "lector",
            attribution = "Marta, lectora de Getafe", permissionConfirmed = true, caseDate = "2026-06-01"
        };

        var created = await writer.CallToolAsync("articles_create_draft", draft);
        Assert.True(created.IsError != true, TextOf(created));

        var article = await Db.Articles.Find(a => a.Title == title).SingleAsync();
        Assert.Equal(ArticleStatus.EnRevision, article.Status);
        Assert.False(article.Experience!.PermissionConfirmed); // Un agente no puede confirmarlo.
        Assert.DoesNotContain("Getafe", article.SearchText);

        var read = new Dictionary<string, object?> { ["idOrSlug"] = article.Id };
        Assert.DoesNotContain("4 kWp", TextOf(await writer.CallToolAsync("articles_get", read)));
        await Db.Articles.UpdateOneAsync(a => a.Id == article.Id, Builders<Article>.Update.Set("Experience.PermissionConfirmed", true));
        Assert.Contains("4 kWp", TextOf(await writer.CallToolAsync("articles_get", read)));
        await using var reader = await ConnectAsync(await CreateKeyAsync("sin-caso", ApiScopes.ContentRead));
        Assert.DoesNotContain("Getafe", TextOf(await reader.CallToolAsync("articles_get", read)));
    }
}
