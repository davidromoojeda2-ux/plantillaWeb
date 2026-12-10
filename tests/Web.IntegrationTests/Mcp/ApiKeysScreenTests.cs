using System.Net;
using AngleSharp.Html.Parser;
using Infrastructure.Persistence;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using MongoDB.Driver;
using Web.IntegrationTests.Infraestructura;

namespace Web.IntegrationTests.Mcp;

[Collection(SiteCollection.Name)]
public class ApiKeysScreenTests(SiteFactory factory)
{
    private static HttpClient Client(WebApplicationFactory<Program> site) =>
        site.CreateClient(new WebApplicationFactoryClientOptions { BaseAddress = new Uri(SiteFactory.BaseUrl), AllowAutoRedirect = false });

    private static async Task<HttpResponseMessage> PostAsync(HttpClient http, string path, params (string, string)[] fields)
    {
        using var page = new HtmlParser().ParseDocument(await http.GetStringAsync("/admin/claves-api"));
        var token = page.QuerySelector("form[action='/admin/claves-api'] input[name='__RequestVerificationToken']")!.GetAttribute("value")!;
        return await http.PostAsync(path, new FormUrlEncodedContent(
            fields.Append(("__RequestVerificationToken", token)).Select(f => KeyValuePair.Create(f.Item1, f.Item2))));
    }

    [Fact]
    public async Task La_clave_se_muestra_una_vez_y_se_puede_revocar()
    {
        await using var site = AdminSession.SignedIn(factory);
        var http = Client(site);
        var db = factory.Services.GetRequiredService<MongoDbContext>();
        var name = $"Pantalla {Guid.NewGuid():N}";

        var response = await PostAsync(http, "/admin/claves-api", ("Name", name), ("Scopes", "content:read"), ("ExpiresInDays", ""));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.True(response.Headers.CacheControl!.NoStore);
        using var html = new HtmlParser().ParseDocument(await response.Content.ReadAsStringAsync());
        var secret = html.QuerySelector("input[readonly]")!.GetAttribute("value")!;
        Assert.StartsWith("una_", secret);

        var key = await db.ApiKeys.Find(k => k.Name == name).SingleAsync();
        Assert.Equal("admin-pruebas", key.CreatedBy);
        Assert.Null(key.ExpiresAt);
        Assert.DoesNotContain(secret, await http.GetStringAsync("/admin/claves-api"));

        var revoked = await PostAsync(http, $"/admin/claves-api/revocar/{key.Id}");
        Assert.Equal(HttpStatusCode.Redirect, revoked.StatusCode);
        Assert.NotNull((await db.ApiKeys.Find(k => k.Id == key.Id).SingleAsync()).RevokedAt);
    }

    [Fact]
    public async Task Sin_permisos_no_se_crea_y_se_explica_por_que()
    {
        await using var site = AdminSession.SignedIn(factory);

        var response = await PostAsync(Client(site), "/admin/claves-api", ("Name", "Sin permisos"), ("ExpiresInDays", "90"));

        var html = WebUtility.HtmlDecode(await response.Content.ReadAsStringAsync());
        Assert.Contains("Elige al menos un permiso", html);
        Assert.DoesNotContain("readonly", html);
    }
}
