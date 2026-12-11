using Application.Users;
using Domain.Entities;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using paginaWeb.Security;
using Web.IntegrationTests.Infraestructura;

namespace Web.IntegrationTests.Admin;

/// <summary>Abre un formulario del panel con los servicios y la base de datos reales, como una persona con su sesión.</summary>
internal static class RealForm
{
    /// <summary>
    /// El editor se simula devolviendo el cuerpo con el que se monta. Cada evento se atiende con la sesión de <paramref name="user"/>,
    /// aunque en la misma prueba actúen otras personas con otro formulario.
    /// </summary>
    public static async Task<FormHarness<T>> OpenAsync<T>(
        this SiteFactory factory, AdminUser user, Dictionary<string, object?>? parameters = null) where T : IComponent
    {
        var scope = factory.Services.CreateScope();
        var accessor = scope.ServiceProvider.GetRequiredService<IHttpContextAccessor>();
        var principal = new AdminSession(user.Id, user.Username, user.DisplayName, user.Role, "sello", false).ToPrincipal();
        void SignIn() => accessor.HttpContext = new DefaultHttpContext { User = principal };

        var form = await FormHarness<T>.StartWithAsync(scope.ServiceProvider, parameters, module => module.EchoBody = true, SignIn);
        await form.MountedAsync();
        return form;
    }

    /// <summary>Rellena lo mínimo para guardar un artículo nuevo y lo guarda desde la cabecera.</summary>
    public static async Task FillAndSaveAsync(
        this FormHarness<paginaWeb.Components.Admin.Articles.ArticleForm> form, string title, string slug, string status = "Borrador",
        string summary = "Resumen suficientemente largo para la prueba.")
    {
        await form.ChangeAsync("title", title);
        await form.ChangeAsync("slug", slug);
        await form.ChangeAsync("summary", summary);
        await form.ChangeAsync("authorId", TestData.AutorId);
        await form.ChangeAsync("category", TestData.CategoriaId);
        if (form.Has("select#status")) await form.ChangeAsync("status", status);
        await form.ClickAsync("saveTop");
    }
}
