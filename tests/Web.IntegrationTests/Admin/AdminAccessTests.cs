using System.Net;
using Application.Articles;
using Application.Common;
using Application.DTOs;
using Application.Exceptions;
using Application.Security;
using Application.Services;
using Application.Users;
using Domain.Common;
using Domain.Content;
using Domain.Entities;
using Infrastructure.Persistence;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.Testing.Handlers;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using MongoDB.Bson;
using MongoDB.Driver;
using paginaWeb.Components.Admin.Articles;
using paginaWeb.Security;
using Web.IntegrationTests.Infraestructura;

namespace Web.IntegrationTests.Admin;

/// <summary>Sesión, roles y auditoría del panel (cambio <c>fase-7-usuarios-y-permisos</c>).</summary>
[Collection(SiteCollection.Name)]
public class AdminAccessTests(SiteFactory factory)
{
    private const string AnyArticle = "a00000000000000000000004";
    private const string Denied = "/admin/acceso-denegado";

    private MongoDbContext Db => factory.Services.GetRequiredService<MongoDbContext>();

    [Theory]
    [InlineData(AdminRole.Administrador, "/admin/usuarios", true)]
    [InlineData(AdminRole.Administrador, "/admin/auditoria", true)]
    [InlineData(AdminRole.Administrador, "/admin/claves-api", true)]
    [InlineData(AdminRole.Administrador, "/admin/publicidad", true)]
    [InlineData(AdminRole.Administrador, "/admin/automatizacion/configuracion", true)]
    [InlineData(AdminRole.Administrador, "/admin/trabajos", true)]
    [InlineData(AdminRole.Editor, "/admin/usuarios", false)]
    [InlineData(AdminRole.Editor, "/admin/claves-api", false)]
    [InlineData(AdminRole.Editor, "/admin/publicidad", false)]
    [InlineData(AdminRole.Editor, "/admin/automatizacion", true)]
    [InlineData(AdminRole.Editor, "/admin/automatizacion/historial", true)]
    [InlineData(AdminRole.Autor, "/admin/automatizacion/historial", false)]
    [InlineData(AdminRole.Editor, "/admin/automatizacion/configuracion", false)]
    [InlineData(AdminRole.Editor, "/admin/redirecciones", true)]
    [InlineData(AdminRole.Editor, "/admin/seo", true)]
    [InlineData(AdminRole.Autor, "/admin/seo", false)]
    [InlineData(AdminRole.Revisor, "/admin/seo", false)]
    [InlineData(AdminRole.Editor, "/admin/autores", true)]
    [InlineData(AdminRole.Autor, "/admin/autores", false)]
    [InlineData(AdminRole.Revisor, "/admin/autores", false)]
    [InlineData(AdminRole.Editor, "/admin/secciones", true)]
    [InlineData(AdminRole.Editor, "/admin/secciones/nueva", true)]
    [InlineData(AdminRole.Autor, "/admin/secciones/nueva", false)]
    [InlineData(AdminRole.Revisor, "/admin/secciones/nueva", false)]
    [InlineData(AdminRole.Editor, "/admin/categorias", true)]
    [InlineData(AdminRole.Editor, "/admin/imagenes", true)]
    [InlineData(AdminRole.Editor, "/admin/documentos", true)]
    [InlineData(AdminRole.Autor, "/admin/imagenes", false)]
    [InlineData(AdminRole.Revisor, "/admin/documentos", false)]
    [InlineData(AdminRole.Autor, "/admin", true)]
    [InlineData(AdminRole.Autor, "/admin/articulos", true)]
    [InlineData(AdminRole.Autor, "/admin/articulos/nuevo", true)]
    [InlineData(AdminRole.Autor, "/admin/articulos/editar/" + AnyArticle, false)]
    [InlineData(AdminRole.Autor, "/admin/comentarios", false)]
    [InlineData(AdminRole.Autor, "/admin/redirecciones", false)]
    [InlineData(AdminRole.Revisor, "/admin/comentarios", true)]
    [InlineData(AdminRole.Revisor, "/admin/articulos/nuevo", false)]
    [InlineData(AdminRole.Revisor, "/admin/categorias", false)]
    public async Task Cada_rol_abre_solo_sus_pantallas(AdminRole role, string path, bool allowed)
    {
        using var http = await AdminClient.SignInAsync(factory, role);

        using var response = await http.GetAsync(path);

        if (allowed)
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        else
            Assert.Equal(Denied, response.Headers.Location?.OriginalString);
    }

