using AngleSharp.Html.Parser;
using Domain.Entities;
using Infrastructure.Persistence;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;

namespace Web.IntegrationTests.Infraestructura;

/// <summary>Cuenta de prueba del panel y su navegador, con la sesión real (formulario y cookie).</summary>
internal static class AdminClient
{
    public const string Password = "una clave de pruebas";

    public static HttpClient Create(SiteFactory factory, bool followRedirects = false) => factory.CreateClient(
        new WebApplicationFactoryClientOptions { BaseAddress = new Uri(SiteFactory.BaseUrl), AllowAutoRedirect = followRedirects });

    public static async Task<AdminUser> AddUserAsync(SiteFactory factory, AdminRole role, bool temporaryPassword = false)
    {
        var name = $"p{Guid.NewGuid():N}"[..20];
        var hash = BCrypt.Net.BCrypt.HashPassword(Password, 4);
        var user = AdminUser.Create(name, $"{name}@example.com", "Cuenta de prueba", role, hash, DateTime.UtcNow);
        if (!temporaryPassword) user.CambiarContrasena(hash, temporal: false);
        await factory.Services.GetRequiredService<MongoDbContext>().Users.InsertOneAsync(user);
        return user;
    }

    public static async Task<HttpClient> SignInAsync(SiteFactory factory, AdminRole role, bool followRedirects = false) =>
        await SignInAsync(factory, await AddUserAsync(factory, role), followRedirects);

    public static async Task<HttpClient> SignInAsync(SiteFactory factory, AdminUser user, bool followRedirects = false)
    {
        var http = Create(factory, followRedirects);
        var response = await http.PostFormAsync("/admin/login", "/admin/login",
            ("Username", user.Username), ("Password", Password));
        if (followRedirects)
            Assert.NotEqual("/admin/login", response.RequestMessage?.RequestUri?.AbsolutePath);
        else
            Assert.StartsWith("/admin", response.Headers.Location?.OriginalString);
        return http;
    }

    /// <summary>Envía un formulario con el token antifalsificación de la página indicada.</summary>
    public static async Task<HttpResponseMessage> PostFormAsync(
        this HttpClient http, string tokenPage, string path, params (string Name, string Value)[] fields)
    {
        using var page = new HtmlParser().ParseDocument(await http.GetStringAsync(tokenPage));
        var token = page.QuerySelector("input[name='__RequestVerificationToken']")!.GetAttribute("value")!;
        return await http.PostAsync(path, new FormUrlEncodedContent(
            fields.Append(("__RequestVerificationToken", token)).Select(f => KeyValuePair.Create(f.Item1, f.Item2))));
    }
}
