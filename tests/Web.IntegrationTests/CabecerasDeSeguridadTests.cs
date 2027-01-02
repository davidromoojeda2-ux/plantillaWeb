using System.Net;
using Application.Common;
using Application.PublicSite;
using Domain.Entities;
using Infrastructure.Security;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Web.IntegrationTests.Infraestructura;

namespace Web.IntegrationTests;

/// <summary>Cabeceras de seguridad en todas las respuestas (cambio <c>cabeceras-seguridad</c>).</summary>
[Collection(SiteCollection.Name)]
public sealed class CabecerasDeSeguridadTests(SiteFactory factory)
{
    private sealed class FailingHome : IQueryHandler<GetHomePageQuery, HomePageData>
    {
        public Task<Result<HomePageData>> HandleAsync(GetHomePageQuery query, CancellationToken ct = default) =>
            throw new InvalidOperationException("MongoDB no responde");
    }

    private static string Header(HttpResponseMessage response, string name) => Assert.Single(response.Headers.GetValues(name));

    private static void AssertSecurityHeaders(HttpResponseMessage response)
    {
        Assert.Equal("nosniff", Header(response, "X-Content-Type-Options"));
        Assert.Equal("strict-origin-when-cross-origin", Header(response, "Referrer-Policy"));
        Assert.Equal("SAMEORIGIN", Header(response, "X-Frame-Options"));
        Assert.EndsWith("frame-ancestors 'self'", Header(response, "Content-Security-Policy"));

        var permissions = Header(response, "Permissions-Policy");
        Assert.Contains("geolocation=(self)", permissions); // «Usar mi ubicación» de la calculadora solar
        Assert.Contains("camera=()", permissions);
        Assert.Contains("microphone=()", permissions);
    }

    [Theory]
    [InlineData("/", HttpStatusCode.OK)]
    [InlineData("/articulos/" + TestData.ArticuloSlug, HttpStatusCode.OK)] // su formulario ya ponía X-Frame-Options
    [InlineData("/js/site.js", HttpStatusCode.OK)]
    [InlineData("/favicon.ico", HttpStatusCode.OK)]
    [InlineData("/ads.txt", HttpStatusCode.OK)]
    [InlineData("/health/live", HttpStatusCode.OK)]
    [InlineData("/no-existe", HttpStatusCode.NotFound)]
    [InlineData("/js/no-existe.js", HttpStatusCode.NotFound)]
    [InlineData("/admin", HttpStatusCode.Redirect)]
    [InlineData("/admin/login", HttpStatusCode.OK)]
    public async Task Todas_las_respuestas_llevan_las_cabeceras(string path, HttpStatusCode status)
    {
        using var client = factory.CreatePublicClient(followRedirects: false);

        using var response = await client.GetAsync(path);

        Assert.Equal(status, response.StatusCode);
        AssertSecurityHeaders(response);
        Assert.False(response.Headers.Contains("Strict-Transport-Security"), "HSTS solo va en producción.");
    }

    [Fact]
    public async Task Una_pagina_de_la_cache_no_repite_las_cabeceras()
    {
        using var client = factory.CreatePublicClient();
        using var first = await client.GetAsync("/");
        using var second = await client.GetAsync("/");

        Assert.True(second.Headers.Age.HasValue, "La segunda visita debe salir de la caché.");
        AssertSecurityHeaders(second);
        Assert.Equal("frame-ancestors 'self'", Header(second, "Content-Security-Policy"));
    }

    [Fact]
    public async Task El_panel_lleva_su_politica_solo_como_informe()
    {
        using var admin = await AdminClient.SignInAsync(factory, AdminRole.Administrador);

        using var page = await admin.GetAsync("/admin/publicidad");
        AssertSecurityHeaders(page);
        Assert.Contains("script-src 'self'", Header(page, "Content-Security-Policy-Report-Only"));
        Assert.DoesNotContain("script-src", Header(page, "Content-Security-Policy"));

        using var site = await admin.GetAsync("/");
        Assert.False(site.Headers.Contains("Content-Security-Policy-Report-Only"));
    }

    [Fact]
    public async Task En_produccion_hay_HSTS_por_HTTPS_tambien_en_errores_y_archivos()
    {
        await using var production = factory.WithWebHostBuilder(builder =>
        {
            builder.UseEnvironment("Production");
            builder.UseSetting(SharedDataProtection.AllowPlainKeysKey, "true");
            // Base propia y vacía: arrancar en producción la marca como tal.
            builder.ConfigureAppConfiguration((_, configuration) => configuration.AddInMemoryCollection(
                new Dictionary<string, string?> { ["MongoDB:DatabaseName"] = "portal_cabeceras_produccion" }));
            builder.ConfigureTestServices(services =>
                services.AddScoped<IQueryHandler<GetHomePageQuery, HomePageData>, FailingHome>());
        });

        using var https = production.CreateClient(new WebApplicationFactoryClientOptions
        {
            BaseAddress = new Uri(SiteFactory.BaseUrl), AllowAutoRedirect = false
        });
        foreach (var (path, status) in new[]
                 {
                     ("/", HttpStatusCode.InternalServerError), ("/js/site.js", HttpStatusCode.OK),
                     ("/no-existe", HttpStatusCode.NotFound), ("/admin", HttpStatusCode.Redirect)
                 })
        {
            using var response = await https.GetAsync(path);
            Assert.Equal(status, response.StatusCode);
            AssertSecurityHeaders(response);
            // Sin includeSubDomains ni preload.
            Assert.Equal("max-age=300", Header(response, "Strict-Transport-Security"));
        }

        using var http = production.CreateClient(new WebApplicationFactoryClientOptions
        {
            BaseAddress = new Uri("http://unautonomo.com"), AllowAutoRedirect = false
        });
        using var plain = await http.GetAsync("/js/site.js");
        Assert.False(plain.Headers.Contains("Strict-Transport-Security"));

        // Como lo recibe detrás de Traefik: HTTP por dentro y HTTPS para el visitante.
        using var proxied = new HttpRequestMessage(HttpMethod.Get, "/js/site.js");
        proxied.Headers.Add("X-Forwarded-Proto", "https");
        using var behindProxy = await http.SendAsync(proxied);
        Assert.Equal("max-age=300", Header(behindProxy, "Strict-Transport-Security"));
    }
}