    [Fact]
    public async Task El_formulario_de_una_pagina_se_abre_con_su_direccion_de_siempre_y_da_404_si_no_existe()
    {
        var page = await Db.Pages.Find(p => p.Slug == FixedPages.Contacto).SingleAsync();
        using var editor = await AdminClient.SignInAsync(factory, AdminRole.Editor);
        using var author = await AdminClient.SignInAsync(factory, AdminRole.Autor);

        using var opened = await editor.GetAsync($"/admin/secciones/editar/{page.Id}");
        using var missing = await editor.GetAsync("/admin/secciones/editar/no-existe");
        using var denied = await author.GetAsync($"/admin/secciones/editar/{page.Id}");

        Assert.Equal(HttpStatusCode.OK, opened.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, missing.StatusCode);
        Assert.Equal(Denied, denied.Headers.Location?.OriginalString);
        Assert.Contains("Editar página", WebUtility.HtmlDecode(await opened.Content.ReadAsStringAsync()));
    }

    [Fact]
    public async Task El_panel_de_trabajos_se_cierra_a_quien_no_configura_la_automatizacion()
    {
        using var http = await AdminClient.SignInAsync(factory, AdminRole.Editor);
        Assert.NotEqual(HttpStatusCode.OK, (await http.GetAsync("/admin/trabajos")).StatusCode);
    }

    [Fact]
    public async Task El_menu_solo_enlaza_lo_que_el_rol_puede_abrir()
    {
        using var http = await AdminClient.SignInAsync(factory, AdminRole.Autor);

        var html = await http.GetStringAsync("/admin");

        Assert.DoesNotContain("/admin/usuarios", html);
        Assert.DoesNotContain("/admin/comentarios", html);
        Assert.DoesNotContain("/admin/categorias", html);
        Assert.Contains("Autor · Mi cuenta", html);
    }

