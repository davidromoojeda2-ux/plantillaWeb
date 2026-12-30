using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using AngleSharp.Html.Dom;
using AngleSharp.Html.Parser;
using Application.Categories;
using Application.Common;
using Application.DTOs;
using Application.Exceptions;
using Application.Mappers;
using Application.Media;
using Application.Services;
using Application.Users;
using Domain.Content;
using Domain.Entities;
using Domain.Exceptions;
using Domain.ValueObjects;
using Infrastructure.Persistence;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Rendering;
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
using paginaWeb.Components.Admin.Media;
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

    private async Task<IHtmlDocument> RenderAsync<TScreen>(AdminRole role, Dictionary<string, object?>? parameters = null, string path = "/admin")
        where TScreen : IComponent
    {
        await using var scope = factory.Services.CreateAsyncScope();
        var session = new AdminSession("b00000000000000000000001", "ana", "Ana", role, "sello", false);
        scope.ServiceProvider.GetRequiredService<IHttpContextAccessor>().HttpContext =
            new DefaultHttpContext { User = session.ToPrincipal() };
        ((IHostEnvironmentNavigationManager)scope.ServiceProvider.GetRequiredService<NavigationManager>())
            .Initialize($"{SiteFactory.BaseUrl}/", $"{SiteFactory.BaseUrl}{path}");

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
        Assert.Contains("Camino a AdSense", admin.Body.TextContent);
        Assert.Contains("URL en el sitemap", admin.Body.TextContent);
        // Visitas: sin datos de GA4 no hay cifras ni gráfica, solo el estado vacío.
        Assert.NotNull(admin.QuerySelector("#visitas a[href='/admin/publicidad']"));
        Assert.Null(admin.QuerySelector("#visitas svg polyline, #visitas canvas"));
        // Los ajustes del sitio tienen su pantalla.
        Assert.DoesNotContain("Guardar grupos", Buttons(admin));
        Assert.NotNull(admin.QuerySelector("a[href^='/admin/articulos/editar/']"));

        using var settings = await RenderAsync<SiteSettingsScreen>(AdminRole.Administrador);
        Assert.Contains("Guardar grupos", Buttons(settings));
        Assert.Contains("Guardar redes", Buttons(settings));

        using var author = await RenderAsync<DashboardHome>(AdminRole.Autor);
        Assert.Contains("Artículos publicados", author.Body!.TextContent);
        Assert.DoesNotContain("Comentarios pendientes", author.Body.TextContent);
        Assert.DoesNotContain("Camino a AdSense", author.Body.TextContent);
        Assert.DoesNotContain("URL en el sitemap", author.Body.TextContent);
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
            GeneratedArticles =
            [
                new GeneratedArticleInfo
                {
                    ArticleId = "a1", Title = "Artículo de la corrida", Status = "EnRevision",
                    RemovedInternalLinks = ["/articulos/guia-que-no-existe"],
                    LinkPlacementNotes = ["Bloque «Lee también» quitado: hay más de 3."],
                    Warnings = ["Hay un teléfono en el bloque 2."],
                    DataReview = new AutomationDataReview
                    {
                        Completed = true,
                        Findings = [new AutomationDataFinding { Kind = "lugar", Quote = "Guadalajara, Jalisco", Reason = "Es de México." }]
                    }
                },
                new GeneratedArticleInfo { ArticleId = "a2", Title = "Sin dudas", Status = "EnRevision", DataReview = new() { Completed = true } },
                new GeneratedArticleInfo { ArticleId = "a3", Title = "Sin revisar", Status = "EnRevision", DataReview = new() }
            ],
            PendingDecisions = [new AutomationDecision { TopicTitle = "Tema repetido", ValidationWarnings = ["Cifras sin fuente en el bloque 2."] }],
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
            Assert.Contains("Cifras sin fuente en el bloque 2.", home.Body!.TextContent);

            using var detail = await RenderAsync<AutomationRunDetail>(AdminRole.Editor, new() { [nameof(AutomationRunDetail.RunId)] = run.Id });
            Assert.All(["Artículo de la corrida", "En revisión", "Tema repetido", "Cifras sin fuente en el bloque 2.", "No es de España", "Un fallo de la corrida",
                    "Se quitaron 1 enlace(s) a artículos que no existen", "/articulos/guia-que-no-existe",
                    "Bloque «Lee también» quitado: hay más de 3.", "Hay un teléfono en el bloque 2.", "Lugar: «Guadalajara, Jalisco». Es de México.",
                    "La revisión de datos no encontró nada que señalar", "No se pudo hacer la revisión de datos"],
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
        var cookies = await Db.Pages.Find(p => p.Slug == FixedPages.Cookies).SingleAsync();
        Assert.DoesNotContain($"Eliminar {cookies.Title}", Buttons(pages)); // el aviso de cookies la enlaza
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
    public async Task La_pantalla_de_categorias_ensena_y_guarda_el_grupo_y_el_texto_del_menu()
    {
        var category = new Category
        {
            Name = "Categoría con menú", Slug = "categoria-con-menu", Description = "La de los buscadores",
            MenuGroup = CategoryMenuGroup.Ahorro, MenuText = "Frase del menú", ShowInMenu = false
        };
        await Db.Categories.InsertOneAsync(category);
        try
        {
            var user = await AdminClient.AddUserAsync(factory, AdminRole.Editor);
            var scope = factory.Services.CreateScope();
            var accessor = scope.ServiceProvider.GetRequiredService<IHttpContextAccessor>();
            var principal = new AdminSession(user.Id, user.Username, user.DisplayName, user.Role, "sello", false).ToPrincipal();
            var screen = await FormHarness<CategoryTree>.StartWithAsync(scope.ServiceProvider,
                before: () => accessor.HttpContext = new DefaultHttpContext { User = principal });
            await screen.UntilAsync(() => screen.Has($"button[aria-label='Editar {category.Name}']"), "sale la categoría");

            await screen.ClickLabelAsync($"Editar {category.Name}");
            var html = screen.Html();
            Assert.Equal(["", "Instalacion", "Ahorro", "Ubicacion"],
                html.QuerySelectorAll("#categoryMenuGroup option").Select(o => o.GetAttribute("value")));
            Assert.Equal("Ahorro", html.QuerySelector("select#categoryMenuGroup")!.GetAttribute("value"));
            Assert.Equal(("Frase del menú", "70"),
                (html.QuerySelector("#categoryMenuText")!.GetAttribute("value"), html.QuerySelector("#categoryMenuText")!.GetAttribute("maxlength")));

            await screen.ChangeAsync("categoryMenuGroup", "Ubicacion");
            await screen.ChangeAsync("categoryMenuText", "Otra frase");
            await screen.SubmitAsync();

            var stored = await Db.Categories.Find(c => c.Id == category.Id).SingleAsync();
            Assert.Equal((CategoryMenuGroup.Ubicacion, "Otra frase", "La de los buscadores", "categoria-con-menu"),
                (stored.MenuGroup, stored.MenuText, stored.Description, stored.Slug));
        }
        finally
        {
            await Db.Categories.DeleteOneAsync(c => c.Id == category.Id);
        }
    }

    [Fact]
    public async Task Guardar_una_categoria_existente_conserva_su_direccion_y_la_pantalla_la_puede_borrar()
    {
        var category = new Category { Name = "Categoría de la prueba", Slug = "direccion-elegida-a-mano", Order = 1 };
        await Db.Categories.InsertOneAsync(category);
        try
        {
            using var scope = factory.CreateSystemScope();
            var save = scope.ServiceProvider.GetRequiredService<ICommandHandler<SaveCategoryCommand, CategoryResponseDto>>();

            var saved = await save.HandleAsync(new SaveCategoryCommand(category.Id,
                new CategoryDto { Name = category.Name, Order = 9, ShowInMenu = false, IsActive = true }));
            Assert.True(saved.IsSuccess);
            var stored = await Db.Categories.Find(c => c.Id == category.Id).SingleAsync();
            Assert.Equal(("direccion-elegida-a-mano", 9), (stored.Slug, stored.Order));

            var rejected = await save.HandleAsync(new SaveCategoryCommand(category.Id, new CategoryDto { Name = "" }));
            Assert.True(rejected.IsFailure);

            var deleted = await scope.ServiceProvider.GetRequiredService<ICommandHandler<DeleteCategoryCommand, int>>()
                .HandleAsync(new DeleteCategoryCommand(category.Id));
            Assert.True(deleted.IsSuccess);
            Assert.False(await Db.Categories.Find(c => c.Id == category.Id).AnyAsync());
        }
        finally
        {
            await Db.Categories.DeleteOneAsync(c => c.Id == category.Id);
        }
    }

    // ── Biblioteca de medios (cambio fase-7-biblioteca-medios) ──────────────────────────────

    private static ImageMetadata SeedImage(string name, string alt, params string[] tags) => new()
    {
        OriginalFileName = name, Alt = alt, Tags = [.. tags], OriginalWidth = 1600, OriginalHeight = 900,
        Variants = [new ImageVariant { Width = 400, Key = $"images/2025/03/{Guid.NewGuid():N}-400.webp", PublicUrl = "/uploads/x-400.webp", SizeBytes = 20_480 }]
    };

    private static DocumentMetadata SeedDocument(string name, string extension, bool isPublic, long downloads = 0, params string[] tags) => new()
    {
        OriginalFileName = $"{name}{extension}", DisplayName = name, Extension = extension, SizeBytes = 2048, IsPublic = isPublic,
        DownloadCount = downloads, Tags = [.. tags], Storage = "local", Key = $"documents/2025/03/{Guid.NewGuid():N}{extension}"
    };

    private static Article ArticleUsing(string title, ImageMetadata? cover = null, DocumentMetadata? attached = null) => new()
    {
        Id = MongoDB.Bson.ObjectId.GenerateNewId().ToString(), Title = title, Slug = $"medios-{Guid.NewGuid():N}",
        CoverImageUrl = cover is null ? null : $"https://cdn.example.com/{cover.Variants[0].Key}",
        DocumentIds = attached is null ? [] : [attached.Id]
    };

    private static string[] Names(IHtmlDocument page) =>
        [.. page.QuerySelectorAll("input[aria-label^='Seleccionar ']").Select(i => i.GetAttribute("aria-label")!["Seleccionar ".Length..])];

    private static string CardOf(IHtmlDocument page, string name) =>
        page.QuerySelector($"input[aria-label='Seleccionar {name}']")!.Closest("li")!.TextContent;

    [Fact]
    public async Task La_biblioteca_de_imagenes_vacia_invita_a_subir_la_primera()
    {
        await Db.Images.DeleteManyAsync(_ => true);

        using var editor = await RenderAsync<ImageLibrary>(AdminRole.Editor);

        Assert.Contains("Todavía no hay imágenes", editor.Body!.TextContent);
        Assert.NotNull(editor.QuerySelector("input[type=file][multiple][accept='image/*']"));
        Assert.Contains("hasta 10 archivos", editor.Body.TextContent);
    }

    [Fact]
    public async Task La_biblioteca_de_imagenes_enseña_el_uso_las_etiquetas_y_marca_el_texto_alternativo_automatico()
    {
        var good = SeedImage($"tejado-{Guid.NewGuid():N}.jpg", "Paneles solares sobre un tejado de tejas", "paneles", "tejado");
        var automatic = SeedImage($"IMG_{Guid.NewGuid():N}.jpg", "");
        automatic.Alt = Path.GetFileNameWithoutExtension(automatic.OriginalFileName);
        var article = ArticleUsing("Guía de paneles para tu tejado", good);
        await Db.Images.InsertManyAsync([good, automatic]);
        await Db.Articles.InsertOneAsync(article);
        try
        {
            using var page = await RenderAsync<ImageLibrary>(AdminRole.Editor);

            Assert.Contains(good.OriginalFileName, Names(page));
            var goodCard = CardOf(page, good.OriginalFileName);
            Assert.Contains("Guía de paneles para tu tejado", goodCard);
            Assert.Contains("portada", goodCard);
            Assert.Contains("paneles", goodCard);
            Assert.Contains("1600 × 900 px", goodCard);
            Assert.DoesNotContain("Sin texto alternativo", goodCard);

            var automaticCard = CardOf(page, automatic.OriginalFileName);
            Assert.Contains("Sin texto alternativo", automaticCard);
            Assert.Contains("Sin uso", automaticCard);
        }
        finally
        {
            await Db.Images.DeleteManyAsync(i => i.Id == good.Id || i.Id == automatic.Id);
            await Db.Articles.DeleteOneAsync(a => a.Id == article.Id);
        }
    }

    [Fact]
    public async Task Los_filtros_de_la_direccion_se_aplican_a_las_imagenes()
    {
        var tagged = SeedImage($"etiquetada-{Guid.NewGuid():N}.jpg", "Un inversor en la pared", "inversor");
        var pending = SeedImage($"pendiente-{Guid.NewGuid():N}.jpg", "");
        pending.Alt = Path.GetFileNameWithoutExtension(pending.OriginalFileName);
        var used = SeedImage($"usada-{Guid.NewGuid():N}.jpg", "Una batería en el garaje");
        used.Storage = "local";
        var article = ArticleUsing("Baterías en casa", used);
        await Db.Images.InsertManyAsync([tagged, pending, used]);
        await Db.Articles.InsertOneAsync(article);
        try
        {
            async Task<string[]> NamesFor(string query)
            {
                using var page = await RenderAsync<ImageLibrary>(AdminRole.Editor, path: $"/admin/imagenes?{query}");
                return Names(page);
            }

            Assert.Equal([pending.OriginalFileName], await NamesFor("missingAlt=true&search=pendiente-"));
            Assert.Equal([tagged.OriginalFileName], await NamesFor("tag=inversor"));
            Assert.Equal([used.OriginalFileName], await NamesFor("usage=used&search=usada-"));
            Assert.DoesNotContain(used.OriginalFileName, await NamesFor("usage=unused"));
            Assert.Contains(tagged.OriginalFileName, await NamesFor("usage=unused"));
            Assert.Equal([pending.OriginalFileName], await NamesFor("search=PENDIENTE-"));
            Assert.Empty(await NamesFor("storage=local&search=pendiente-"));
            Assert.Equal([used.OriginalFileName], await NamesFor("storage=local&search=usada-"));

            using var none = await RenderAsync<ImageLibrary>(AdminRole.Editor, path: "/admin/imagenes?search=nada-que-encaje-zzz");
            Assert.Contains("Ninguna imagen coincide con los filtros", none.Body!.TextContent);
            Assert.Contains("Limpiar filtros", Buttons(none));

            // Una página fuera de rango no deja la pantalla vacía: cae en la última.
            using var far = await RenderAsync<ImageLibrary>(AdminRole.Editor, path: "/admin/imagenes?page=99");
            Assert.NotEmpty(Names(far));
        }
        finally
        {
            await Db.Images.DeleteManyAsync(i => i.Id == tagged.Id || i.Id == pending.Id || i.Id == used.Id);
            await Db.Articles.DeleteOneAsync(a => a.Id == article.Id);
        }
    }

    [Fact]
    public async Task El_nombre_de_una_imagen_con_codigo_se_enseña_como_texto_y_no_se_ejecuta()
    {
        var image = SeedImage("l'hort\"><img src=x onerror=alert(1)>.jpg", "Un huerto con paneles");
        await Db.Images.InsertOneAsync(image);
        try
        {
            using var page = await RenderAsync<ImageLibrary>(AdminRole.Editor);

            Assert.Contains(image.OriginalFileName, Names(page));
            Assert.Empty(page.QuerySelectorAll("[onerror], [onclick]"));
        }
        finally
        {
            await Db.Images.DeleteOneAsync(i => i.Id == image.Id);
        }
    }

    [Theory]
    [InlineData(AdminRole.Autor)]
    [InlineData(AdminRole.Revisor)]
    public async Task Sin_permiso_las_bibliotecas_no_enseñan_nada(AdminRole role)
    {
        using var images = await RenderAsync<ImageLibrary>(role);
        using var documents = await RenderAsync<DocumentLibrary>(role);

        foreach (var page in new[] { images, documents })
        {
            Assert.NotNull(page.QuerySelector("[role=alert]"));
            Assert.Empty(page.QuerySelectorAll("input[aria-label^='Seleccionar ']"));
            Assert.Empty(page.QuerySelectorAll("table tbody tr"));
        }
    }

    [Fact]
    public async Task La_ficha_de_una_imagen_en_uso_enseña_donde_esta_y_no_ofrece_borrarla()
    {
        var used = SeedImage($"en-uso-{Guid.NewGuid():N}.jpg", "Paneles en una cubierta plana");
        var free = SeedImage($"libre-{Guid.NewGuid():N}.jpg", "Un cargador de coche eléctrico");
        var article = ArticleUsing("Cubiertas planas", used);
        article.EnviarARevision(DateTime.UtcNow);
        await Db.Images.InsertManyAsync([used, free]);
        await Db.Articles.InsertOneAsync(article);
        try
        {
            ImageLibraryItem Item(ImageMetadata image, params MediaUse[] uses) => new(ImageMapper.ToDto(image), uses, false);

            using var inUse = await RenderAsync<ImageDetails>(AdminRole.Editor, new()
            {
                [nameof(ImageDetails.Item)] = Item(used, new MediaUse(MediaOwner.Articulo, article.Id, article.Title, "Publicado", MediaPlace.Portada))
            });
            Assert.NotNull(inUse.QuerySelector($"a[href='/admin/articulos/editar/{article.Id}']"));
            Assert.Contains("En revisión", inUse.Body!.TextContent);
            Assert.DoesNotContain("Borrar imagen", Buttons(inUse));
            Assert.Contains("No se puede borrar mientras se use", inUse.Body!.TextContent);

            using var unused = await RenderAsync<ImageDetails>(AdminRole.Editor, new() { [nameof(ImageDetails.Item)] = Item(free) });
            Assert.Contains("Borrar imagen", Buttons(unused));
            Assert.Contains("No se usa en ningún artículo", unused.Body!.TextContent);
        }
        finally
        {
            await Db.Images.DeleteManyAsync(i => i.Id == used.Id || i.Id == free.Id);
            await Db.Articles.DeleteOneAsync(a => a.Id == article.Id);
        }
    }

    [Fact]
    public async Task La_ficha_enseña_como_pendiente_un_texto_alternativo_que_es_el_nombre_del_archivo()
    {
        var automatic = SeedImage($"foto-{Guid.NewGuid():N}.jpg", "");
        automatic.Alt = Path.GetFileNameWithoutExtension(automatic.OriginalFileName);
        var written = SeedImage($"escrito-{Guid.NewGuid():N}.jpg", "Un inversor híbrido colgado en el garaje");
        var renamed = SeedImage($"placas-{Guid.NewGuid():N}.jpg", "IMG_2034");
        renamed.Variants[0].Key = "images/2025/03/img_2034-ab12cd34-400.webp"; // se subió como IMG_2034.jpg
        await Db.Images.InsertManyAsync([automatic, written, renamed]);
        try
        {
            using var old = await RenderAsync<ImageDetails>(AdminRole.Editor, new()
            {
                [nameof(ImageDetails.Item)] = new ImageLibraryItem(ImageMapper.ToDto(renamed), [], true)
            });
            Assert.NotNull(old.QuerySelector("#imageAltPending"));

            using var pending = await RenderAsync<ImageDetails>(AdminRole.Editor, new()
            {
                [nameof(ImageDetails.Item)] = new ImageLibraryItem(ImageMapper.ToDto(automatic), [], true)
            });
            Assert.Contains("Pendiente", pending.QuerySelector("#imageAltPending")!.TextContent);
            Assert.Equal(string.Empty, ((AngleSharp.Html.Dom.IHtmlTextAreaElement)pending.QuerySelector("#imageAlt")!).Value);

            using var fine = await RenderAsync<ImageDetails>(AdminRole.Editor, new()
            {
                [nameof(ImageDetails.Item)] = new ImageLibraryItem(ImageMapper.ToDto(written), [], false)
            });
            Assert.Null(fine.QuerySelector("#imageAltPending"));
            Assert.Equal(written.Alt, ((AngleSharp.Html.Dom.IHtmlTextAreaElement)fine.QuerySelector("#imageAlt")!).Value);
            Assert.NotNull(fine.QuerySelector("[role=slider][aria-valuetext]"));
        }
        finally
        {
            await Db.Images.DeleteManyAsync(i => i.Id == automatic.Id || i.Id == written.Id || i.Id == renamed.Id);
        }
    }

    [Fact]
    public async Task La_ficha_dice_el_punto_focal_elegido_y_su_vista_previa()
    {
        var image = SeedImage($"foco-{Guid.NewGuid():N}.jpg", "Un tejado visto desde el dron");
        image.Focal = FocalPoint.Create(30, 70);
        await Db.Images.InsertOneAsync(image);
        try
        {
            using var page = await RenderAsync<ImageDetails>(AdminRole.Editor, new()
            {
                [nameof(ImageDetails.Item)] = new ImageLibraryItem(ImageMapper.ToDto(image), [], false)
            });

            Assert.Contains("30 % en horizontal y 70 % en vertical", page.Body!.TextContent);
            Assert.Equal(3, page.QuerySelectorAll("img[style*='object-position:30% 70%']").Length);
            Assert.Contains("Quitar punto focal", Buttons(page));
        }
        finally
        {
            await Db.Images.DeleteOneAsync(i => i.Id == image.Id);
        }
    }

    [Fact]
    public async Task La_biblioteca_de_documentos_enseña_visibilidad_descargas_y_uso()
    {
        var shared = SeedDocument($"guia-{Guid.NewGuid():N}", ".pdf", isPublic: true, downloads: 1234, "ayudas");
        var attached = SeedDocument($"adjunto-{Guid.NewGuid():N}", ".docx", isPublic: false);
        var article = ArticleUsing("Ayudas al autoconsumo", attached: attached);
        await Db.Documents.InsertManyAsync([shared, attached]);
        await Db.Articles.InsertOneAsync(article);
        try
        {
            using var page = await RenderAsync<DocumentLibrary>(AdminRole.Editor);

            var rows = page.QuerySelectorAll("tbody tr");
            var sharedRow = rows.Single(r => r.TextContent.Contains(shared.DisplayName));
            Assert.Contains("Público", sharedRow.TextContent);
            Assert.Contains("1.234", sharedRow.TextContent);
            Assert.Contains("ayudas", sharedRow.TextContent);
            Assert.Contains("Sin uso", sharedRow.TextContent);
            Assert.NotNull(sharedRow.QuerySelector($"a[href='/admin/documentos/descargar/{shared.Id}']"));

            var attachedRow = rows.Single(r => r.TextContent.Contains(attached.DisplayName));
            Assert.Contains("Privado", attachedRow.TextContent);
            Assert.Contains("Ayudas al autoconsumo", attachedRow.TextContent);

            using var pdfs = await RenderAsync<DocumentLibrary>(AdminRole.Editor, path: "/admin/documentos?extension=pdf");
            Assert.Contains(pdfs.QuerySelectorAll("tbody tr"), r => r.TextContent.Contains(shared.DisplayName));
            Assert.DoesNotContain(pdfs.QuerySelectorAll("tbody tr"), r => r.TextContent.Contains(attached.DisplayName));

            using var privates = await RenderAsync<DocumentLibrary>(AdminRole.Editor, path: "/admin/documentos?visibility=private&usage=used");
            Assert.Single(privates.QuerySelectorAll("tbody tr"), r => r.TextContent.Contains(attached.DisplayName));
            Assert.DoesNotContain(privates.QuerySelectorAll("tbody tr"), r => r.TextContent.Contains(shared.DisplayName));
        }
        finally
        {
            await Db.Documents.DeleteManyAsync(d => d.Id == shared.Id || d.Id == attached.Id);
            await Db.Articles.DeleteOneAsync(a => a.Id == article.Id);
        }
    }

    [Fact]
    public async Task La_biblioteca_de_documentos_vacia_ofrece_subir_con_el_tipo_de_archivo_de_documento()
    {
        await Db.Documents.DeleteManyAsync(_ => true);

        using var page = await RenderAsync<DocumentLibrary>(AdminRole.Editor);

        Assert.Contains("Todavía no hay documentos", page.Body!.TextContent);
        Assert.Contains(".pdf", page.QuerySelector("input[type=file]")!.GetAttribute("accept"));
        Assert.Contains("Quedan privados", page.Body.TextContent);
    }

    [Fact]
    public async Task La_ficha_de_un_documento_explica_que_privado_no_es_secreto_si_esta_adjunto_a_un_articulo_publicado()
    {
        var document = SeedDocument($"ficha-{Guid.NewGuid():N}", ".pdf", isPublic: false);
        await Db.Documents.InsertOneAsync(document);
        try
        {
            using var page = await RenderAsync<DocumentDetails>(AdminRole.Editor, new()
            {
                [nameof(DocumentDetails.Item)] = new DocumentLibraryItem(DocumentMapper.ToDto(document), [])
            });

            Assert.Contains("un documento privado adjunto a un artículo publicado sí se descarga", page.Body!.TextContent);
            Assert.False(((AngleSharp.Html.Dom.IHtmlInputElement)page.QuerySelector("input[type=checkbox]")!).IsChecked);
            Assert.Contains("Borrar documento", Buttons(page));
            Assert.NotNull(page.QuerySelector($"a[href='/admin/documentos/descargar/{document.Id}']"));
        }
        finally
        {
            await Db.Documents.DeleteOneAsync(d => d.Id == document.Id);
        }
    }

    [Fact]
    public async Task La_calidad_de_las_imagenes_se_enseña_y_se_configura_por_tamaños()
    {
        using var editor = await RenderAsync<ImageLibrary>(AdminRole.Editor);

        Assert.Contains("Configurar calidad", Buttons(editor));
        Assert.Contains("General 80 %", editor.Body!.TextContent);

        using var form = await RenderAsync<ImageQualityForm>(AdminRole.Administrador);
        Assert.NotNull(form.QuerySelector("input[type=range][aria-label='Calidad general de compresión']"));
        Assert.Equal(3, form.QuerySelectorAll("input[type=range][aria-label^='Calidad para ']").Length);
        Assert.Contains("Restaurar 80 %", Buttons(form));
    }

    private sealed class PickerHost : ComponentBase
    {
        public static MediaPicker? Picker { get; private set; }

        protected override void BuildRenderTree(RenderTreeBuilder builder)
        {
            builder.OpenComponent<MediaPicker>(0);
            builder.AddComponentReferenceCapture(1, instance => Picker = (MediaPicker)instance);
            builder.CloseComponent();
        }
    }

    /// <summary>Abre el selector como lo haría un formulario y devuelve lo que enseña mientras sigue abierto.</summary>
    private async Task<(IHtmlDocument Page, Task<ImageMetadataResponseDto?> Pick)> OpenPickerAsync(
        AdminRole role, string? selectedId, string expectedText)
    {
        await using var scope = factory.Services.CreateAsyncScope();
        var session = new AdminSession("b00000000000000000000001", "ana", "Ana", role, "sello", false);
        scope.ServiceProvider.GetRequiredService<IHttpContextAccessor>().HttpContext = new DefaultHttpContext { User = session.ToPrincipal() };
        ((IHostEnvironmentNavigationManager)scope.ServiceProvider.GetRequiredService<NavigationManager>())
            .Initialize($"{SiteFactory.BaseUrl}/", $"{SiteFactory.BaseUrl}/admin/autores");

        await using var renderer = new HtmlRenderer(scope.ServiceProvider, scope.ServiceProvider.GetRequiredService<ILoggerFactory>());
        var root = await renderer.Dispatcher.InvokeAsync(() => renderer.RenderComponentAsync<PickerHost>());
        var picker = PickerHost.Picker!;
        var pick = await renderer.Dispatcher.InvokeAsync(() => Task.FromResult(picker.PickImageAsync(selectedId, null)));

        var html = string.Empty;
        for (var attempt = 0; attempt < 100 && !html.Contains(expectedText); attempt++)
        {
            await Task.Delay(50);
            html = await renderer.Dispatcher.InvokeAsync(root.ToHtmlString);
        }

        await renderer.Dispatcher.InvokeAsync(picker.Dispose);
        return (new HtmlParser().ParseDocument(html), pick);
    }

    [Fact]
    public async Task El_selector_marca_lo_ya_elegido_avisa_de_donde_se_usa_y_no_envia_ningun_formulario()
    {
        var chosen = SeedImage($"elegida-{Guid.NewGuid():N}.jpg", "Un campo de paneles al atardecer");
        var article = ArticleUsing("Parques solares", chosen);
        await Db.Images.InsertOneAsync(chosen);
        await Db.Articles.InsertOneAsync(article);
        try
        {
            var (page, pick) = await OpenPickerAsync(AdminRole.Editor, chosen.Id, "Parques solares");

            Assert.Null(await pick);
            Assert.Equal("Elegir una imagen", page.QuerySelector("dialog h2")!.TextContent.Trim());
            Assert.Equal("dialog", page.QuerySelector("dialog")!.TagName.ToLowerInvariant());
            Assert.NotNull(page.QuerySelector("dialog[aria-labelledby]"));
            Assert.Equal("true", page.QuerySelector($"button[aria-pressed][aria-label^='{chosen.OriginalFileName}']")!.GetAttribute("aria-pressed"));
            Assert.Contains("ya se usa en el artículo «Parques solares» (portada", page.Body!.TextContent);
            Assert.Empty(page.QuerySelectorAll("form"));
            Assert.NotNull(page.QuerySelector("input[type=file]"));
        }
        finally
        {
            await Db.Images.DeleteOneAsync(i => i.Id == chosen.Id);
            await Db.Articles.DeleteOneAsync(a => a.Id == article.Id);
        }
    }

    [Fact]
    public async Task El_selector_solo_ofrece_subir_con_permiso_de_subida()
    {
        var (editor, _) = await OpenPickerAsync(AdminRole.Editor, null, "Elegir una imagen");
        var (reviewer, _) = await OpenPickerAsync(AdminRole.Revisor, null, "Elegir una imagen");

        Assert.NotNull(editor.QuerySelector("input[type=file]"));
        Assert.Null(reviewer.QuerySelector("input[type=file]"));
        Assert.NotNull(reviewer.QuerySelector("input[type=search]"));
    }

    [Fact]
    public async Task El_formulario_del_autor_elige_la_foto_con_el_selector_de_medios_y_no_con_un_buscador_propio()
    {
        using var page = await RenderAsync<AuthorList>(AdminRole.Editor);

        Assert.Contains("Elegir de la biblioteca", Buttons(page));
        Assert.Empty(page.QuerySelectorAll("form input[type=search]"));
        Assert.Empty(page.QuerySelectorAll("form dialog"));
    }
}
