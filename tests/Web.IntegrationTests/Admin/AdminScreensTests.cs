using System.Net;
using System.Net.Http.Json;
using AngleSharp.Html.Dom;
using AngleSharp.Html.Parser;
using Application.Exceptions;
using Application.Services;
using Application.Users;
using Domain.Content;
using Domain.Entities;
using Domain.Exceptions;
using Infrastructure.Persistence;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Routing;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Abstractions;
using Microsoft.AspNetCore.Mvc.Controllers;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.Razor;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using MongoDB.Driver;
using paginaWeb.Areas.Admin.Models;
using paginaWeb.Components.Admin;
using paginaWeb.Security;
using Web.IntegrationTests.Infraestructura;

namespace Web.IntegrationTests.Admin;

/// <summary>
/// Pantallas del panel en Blazor (cambio <c>fase-7-pantallas-blazor</c>), pintadas con los servicios reales y el
/// permiso de cada rol. Se pintan aparte porque no están en el HTML de la petición: llegan por el circuito.
/// </summary>
[Collection(SiteCollection.Name)]
public class AdminScreensTests(SiteFactory factory)
{
    private const string GenericError = "No se pudo completar la acción";

    private MongoDbContext Db => factory.Services.GetRequiredService<MongoDbContext>();

    private async Task<IHtmlDocument> RenderAsync<TScreen>(AdminRole role, Dictionary<string, object?>? parameters = null)
        where TScreen : IComponent
    {
        using var scope = factory.Services.CreateScope();
        var session = new AdminSession("b00000000000000000000001", "ana", "Ana", role, "sello", false);
        scope.ServiceProvider.GetRequiredService<IHttpContextAccessor>().HttpContext =
            new DefaultHttpContext { User = session.ToPrincipal() };
        ((IHostEnvironmentNavigationManager)scope.ServiceProvider.GetRequiredService<NavigationManager>())
            .Initialize($"{SiteFactory.BaseUrl}/", $"{SiteFactory.BaseUrl}/admin");

        await using var renderer = new HtmlRenderer(scope.ServiceProvider, scope.ServiceProvider.GetRequiredService<ILoggerFactory>());
        var html = await renderer.Dispatcher.InvokeAsync(async () =>
            (await renderer.RenderComponentAsync<TScreen>(ParameterView.FromDictionary(parameters ?? []))).ToHtmlString());

        Assert.DoesNotContain(GenericError, html);
        return new HtmlParser().ParseDocument(html);
    }

    private static string[] Buttons(IHtmlDocument page) =>
        [.. page.QuerySelectorAll("button").Select(b => b.GetAttribute("aria-label") ?? b.TextContent.Trim())];

    [Fact]
    public async Task El_inicio_enseña_a_cada_rol_lo_suyo()
    {
        using var admin = await RenderAsync<DashboardHome>(AdminRole.Administrador);
        Assert.Contains("Comentarios pendientes", admin.Body!.TextContent);
        Assert.Contains("Guardar grupos", Buttons(admin));
        Assert.Contains("Guardar redes", Buttons(admin));
        Assert.NotNull(admin.QuerySelector("a[href^='/admin/articulos/editar/']"));

        using var author = await RenderAsync<DashboardHome>(AdminRole.Autor);
        Assert.Contains("Artículos publicados", author.Body!.TextContent);
        Assert.DoesNotContain("Comentarios pendientes", author.Body.TextContent);
        Assert.Empty(Buttons(author));
        Assert.Null(author.QuerySelector("a[href^='/admin/articulos/editar/']")); // los artículos son de otra persona
    }

    [Fact]
    public async Task La_automatizacion_solo_se_pausa_con_permiso_para_configurarla()
    {
        using var admin = await RenderAsync<AutomationHome>(AdminRole.Administrador);
        using var editor = await RenderAsync<AutomationHome>(AdminRole.Editor);

        Assert.Contains("Pausar", Buttons(admin));
        Assert.DoesNotContain("Pausar", Buttons(editor));
        Assert.Contains("Ejecutar ahora", Buttons(editor));
        Assert.Contains("Activas", admin.Body!.TextContent);
    }

    [Fact]
    public async Task La_automatizacion_deshabilitada_no_dice_que_hay_corridas_programadas()
    {
        var settings = new AutomationSettings { Enabled = false };
        await Db.AutomationSettings.InsertOneAsync(settings);
        try
        {
            using var page = await RenderAsync<AutomationHome>(AdminRole.Administrador);
            Assert.Contains("Deshabilitadas", page.Body!.TextContent);
        }
        finally
        {
            await Db.AutomationSettings.DeleteOneAsync(s => s.Id == settings.Id);
        }
    }

