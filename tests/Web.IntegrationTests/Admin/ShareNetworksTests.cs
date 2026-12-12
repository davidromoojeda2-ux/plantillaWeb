using Application.Security;
using Application.Services;
using Application.Users;
using Domain.Entities;
using Infrastructure.Persistence;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using MongoDB.Driver;
using paginaWeb.Components.Admin;
using paginaWeb.Security;
using Web.IntegrationTests.Infraestructura;

namespace Web.IntegrationTests.Admin;

/// <summary>
/// Las redes de la barra «Compartir» se eligen en el inicio del panel, ya no en el formulario de artículo
/// (cambio <c>fase-7-formularios-blazor</c>).
/// </summary>
[Collection(SiteCollection.Name)]
public class ShareNetworksTests(SiteFactory factory)
{
    private MongoDbContext Db => factory.Services.GetRequiredService<MongoDbContext>();

    private async Task<FormHarness<ShareNetworksEditor>> OpenAsync(AdminRole role)
    {
        var user = await AdminClient.AddUserAsync(factory, role);
        var scope = factory.Services.CreateScope();
        var accessor = scope.ServiceProvider.GetRequiredService<IHttpContextAccessor>();
        var principal = new AdminSession(user.Id, user.Username, user.DisplayName, user.Role, "sello", false).ToPrincipal();
        return await FormHarness<ShareNetworksEditor>.StartWithAsync(scope.ServiceProvider, before: () => accessor.HttpContext = new DefaultHttpContext { User = principal });
    }

    [Fact]
    public async Task Quien_gestiona_los_ajustes_elige_las_redes_y_se_guarda_en_el_sitio()
    {
        var before = (await Db.SiteSettings.Find(_ => true).FirstAsync()).EnabledShareNetworks.ToList();
        try
        {
            var form = await OpenAsync(AdminRole.Administrador);
            Assert.All(SocialNetworks.Share, network => Assert.NotNull(form.Html().QuerySelector($"#share-{network.Key}")));

            foreach (var network in SocialNetworks.Share) await form.CheckAsync($"share-{network.Key}", network.Key == "whatsapp");
            await form.RaiseAsync("shareNetworksForm", "onsubmit", EventArgs.Empty);
            await form.UntilAsync(() => form.Text("[role=status]").Contains("guardadas"), "el aviso de guardado");

            var stored = (await Db.SiteSettings.Find(_ => true).FirstAsync()).EnabledShareNetworks;
            Assert.Equal(["whatsapp"], stored);
        }
        finally
        {
            // Por el servicio, no por la base: así también se vacía la caché de los ajustes que lee el sitio público.
            using var scope = factory.CreateSystemScope();
            await scope.ServiceProvider.GetRequiredService<ISiteSettingsService>().SaveShareNetworksAsync(before);
        }
    }

    [Fact]
    public async Task Si_no_se_pueden_leer_las_redes_no_se_puede_guardar_y_borrar_las_que_hay()
    {
        var form = await FormHarness<ShareNetworksEditor>.StartAsync(services => services.AddSingleton(
            Stub<ISiteSettingsService>.Of(("GetAsync", _ => throw new TimeoutException("MongoDB no responde.")))));

        await form.UntilAsync(() => form.Has("[role=alert]"), "el aviso de que no cargó");

        Assert.True(form.Html().QuerySelector("#shareNetworksForm button[type=submit]")!.HasAttribute("disabled"));
    }

    [Fact]
    public async Task Un_autor_no_puede_cambiar_las_redes_para_compartir()
    {
        var form = await OpenAsync(AdminRole.Autor);
        await form.RaiseAsync("shareNetworksForm", "onsubmit", EventArgs.Empty);
        await form.UntilAsync(() => form.Has("[role=alert]"), "el aviso de que no tiene permiso");
    }
}