    [Fact]
    public async Task Con_contrasena_temporal_solo_se_puede_cambiar()
    {
        var user = await AdminClient.AddUserAsync(factory, AdminRole.Editor, temporaryPassword: true);
        using var http = await AdminClient.SignInAsync(factory, user);
        using var other = await AdminClient.SignInAsync(factory, user);
        Assert.Equal("/admin/mi-cuenta", (await http.GetAsync("/admin/articulos")).Headers.Location?.OriginalString);

        const string next = "otra clave muy larga";
        using var changed = await http.PostFormAsync("/admin/mi-cuenta", "/admin/mi-cuenta",
            ("CurrentPassword", AdminClient.Password), ("NewPassword", next), ("RepeatPassword", next));

        Assert.Equal(HttpStatusCode.Redirect, changed.StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await http.GetAsync("/admin/articulos")).StatusCode);
        // La otra sesión abierta se cierra.
        Assert.Contains("/admin/login", (await other.GetAsync("/admin/mi-cuenta")).Headers.Location?.OriginalString);
    }

    [Fact]
    public async Task Desactivar_la_cuenta_cierra_su_sesion()
    {
        var user = await AdminClient.AddUserAsync(factory, AdminRole.Editor);
        using var http = await AdminClient.SignInAsync(factory, user);
        Assert.Equal(HttpStatusCode.OK, (await http.GetAsync("/admin")).StatusCode);

        user.CambiarEstado(false);
        await Db.Users.ReplaceOneAsync(u => u.Id == user.Id, user);

        Assert.Contains("/admin/login", (await http.GetAsync("/admin")).Headers.Location?.OriginalString);
    }

    [Fact]
    public async Task Salir_invalida_las_copias_de_la_cookie_y_las_demas_sesiones()
    {
        var user = await AdminClient.AddUserAsync(factory, AdminRole.Editor);
        var site = new Uri(SiteFactory.BaseUrl);
        var jar = new CookieContainer();
        using var http = factory.CreateDefaultClient(site, new CookieContainerHandler(jar));
        await http.PostFormAsync("/admin/login", "/admin/login", ("Username", user.Username), ("Password", AdminClient.Password));
        using var other = await AdminClient.SignInAsync(factory, user);

        // Quien copia la cookie entra sin contraseña mientras la sesión siga abierta.
        using var copy = factory.CreateDefaultClient(site);
        copy.DefaultRequestHeaders.Add("Cookie", jar.GetCookieHeader(site));
        Assert.Equal(HttpStatusCode.OK, (await copy.GetAsync("/admin")).StatusCode);

        using var loggedOut = await http.PostFormAsync("/admin", "/admin/logout");

        Assert.Contains("/admin/login", loggedOut.Headers.Location?.OriginalString);
        Assert.Contains("/admin/login", (await copy.GetAsync("/admin")).Headers.Location?.OriginalString);
        Assert.Contains("/admin/login", (await other.GetAsync("/admin")).Headers.Location?.OriginalString);
        Assert.Equal(1, await Db.AuditLog.CountDocumentsAsync(e => e.TargetId == user.Id && e.Action == AuditAction.SignedOut));

        // La página de acceso borra el caso sin guardar (Scripts/acceso), y solo después de salir: no al caducar la sesión.
        var afterSignOut = await http.GetStringAsync("/admin/login");
        Assert.Contains("data-signed-out=\"true\"", afterSignOut);
        Assert.Contains("/js/dist/acceso/main.js", afterSignOut);
        Assert.Contains("data-signed-out=\"false\"", await http.GetStringAsync("/admin/login"));

        // Pulsar «Salir» con la sesión ya cerrada también cuenta, y al volver a entrar no se sale otra vez.
        using var late = await other.GetAsync("/admin/login?ReturnUrl=%2Fadmin%2Flogout");
        var lateHtml = await late.Content.ReadAsStringAsync();
        Assert.Contains("data-signed-out=\"true\"", lateHtml);
        Assert.DoesNotContain("/admin/logout", lateHtml);

        // La cuenta sigue funcionando: basta con volver a entrar.
        using var again = await AdminClient.SignInAsync(factory, user);
        Assert.Equal(HttpStatusCode.OK, (await again.GetAsync("/admin")).StatusCode);
    }

    [Fact]
    public async Task Cinco_intentos_fallidos_bloquean_tambien_la_contrasena_correcta()
    {
        var user = await AdminClient.AddUserAsync(factory, AdminRole.Autor);
        using var http = AdminClient.Create(factory);
        for (var i = 0; i < 5; i++)
            await http.PostFormAsync("/admin/login", "/admin/login", ("Username", user.Username), ("Password", "no es esta"));

        using var response = await http.PostFormAsync("/admin/login", "/admin/login",
            ("Username", user.Username), ("Password", AdminClient.Password));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode); // vuelve a pintar el formulario
        Assert.Equal(1, await Db.AuditLog.CountDocumentsAsync(e => e.TargetId == user.Id && e.Action == AuditAction.AccountLocked));
    }

    [Fact]
    public async Task Un_autor_no_puede_borrar_un_articulo_aunque_lance_la_orden_directamente()
    {
        var author = await AdminClient.AddUserAsync(factory, AdminRole.Autor);
        using var scope = factory.Services.CreateScope();
        scope.ServiceProvider.GetRequiredService<IHttpContextAccessor>().HttpContext = new DefaultHttpContext
        {
            User = new AdminSession(author.Id, author.Username, author.DisplayName, author.Role, "sello", false).ToPrincipal()
        };

        var result = await scope.ServiceProvider.GetRequiredService<ICommandHandler<DeleteArticleCommand, Unit>>()
            .HandleAsync(new DeleteArticleCommand(AnyArticle));

        Assert.Equal(ErrorType.Forbidden, result.Error!.Type);
        Assert.True(await Db.Articles.Find(a => a.Id == AnyArticle).AnyAsync());
    }

    [Fact]
    public async Task Un_autor_envia_a_revision_y_un_revisor_lo_aprueba()
    {
        var slug = $"permisos-{Guid.NewGuid():N}";
        var author = await AdminClient.AddUserAsync(factory, AdminRole.Autor);
        using var http = await AdminClient.SignInAsync(factory, author);
        var form = await factory.OpenAsync<ArticleForm>(author);
        form.Js.Module.Results["readBody"] = """[{"type":"paragraph","text":"Texto."}]""";

        // Una autora no ve opciones de publicación: el desplegable solo ofrece borrador y revisión, y publicar directo se rechaza.
        Assert.Equal(["Borrador", "EnRevision"], form.Html().QuerySelectorAll("#status option").Select(o => o.GetAttribute("value")));
        await form.FillAndSaveAsync("Artículo de una prueba de permisos", slug, "Publicado");
        Assert.False(await Db.Articles.Find(a => a.Slug == slug).AnyAsync());
        await form.ChangeAsync("status", "EnRevision");
        await form.ClickAsync("saveTop");
        var article = await Db.Articles.Find(a => a.Slug == slug).SingleAsync();
        Assert.Equal(ArticleStatus.EnRevision, article.Status);
        Assert.Equal(author.Id, article.CreatedById);

        try
        {
            var reviewerUser = await AdminClient.AddUserAsync(factory, AdminRole.Revisor);
            var reviewer = await factory.OpenAsync<ArticleForm>(reviewerUser, new() { ["Id"] = article.Id });
            await reviewer.ChangeAsync("decisionPublish", "on");
            await reviewer.ClickAsync("approve");
            Assert.Equal("Artículo aprobado y publicado.", reviewer.Text("div[role=status]"));
            Assert.Contains("Ya no puedes editar", reviewer.Html().Body!.TextContent); // quien revisa no abre un artículo publicado

            var actions = await Db.AuditLog.Find(e => e.TargetId == article.Id).Project(e => e.Action).ToListAsync();
            Assert.Equal(
                [AuditAction.ArticleCreated, AuditAction.ArticleSentToReview, AuditAction.ArticleApproved, AuditAction.ArticlePublished],
                actions.Order()); // varias anotaciones caen en el mismo milisegundo

            // Ya publicado, el autor deja de poder editarlo.
            Assert.Equal(Denied, (await http.GetAsync($"/admin/articulos/editar/{article.Id}")).Headers.Location?.OriginalString);
        }
        finally
        {
            await Db.Articles.DeleteOneAsync(a => a.Id == article.Id);
        }
    }

    [Fact]
    public async Task Sin_un_actor_conocido_los_servicios_deniegan_la_escritura()
    {
        using var scope = factory.Services.CreateScope();
        var categories = scope.ServiceProvider.GetRequiredService<ICategoryService>();

        await Assert.ThrowsAsync<PermissionDeniedException>(() =>
            categories.CreateAsync(new CategoryDto { Name = "Anónima", Slug = "anonima" }));
    }

    [Fact]
    public async Task Las_cuentas_anteriores_pasan_a_administrador_y_produccion_exige_contrasena_inicial()
    {
        var context = new MongoDbContext(Microsoft.Extensions.Options.Options.Create(new MongoDbSettings
        {
            ConnectionString = await MongoServer.GetConnectionStringAsync(),
            DatabaseName = $"cuentas_{Guid.NewGuid():N}"
        }));
        var hasher = factory.Services.GetRequiredService<IPasswordHasher>();

        Task EnsureAsync(string? password, bool production) =>
            AdminUsersSetup.EnsureAsync(context, hasher, password, production, NullLogger.Instance);

        await EnsureAsync(null, production: true);
        await EnsureAsync("corta", production: true);
        Assert.Equal(0, await context.Users.CountDocumentsAsync(_ => true));

        await EnsureAsync("contraseña inicial larga", production: true);
        var first = await context.Users.Find(_ => true).SingleAsync();
        Assert.True(first is { Role: AdminRole.Administrador, MustChangePassword: true });

        var legacyId = EntityId.New();
        await context.Database.GetCollection<BsonDocument>(context.Users.CollectionNamespace.CollectionName).InsertOneAsync(new BsonDocument
        {
            ["_id"] = ObjectId.Parse(legacyId), ["Username"] = "antigua", ["Email"] = "antigua@example.com",
            ["PasswordHash"] = "x", ["DisplayName"] = "Antigua", ["IsActive"] = true, ["CreatedAt"] = DateTime.UtcNow
        });
        await EnsureAsync(null, production: true);

        var legacy = await context.Users.Find(u => u.Id == legacyId).SingleAsync();
        Assert.Equal(AdminRole.Administrador, legacy.Role);
        Assert.NotEmpty(legacy.SecurityStamp);
        Assert.Equal(first.SecurityStamp, (await context.Users.Find(u => u.Id == first.Id).SingleAsync()).SecurityStamp);
    }
}