    [Fact]
    public async Task La_configuracion_no_enseña_las_claves_ni_se_abre_sin_permiso()
    {
        var original = await Db.AutomationSettings.Find(_ => true).FirstOrDefaultAsync();
        var settings = original ?? new AutomationSettings();
        var (serper, ai) = (settings.SerperApiKey, settings.AiApiKey);
        (settings.SerperApiKey, settings.AiApiKey) = ("secreto-serper", "secreto-ia");
        await Db.AutomationSettings.ReplaceOneAsync(s => s.Id == settings.Id, settings, new ReplaceOptions { IsUpsert = true });
        try
        {
            using var admin = await RenderAsync<AutomationSettingsForm>(AdminRole.Administrador);
            Assert.DoesNotContain("secreto-", admin.DocumentElement.OuterHtml);
            Assert.Equal(2, admin.QuerySelectorAll("input[type=password]").Length);
            Assert.Contains("Hay una clave guardada", admin.Body!.TextContent);
            Assert.Contains("Autoconsumo", admin.Body.TextContent);

            using var editor = await RenderAsync<AutomationSettingsForm>(AdminRole.Editor);
            Assert.Null(editor.QuerySelector("form"));
            Assert.NotNull(editor.QuerySelector("[role=alert]"));
        }
        finally
        {
            (settings.SerperApiKey, settings.AiApiKey) = (serper, ai);
            if (original is null) await Db.AutomationSettings.DeleteOneAsync(s => s.Id == settings.Id);
            else await Db.AutomationSettings.ReplaceOneAsync(s => s.Id == settings.Id, settings);
        }
    }

    [Fact]
    public async Task El_historial_y_el_detalle_enseñan_la_corrida()
    {
        var run = new AutomationRun
        {
            Status = AutomationRunStatus.Completado, StartedAt = DateTime.UtcNow, FinishedAt = DateTime.UtcNow,
            GeneratedArticles = [new GeneratedArticleInfo { ArticleId = "a1", Title = "Artículo de la corrida", Status = "EnRevision" }],
            PendingDecisions = [new AutomationDecision { TopicTitle = "Tema repetido" }],
            SkippedTopics = [new AutomationSkippedTopic { TopicTitle = "Tema de otro país", Reason = "No es de España" }],
            Errors = ["Un fallo de la corrida"]
        };
        await Db.AutomationRuns.InsertOneAsync(run);
        try
        {
            using var history = await RenderAsync<AutomationRunHistory>(AdminRole.Editor);
            Assert.NotNull(history.QuerySelector($"a[href='/admin/automatizacion/detalle/{run.Id}']"));

            using var home = await RenderAsync<AutomationHome>(AdminRole.Editor);
            Assert.Contains("Generar igualmente", Buttons(home));

            using var detail = await RenderAsync<AutomationRunDetail>(AdminRole.Editor, new() { [nameof(AutomationRunDetail.RunId)] = run.Id });
            Assert.All(["Artículo de la corrida", "En revisión", "Tema repetido", "No es de España", "Un fallo de la corrida"],
                text => Assert.Contains(text, detail.Body!.TextContent));
        }
        finally
        {
            await Db.AutomationRuns.DeleteOneAsync(r => r.Id == run.Id);
        }

        foreach (var id in new[] { run.Id, "no-es-un-identificador" })
        {
            using var missing = await RenderAsync<AutomationRunDetail>(AdminRole.Editor, new() { [nameof(AutomationRunDetail.RunId)] = id });
            Assert.Contains("no existe", missing.QuerySelector("[role=alert]")!.TextContent);
        }
    }

    [Fact]
    public async Task Las_listas_enseñan_sus_datos_y_sus_acciones()
    {
        using var categories = await RenderAsync<CategoryTree>(AdminRole.Editor);
        Assert.Contains("Añadir una subcategoría a Energía solar", Buttons(categories));
        Assert.Contains("Eliminar Autoconsumo", Buttons(categories));

        using var articles = await RenderAsync<ArticleList>(AdminRole.Editor);
        Assert.Contains("Borrador", articles.Body!.TextContent);
        Assert.Contains("Publicado", articles.Body.TextContent);

        using var comments = await RenderAsync<CommentModerationList>(AdminRole.Revisor,
            new() { [nameof(CommentModerationList.InitialStatus)] = "inventado" });
        Assert.Equal("Pendientes", comments.QuerySelector("button[aria-pressed=true]")!.TextContent);
    }

