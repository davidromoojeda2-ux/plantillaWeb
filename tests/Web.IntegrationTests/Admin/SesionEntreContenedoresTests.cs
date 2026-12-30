using System.Net;
using System.Security.Cryptography;
using AngleSharp.Html.Parser;
using Domain.Entities;
using Hangfire;
using Hangfire.AspNetCore;
using Infrastructure.Persistence;
using Infrastructure.Security;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.Mvc.Testing.Handlers;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using MongoDB.Driver;
using Web.IntegrationTests.Infraestructura;

namespace Web.IntegrationTests.Admin;

/// <summary>
/// Durante un despliegue con <c>start-first</c> atienden dos contenedores a la vez: cada uno tiene que leer la
/// cookie de sesión y los formularios que cifró el otro (ADR-015). Cada fábrica es un contenedor: arranca su
/// propia aplicación, con sus claves en memoria, contra la misma base.
/// </summary>
[Collection(SiteCollection.Name)]
public sealed class SesionEntreContenedoresTests(SiteFactory factory)
{
    private const string Proposito = "pruebas-claves-compartidas";

    [Fact]
    public async Task El_contenedor_nuevo_acepta_el_formulario_del_viejo_y_los_dos_la_sesion()
    {
        var user = await AdminClient.AddUserAsync(factory, AdminRole.Editor);

        await ConOtroContenedorAsync(_ => { }, async nuevo =>
        {
            var cookies = new CookieContainer();
            using var alViejo = Navegador(factory, cookies);
            using var alNuevo = Navegador(nuevo, cookies);

            // El viejo pinta el formulario de acceso y el envío llega al nuevo.
            var token = await TokenAsync(alViejo, "/admin/login");
            var login = await alNuevo.PostAsync("/admin/login", new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["Username"] = user.Username,
                ["Password"] = AdminClient.Password,
                ["__RequestVerificationToken"] = token
            }));

            Assert.Equal(HttpStatusCode.Redirect, login.StatusCode);
            Assert.DoesNotContain("/admin/login", login.Headers.Location?.OriginalString);

            // La cookie que emitió el nuevo vale en los dos.
            Assert.Equal(HttpStatusCode.OK, (await alViejo.GetAsync("/admin")).StatusCode);
            Assert.Equal(HttpStatusCode.OK, (await alNuevo.GetAsync("/admin")).StatusCode);
        });
    }

    // En un mismo equipo, sin configurar nada, ASP.NET Core comparte las claves por una carpeta del usuario y la
    // prueba anterior pasaría igual; en dos contenedores no. Esta comprueba que las claves salen de la base.
    [Fact]
    public async Task Las_claves_estan_en_la_base_y_no_en_el_disco_del_contenedor()
    {
        var cifrado = Protector(factory).Protect("sesión");

        await ConOtroContenedorAsync(_ => { }, conLaMismaBase =>
        {
            Assert.Equal("sesión", Protector(conLaMismaBase).Unprotect(cifrado));
            return Task.CompletedTask;
        });
        Assert.True(await Db.DataProtectionKeys.CountDocumentsAsync(FilterDefinition<DataProtectionKeyDocument>.Empty) > 0);

        // Si las claves salieran del disco del equipo, otro contenedor con otra base también las leería.
        var otraBase = $"claves_{Guid.NewGuid():N}"[..20];
        try
        {
            await ConOtroContenedorAsync(
                builder => builder.ConfigureAppConfiguration((_, configuration) =>
                    configuration.AddInMemoryCollection(new Dictionary<string, string?> { ["MongoDB:DatabaseName"] = otraBase })),
                conOtraBase =>
                {
                    Assert.ThrowsAny<CryptographicException>(() => Protector(conOtraBase).Unprotect(cifrado));
                    return Task.CompletedTask;
                });
        }
        finally
        {
            await Db.Database.Client.DropDatabaseAsync(otraBase);
        }
    }

    private MongoDbContext Db => factory.Services.GetRequiredService<MongoDbContext>();

    /// <summary>
    /// Arranca otro contenedor contra la configuración de la fábrica compartida y lo cierra al terminar. Hangfire
    /// guarda en un estático el registro del último contenedor que arrancó: al cerrar este, se devuelve al de la
    /// fábrica compartida, o la siguiente pantalla que use Hangfire fallaría con un registro ya liberado.
    /// </summary>
    private async Task ConOtroContenedorAsync(Action<IWebHostBuilder> configurar, Func<WebApplicationFactory<Program>, Task> prueba)
    {
        var contenedor = factory.WithWebHostBuilder(configurar);
        try
        {
            await prueba(contenedor);
        }
        finally
        {
            await contenedor.DisposeAsync();
            GlobalConfiguration.Configuration.UseLogProvider(
                new AspNetCoreLogProvider(factory.Services.GetRequiredService<ILoggerFactory>()));
        }
    }

    private static IDataProtector Protector(WebApplicationFactory<Program> contenedor) =>
        contenedor.Services.GetRequiredService<IDataProtectionProvider>().CreateProtector(Proposito);

    /// <summary>Un navegador que habla con un contenedor y guarda las cookies en el mismo bote que el otro.</summary>
    private static HttpClient Navegador(WebApplicationFactory<Program> contenedor, CookieContainer cookies) =>
        contenedor.CreateDefaultClient(new Uri(SiteFactory.BaseUrl), new CookieContainerHandler(cookies));

    private static async Task<string> TokenAsync(HttpClient http, string pagina)
    {
        using var html = new HtmlParser().ParseDocument(await http.GetStringAsync(pagina));
        return html.QuerySelector("input[name='__RequestVerificationToken']")!.GetAttribute("value")!;
    }
}