    [Fact]
    public async Task Las_paginas_fijas_no_se_pueden_eliminar()
    {
        var contact = await Db.Pages.Find(p => p.Slug == FixedPages.Contacto).SingleAsync();

        using var pages = await RenderAsync<PageList>(AdminRole.Editor);

        Assert.NotNull(pages.QuerySelector($"a[href='/admin/secciones/editar/{contact.Id}']"));
        Assert.DoesNotContain($"Eliminar {contact.Title}", Buttons(pages));
        Assert.Contains(Buttons(pages), b => b.StartsWith("Eliminar "));

        using var scope = factory.CreateSystemScope();
        await Assert.ThrowsAsync<DomainValidationException>(() =>
            scope.ServiceProvider.GetRequiredService<IPageService>().DeleteAsync(contact.Id));
    }

    [Theory]
    [InlineData("/admin", true)]
    [InlineData("/admin/dashboard", true)]
    [InlineData("/admin/articulos", true)]
    [InlineData("/admin/automatizacion/historial", true)]
    [InlineData("/admin/articulos/nuevo", false)]
    [InlineData("/admin/secciones/nueva", false)]
    public async Task Solo_las_pantallas_en_vivo_se_pueden_recargar_solas(string path, bool live)
    {
        using var http = await AdminClient.SignInAsync(factory, AdminRole.Editor);

        using var page = new HtmlParser().ParseDocument(await http.GetStringAsync(path));

        Assert.Equal(live, page.QuerySelector("[data-live-screen]") is not null);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task El_marco_de_una_pantalla_solo_se_marca_en_vivo_si_se_pide(bool live)
    {
        using var scope = factory.Services.CreateScope();
        var http = new DefaultHttpContext { RequestServices = scope.ServiceProvider };
        http.Request.Scheme = "https";
        http.Request.Host = new HostString("localhost");
        var view = scope.ServiceProvider.GetRequiredService<IRazorViewEngine>()
            .GetView(null, "~/Areas/Admin/Views/Pantallas/Pantalla.cshtml", isMainPage: false).View!;
        var model = new AdminScreen(typeof(ScreenMessage), [], null, live);
        var viewData = new ViewDataDictionary<AdminScreen>(new EmptyModelMetadataProvider(), new ModelStateDictionary()) { Model = model };
        await using var output = new StringWriter();
        var context = new ViewContext(
            new ActionContext(http, new Microsoft.AspNetCore.Routing.RouteData(), new ControllerActionDescriptor()), view, viewData,
            new TempDataDictionary(http, scope.ServiceProvider.GetRequiredService<ITempDataProvider>()), output,
            new HtmlHelperOptions());

        await view.RenderAsync(context);

        using var page = new HtmlParser().ParseDocument(output.ToString());
        Assert.Equal(live, page.QuerySelector("[data-live-screen]") is not null);
    }

    [Theory]
    [InlineData(AdminRole.Administrador, true)]
    [InlineData(AdminRole.Editor, false)]
    public async Task El_enlace_a_la_configuracion_depende_del_permiso(AdminRole role, bool visible)
    {
        using var http = await AdminClient.SignInAsync(factory, role);

        using var page = new HtmlParser().ParseDocument(await http.GetStringAsync("/admin/automatizacion"));

        Assert.Equal(visible, page.QuerySelector("main header a[href='/admin/automatizacion/configuracion']") is not null);
    }

    [Fact]
    public async Task La_ventana_de_categorias_del_editor_conserva_la_direccion()
    {
        using var http = await AdminClient.SignInAsync(factory, AdminRole.Editor);
        using var form = new HtmlParser().ParseDocument(await http.GetStringAsync("/admin/articulos/nuevo"));
        http.DefaultRequestHeaders.Add("RequestVerificationToken",
            form.QuerySelector("input[name='__RequestVerificationToken']")!.GetAttribute("value"));
        var category = new Category { Name = "Categoría de la ventana", Slug = "direccion-elegida-a-mano", Order = 1 };
        await Db.Categories.InsertOneAsync(category);
        try
        {
            using var saved = await http.PostAsJsonAsync("/admin/categorias/guardar",
                new { id = category.Id, name = category.Name, order = 9, showInMenu = false, isActive = true });
            Assert.Equal(HttpStatusCode.OK, saved.StatusCode);
            var stored = await Db.Categories.Find(c => c.Id == category.Id).SingleAsync();
            Assert.Equal(("direccion-elegida-a-mano", 9), (stored.Slug, stored.Order));

            using var rejected = await http.PostAsJsonAsync("/admin/categorias/guardar", new { id = category.Id, name = "" });
            Assert.Equal(HttpStatusCode.BadRequest, rejected.StatusCode);

            using var deleted = await http.PostAsync($"/admin/categorias/eliminar-ajax/{category.Id}", null);
            Assert.Equal(HttpStatusCode.OK, deleted.StatusCode);
            Assert.False(await Db.Categories.Find(c => c.Id == category.Id).AnyAsync());
        }
        finally
        {
            await Db.Categories.DeleteOneAsync(c => c.Id == category.Id);
        }
    }
}
