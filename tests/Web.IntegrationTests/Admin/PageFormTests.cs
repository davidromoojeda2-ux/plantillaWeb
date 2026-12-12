using System.Globalization;
using Application.Common;
using Application.DTOs;
using Application.DTOs.ContentBlocks;
using Application.Media;
using Application.Pages;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.JSInterop;
using paginaWeb.Components.Admin;
using paginaWeb.Helpers;

namespace Web.IntegrationTests.Admin;

/// <summary>
/// Formulario de página informativa en Blazor (cambio <c>fase-7-formularios-blazor</c>, tarea 4), con eventos reales,
/// el editor y los casos de uso simulados. Las reglas de guardado se prueban en los casos de uso (<c>SavePageTests</c>).
/// </summary>
public class PageFormTests
{
    private const string Body = """[{"type":"paragraph","text":"Hola"}]""";
    private static readonly DateTime Opened = new(2026, 12, 1, 10, 0, 0, DateTimeKind.Utc);
    private static readonly DateTime Later = Opened.AddMinutes(5).AddTicks(1234); // con más precisión que los milisegundos de MongoDB

    private static PageResponseDto Page(string slug = "terminos-de-uso") => new()
    {
        Id = "p1", Title = "Términos de uso", Slug = slug, Subtitle = "Condiciones del sitio", ShowInFooter = true, Order = 3,
        Blocks = [new ContentParagraphBlockDto { Text = "Hola" }], UpdatedAt = Opened
    };

    private sealed record Setup(FormHarness<PageForm> Form, CommandDouble<SavePageCommand, PageResponseDto> Save)
    {
        public FakeModule Module => Form.Js.Module;
    }

    /// <summary>Abre el formulario (nuevo si no hay <paramref name="page"/>) con el editor ya montado.</summary>
    private static async Task<Setup> OpenAsync(
        PageResponseDto? page = null, bool isFixed = false, bool created = false, Func<SavePageCommand, Result<PageResponseDto>>? save = null,
        BlockEditor.LocalDraft? draft = null, Action<IServiceCollection>? tools = null)
    {
        var command = new CommandDouble<SavePageCommand, PageResponseDto>(save ?? (c => new PageResponseDto
        {
            Id = c.Id ?? "nueva", Title = c.Values.Title, Slug = c.Values.Slug, UpdatedAt = Later
        }));
        var form = await FormHarness<PageForm>.StartAsync(services =>
        {
            services.AddSingleton<ICommandHandler<SavePageCommand, PageResponseDto>>(command);
            services.AddSingleton<IQueryHandler<GetPageForEditQuery, PageForEdit>>(new QueryDouble<GetPageForEditQuery, PageForEdit>(
                _ => page is null ? Error.NotFound("La página no existe.") : new PageForEdit(page, isFixed, FixedPages(page.Slug))));
            services.AddSingleton<IQueryHandler<SearchImagesQuery, IReadOnlyList<ImageLibraryItem>>>(
                new QueryDouble<SearchImagesQuery, IReadOnlyList<ImageLibraryItem>>(_ => Result.Success<IReadOnlyList<ImageLibraryItem>>([])));
            services.AddSingleton<IQueryHandler<SearchDocumentsQuery, IReadOnlyList<DocumentLibraryItem>>>(
                new QueryDouble<SearchDocumentsQuery, IReadOnlyList<DocumentLibraryItem>>(_ => Result.Success<IReadOnlyList<DocumentLibraryItem>>([])));
            tools?.Invoke(services);
        }, new() { ["Id"] = page?.Id, ["Created"] = created }, module =>
        {
            module.Results["readBody"] = Body;
            module.Results["findDraft"] = draft;
        });

        await form.MountedAsync();
        return new Setup(form, command);
    }

    /// <summary>La sesión tarda en responder cuando la prueba lo pide: así se ve qué pasa en ese rato.</summary>
    private sealed class SlowActor : Application.Security.ICurrentActor
    {
        public TaskCompletionSource? Gate { get; set; }

        public async ValueTask<Application.Security.Actor> GetAsync(CancellationToken ct = default)
        {
            if (Gate is { } gate) await gate.Task;
            return Application.Security.Actor.User("u1", "ana", Domain.Entities.AdminRole.Editor);
        }
    }

    [Fact]
    public async Task Guardar_otra_vez_justo_despues_de_crear_no_crea_otra_pagina()
    {
        var actor = new SlowActor();
        var setup = await OpenAsync(tools: services => services.AddSingleton<Application.Security.ICurrentActor>(actor));
        await setup.Form.ChangeAsync("title", "Página nueva");
        actor.Gate = new(TaskCreationOptions.RunContinuationsAsynchronously);

        var saving = setup.Form.ClickAsync("saveTop");
        await setup.Form.UntilAsync(() => setup.Save.Received.Count == 1, "crea la página");
        var again = setup.Form.RunAsync(() => Editor(setup).HandleSaveRequested()); // Ctrl+S antes de pasar a su dirección
        await Task.WhenAny(again, Task.Delay(500));
        actor.Gate.SetResult();
        await Task.WhenAll(saving, again);

        Assert.Single(setup.Save.Received);
        Assert.Single(setup.Module.Of("readForSave"));
    }

    private static string FixedPages(string slug) => Domain.Content.FixedPages.PublicPath(slug);

    private static BlockEditor Editor(Setup setup) =>
        ((DotNetObjectReference<BlockEditor>)setup.Module.Of("mountForm").Single().Args[2]!).Value;

    // ── Lo que se pinta ───────────────────────────────────────────────────

    [Fact]
    public async Task Una_pagina_nueva_enseña_sus_campos_con_la_direccion_bajo_info()
    {
        var setup = await OpenAsync();
        var html = setup.Form.Html();

        Assert.Equal("Título", html.QuerySelector("label[for=title]")!.TextContent.Trim());
        Assert.Contains("/info/", html.QuerySelector("#slug")!.ParentElement!.TextContent);
        Assert.False(html.QuerySelector("#slug")!.HasAttribute("readonly"));
        Assert.Equal("Subtítulo (opcional)", html.QuerySelector("label[for=subtitle]")!.TextContent.Trim());
        Assert.True(html.QuerySelector("input[data-draft-field=showInFooter]")!.HasAttribute("checked"));
        Assert.Equal("Crear página", setup.Form.Text("#saveTop"));
        Assert.Equal("Crear página", setup.Form.Text("#saveBottom"));
        Assert.Null(html.QuerySelector("a[href$='/historial']"));
        Assert.DoesNotContain("Ver página pública", html.Body!.TextContent);
        Assert.False(html.QuerySelector("#contentBlocksEditor")!.HasAttribute("data-article-id"));
        Assert.Equal("false", html.QuerySelector("#contentBlocksEditor")!.GetAttribute("data-article-blocks"));
    }

    [Fact]
    public async Task Cada_campo_lleva_su_etiqueta_y_su_marca_para_la_copia_local()
    {
        var html = (await OpenAsync(Page())).Form.Html();

        foreach (var name in new[] { "title", "slug", "subtitle", "showInFooter" })
            Assert.NotNull(html.QuerySelector($"[data-draft-field={name}]"));
        Assert.Equal("Términos de uso", html.QuerySelector("#title")!.GetAttribute("value"));
        Assert.Equal("terminos-de-uso", html.QuerySelector("#slug")!.GetAttribute("value"));
        Assert.Equal("Condiciones del sitio", html.QuerySelector("#subtitle")!.GetAttribute("value"));
        Assert.NotNull(html.QuerySelector("form#pageForm #contentBlocksEditor"));
    }

    [Fact]
    public async Task Una_pagina_guardada_enseña_historial_y_su_direccion_publica()
    {
        var html = (await OpenAsync(Page())).Form.Html();

        Assert.Equal("/admin/secciones/p1/historial", html.QuerySelector("a[href$='/historial']")!.GetAttribute("href"));
        var view = html.QuerySelector("a[href='/info/terminos-de-uso']")!;
        Assert.Equal("_blank", view.GetAttribute("target"));
        Assert.Contains("Ver página pública", view.TextContent);
        Assert.Equal("Guardar cambios", html.QuerySelector("#saveTop")!.TextContent.Trim());
        Assert.Contains("redirige", html.Body!.TextContent);
    }

    [Theory]
    [InlineData("politica-de-privacidad")]
    [InlineData("politica-de-cookies")]
    public async Task Las_paginas_que_el_sitio_enlaza_siempre_tienen_la_direccion_fija_pero_si_preguntan_por_el_pie(string slug)
    {
        var html = (await OpenAsync(Page(slug))).Form.Html();

        Assert.True(html.QuerySelector("#slug")!.HasAttribute("readonly"));
        Assert.Contains("no se puede cambiar", html.Body!.TextContent);
        Assert.NotNull(html.QuerySelector("[data-draft-field=showInFooter]"));
        Assert.NotNull(html.QuerySelector($"a[href='/info/{slug}']"));
    }

    [Fact]
    public async Task Una_pagina_fija_no_deja_cambiar_la_direccion_ni_pregunta_por_el_pie()
    {
        var html = (await OpenAsync(Page("contacto"), isFixed: true)).Form.Html();

        var slug = html.QuerySelector("#slug")!;
        Assert.True(slug.HasAttribute("readonly"));
        Assert.Equal("contacto", slug.GetAttribute("value"));
        Assert.Contains("/", slug.ParentElement!.TextContent);
        Assert.Contains("no se puede cambiar", html.Body!.TextContent);
        Assert.Null(html.QuerySelector("[data-draft-field=showInFooter]"));
        Assert.NotNull(html.QuerySelector("a[href='/contacto']"));
    }

    [Fact]
    public async Task Una_pagina_que_no_se_puede_abrir_lo_dice_y_no_enseña_el_formulario()
    {
        var form = await FormHarness<PageForm>.StartAsync(services =>
        {
            services.AddSingleton<IQueryHandler<GetPageForEditQuery, PageForEdit>>(
                new QueryDouble<GetPageForEditQuery, PageForEdit>(_ => Error.NotFound("La página no existe.")));
            services.AddSingleton<ICommandHandler<SavePageCommand, PageResponseDto>>(new CommandDouble<SavePageCommand, PageResponseDto>(_ => Error.Failure("no")));
        }, new() { ["Id"] = "no-existe" });

        Assert.Equal("La página no existe.", form.Text("[role=alert]"));
        Assert.False(form.Has("form"));
        Assert.False(form.Has("#saveTop"));
        Assert.True(form.Has("a[href='/admin/secciones']"));
    }

    [Fact]
    public async Task Al_llegar_tras_crear_la_pagina_el_mensaje_ya_esta_a_la_vista()
    {
        var setup = await OpenAsync(Page(), created: true);

        Assert.Equal("Página creada.", setup.Form.Text("div[role=status]"));
    }

    [Fact]
    public async Task El_editor_se_monta_con_el_atajo_de_guardar_y_la_copia_de_esta_persona_y_pagina()
    {
        var setup = await OpenAsync(Page());

        var options = System.Text.Json.JsonSerializer.Serialize(setup.Module.Of("mountForm").Single().Args[3]);
        Assert.Contains("\"draftKey\":\"pagina:p1:u1\"", options);
        Assert.Contains("\"save\":true", options);
        Assert.Contains($"\"version\":\"{Opened:yyyy-MM-ddTHH:mm:ss.fff}Z\"", options);
        Assert.Contains("\"pickImage\":true", options);
        Assert.Contains("\"pickDocument\":false", options);

        var created = await OpenAsync();
        Assert.Contains("\"draftKey\":\"pagina:nuevo:u1\"", System.Text.Json.JsonSerializer.Serialize(created.Module.Of("mountForm").Single().Args[3]));
    }

    // ── La dirección ──────────────────────────────────────────────────────

    [Fact]
    public async Task En_una_pagina_nueva_la_direccion_sigue_al_titulo()
    {
        var setup = await OpenAsync();

        await setup.Form.ChangeAsync("title", "Políticas de calidad");

        Assert.Equal("politicas-de-calidad", setup.Form.Html().QuerySelector("#slug")!.GetAttribute("value"));
    }

    [Fact]
    public async Task En_una_pagina_guardada_la_direccion_no_cambia_con_el_titulo()
    {
        var setup = await OpenAsync(Page());

        await setup.Form.ChangeAsync("title", "Otro título distinto");

        Assert.Equal("terminos-de-uso", setup.Form.Html().QuerySelector("#slug")!.GetAttribute("value"));
    }

    // ── Guardar ───────────────────────────────────────────────────────────

    [Fact]
    public async Task Guardar_envia_lo_escrito_y_el_cuerpo_con_la_version_abierta_y_no_sale_del_formulario()
    {
        var setup = await OpenAsync(Page());
        await setup.Form.ChangeAsync("title", "Cookies y similares");
        await setup.Form.ChangeAsync("subtitle", "");
        await setup.Form.CheckAsync("title", true); // un evento ajeno no debe romper nada

        await setup.Form.ClickAsync("saveTop");

        var sent = Assert.Single(setup.Save.Received);
        Assert.Equal("p1", sent.Id);
        Assert.Equal(Opened, sent.ExpectedUpdatedAt);
        Assert.Equal("Cookies y similares", sent.Values.Title);
        Assert.Equal("terminos-de-uso", sent.Values.Slug);
        Assert.Equal("", sent.Values.Subtitle);
        Assert.True(sent.Values.ShowInFooter);
        Assert.Equal("Hola", Assert.IsType<ContentParagraphBlockDto>(Assert.Single(sent.Values.Blocks)).Text);
        Assert.Equal("Página guardada.", setup.Form.Text("div[role=status]"));
        Assert.Empty(setup.Form.Navigation.Visits);
        Assert.Equal(Opened.AddMinutes(5).ToString("yyyy-MM-ddTHH:mm:ss.fffZ", CultureInfo.InvariantCulture), setup.Module.Of("markSaved").Single().Args[0]); // como lo leerá de MongoDB
    }

    [Fact]
    public async Task Tras_guardar_la_siguiente_version_es_la_que_devolvio_el_servidor()
    {
        var setup = await OpenAsync(Page());
        await setup.Form.ClickAsync("saveTop");

        await setup.Form.ClickAsync("saveBottom");

        Assert.Equal([Opened, Later], setup.Save.Received.Select(c => c.ExpectedUpdatedAt!.Value));
    }

    [Fact]
    public async Task Guardar_una_pagina_nueva_pasa_a_su_direccion_de_edicion_despues_de_dar_todo_por_guardado()
    {
        var setup = await OpenAsync();
        await setup.Form.ChangeAsync("title", "Nueva política");

        await setup.Form.ClickAsync("saveBottom");

        var sent = Assert.Single(setup.Save.Received);
        Assert.Null(sent.Id);
        Assert.Null(sent.ExpectedUpdatedAt);
        Assert.Equal("nueva-politica", sent.Values.Slug);
        var visit = Assert.Single(setup.Form.Navigation.Visits);
        Assert.Equal("/admin/secciones/editar/nueva?creada=true", visit.Uri);
        Assert.True(visit.ForceLoad);
        Assert.Contains("markSaved", visit.ModuleCalls); // si no, saltaría el aviso del navegador al irse
        Assert.Equal("pagina:nueva:u1", setup.Module.Of("markSaved").Single().Args[1]); // lo escrito mientras se creaba se recupera en la dirección nueva
    }

    [Fact]
    public async Task Un_error_de_campo_sale_junto_al_campo_y_el_formulario_conserva_todo()
    {
        var setup = await OpenAsync(Page(), save: _ => Error.Validation("El título debe tener entre 3 y 200 caracteres.", "Title"));
        await setup.Form.ChangeAsync("title", "Ab");

        await setup.Form.ClickAsync("saveTop");

        var html = setup.Form.Html();
        var title = html.QuerySelector("#title")!;
        Assert.Equal("true", title.GetAttribute("aria-invalid"));
        Assert.Equal("title-error", title.GetAttribute("aria-describedby"));
        Assert.Equal("El título debe tener entre 3 y 200 caracteres.", html.QuerySelector("#title-error")!.TextContent.Trim());
        Assert.Equal("alert", html.QuerySelector("#title-error")!.GetAttribute("role"));
        Assert.Equal("Ab", title.GetAttribute("value"));
        Assert.Null(html.QuerySelector("#slug")!.GetAttribute("aria-invalid"));
        Assert.Contains("Blazor._internal.domWrapper.focus", setup.Form.Js.RuntimeCalls);
        Assert.Empty(setup.Module.Of("markSaved"));
    }

    [Fact]
    public async Task Un_error_de_la_direccion_lleva_el_foco_a_la_direccion()
    {
        var setup = await OpenAsync(Page(), save: _ => Error.Conflict("El slug 'x' ya está en uso.", "Slug"));

        await setup.Form.ClickAsync("saveTop");

        Assert.Equal("slug-error", setup.Form.Html().QuerySelector("#slug")!.GetAttribute("aria-describedby"));
        Assert.Contains("Blazor._internal.domWrapper.focus", setup.Form.Js.RuntimeCalls);
    }

    [Fact]
    public async Task Un_error_del_cuerpo_marca_el_bloque_y_lleva_hasta_el()
    {
        var setup = await OpenAsync(Page(), save: _ => Error.Validation("Bloque 2: La imagen necesita un texto alternativo.", "Blocks"));
        setup.Module.Results["focusBlock"] = true;

        await setup.Form.ClickAsync("saveTop");

        var issue = Assert.IsAssignableFrom<IEnumerable<Application.DTOs.ArticleValidationIssue>>(setup.Module.Of("markIssues").Single().Args[0]).Single();
        Assert.Equal([1], issue.BlockIndexes);
        Assert.Equal("error", issue.Severity);
        Assert.Equal(1, setup.Module.Of("focusBlock").Single().Args[0]);
        var error = setup.Form.Html().QuerySelector("#blocks-error")!;
        Assert.Equal("alert", error.GetAttribute("role"));
        Assert.Contains("Bloque 2: La imagen necesita un texto alternativo.", error.TextContent);

        await setup.Form.ClickTextAsync("Ir al bloque 2");
        Assert.Equal(2, setup.Module.Of("focusBlock").Count());
    }

    [Fact]
    public async Task Cada_intento_limpia_las_marcas_de_bloques_anteriores()
    {
        var setup = await OpenAsync(Page());

        await setup.Form.ClickAsync("saveTop");

        Assert.Single(setup.Module.Of("clearIssueMarks"));
    }

    [Fact]
    public async Task Si_otra_persona_guardo_antes_se_avisa_y_guardar_encima_no_comprueba_la_version()
    {
        var calls = 0;
        var setup = await OpenAsync(Page(), save: c => ++calls == 1
            ? Error.Conflict("Alguien ha guardado esta página después de que la abrieras.", SavePageCommand.StaleField)
            : new PageResponseDto { Id = "p1", Title = c.Values.Title, Slug = c.Values.Slug, UpdatedAt = Later });

        await setup.Form.ClickAsync("saveTop");

        var notice = setup.Form.Html().QuerySelector("[data-concurrent-edit]")!;
        Assert.Equal("alert", notice.GetAttribute("role"));
        var view = notice.QuerySelector("a")!;
        Assert.Equal("/admin/secciones/editar/p1", view.GetAttribute("href"));
        Assert.Equal("_blank", view.GetAttribute("target"));
        Assert.Empty(setup.Module.Of("markSaved"));
        Assert.Null(setup.Form.Html().QuerySelector("#title")!.GetAttribute("aria-invalid")); // no es un error del título

        await setup.Form.ClickTextAsync("Guardar encima");

        Assert.Equal(new DateTime?[] { Opened, null }, setup.Save.Received.Select(c => c.ExpectedUpdatedAt));
        Assert.False(setup.Form.Has("[data-concurrent-edit]"));
        Assert.Single(setup.Module.Of("markSaved"));
    }

    [Fact]
    public async Task Ctrl_S_guarda_igual_que_el_boton()
    {
        var setup = await OpenAsync(Page());

        await setup.Form.RunAsync(() => Editor(setup).HandleSaveRequested());

        Assert.Single(setup.Save.Received);
        Assert.Equal("Página guardada.", setup.Form.Text("div[role=status]"));
    }

    // ── Copia local, cambios y edición simultánea ─────────────────────────

    [Fact]
    public async Task El_indicador_de_cambios_sigue_al_editor()
    {
        var setup = await OpenAsync(Page());
        Assert.DoesNotContain("Cambios sin guardar", setup.Form.Html().Body!.TextContent);

        await setup.Form.RunAsync(() => Editor(setup).HandleDirtyChanged(true));
        Assert.Contains("Cambios sin guardar", setup.Form.Text("header [role=status]"));

        await setup.Form.RunAsync(() => Editor(setup).HandleDirtyChanged(false));
        Assert.Equal("", setup.Form.Text("header [role=status]"));
    }

    [Fact]
    public async Task Guardar_bien_apaga_el_indicador_de_cambios()
    {
        var setup = await OpenAsync(Page());
        await setup.Form.RunAsync(() => Editor(setup).HandleDirtyChanged(true));

        await setup.Form.ClickAsync("saveTop");

        Assert.Equal("", setup.Form.Text("header [role=status]"));
    }

    private static BlockEditor.LocalDraft Draft(bool serverChanged) => new(
        new Dictionary<string, string> { ["title"] = "Título de la copia", ["slug"] = "titulo-de-la-copia", ["subtitle"] = "De la copia", ["showInFooter"] = "false" },
        new DateTimeOffset(2026, 12, 1, 15, 30, 0, TimeSpan.Zero), serverChanged);

    private static async Task<Setup> OpenWithDraftAsync(bool serverChanged)
    {
        var setup = await OpenAsync(Page(), draft: Draft(serverChanged));
        await setup.Form.UntilAsync(() => setup.Form.Has("[data-local-draft]"), "sale la copia local");
        return setup;
    }

    [Fact]
    public async Task Si_hay_copia_local_la_ofrece_con_su_fecha_y_avisa_si_el_contenido_cambio_despues()
    {
        var setup = await OpenWithDraftAsync(serverChanged: true);

        var notice = setup.Form.Html().QuerySelector("[data-local-draft]")!;
        Assert.Contains(PortalTime.Display(new DateTime(2026, 12, 1, 15, 30, 0, DateTimeKind.Utc)), notice.TextContent);
        Assert.Contains("se guardó otra vez después", notice.TextContent);
        Assert.Contains(notice.QuerySelectorAll("button"), b => b.TextContent.Trim() == "Recuperar");
        Assert.Contains(notice.QuerySelectorAll("button"), b => b.TextContent.Trim() == "Descartar");
    }

    [Fact]
    public async Task Sin_cambios_en_el_servidor_la_copia_local_no_lo_menciona()
    {
        var setup = await OpenWithDraftAsync(serverChanged: false);

        Assert.DoesNotContain("se guardó otra vez después", setup.Form.Text("[data-local-draft]"));
    }

    [Fact]
    public async Task Guardar_sin_decidir_sobre_la_copia_la_deja_para_despues_y_avisa_de_que_es_anterior()
    {
        var setup = await OpenWithDraftAsync(serverChanged: false);

        await setup.Form.ClickAsync("saveTop");

        Assert.Contains("se guardó otra vez después", setup.Form.Text("[data-local-draft]"));
    }

    [Fact]
    public async Task Si_la_copia_ya_no_esta_no_se_cambia_ningun_campo_y_se_dice()
    {
        var setup = await OpenWithDraftAsync(serverChanged: false);
        setup.Module.Results["restoreDraftBody"] = false;

        await setup.Form.ClickTextAsync("Recuperar");

        Assert.Equal("Términos de uso", setup.Form.Html().QuerySelector("#title")!.GetAttribute("value"));
        Assert.Contains("La copia ya no está", setup.Form.Text("#formMessage"));
        Assert.False(setup.Form.Has("[data-local-draft]"));
        await setup.Form.UntilAsync(() => setup.Module.Of("focusField").Any(c => c.Args[0] is "formMessage"), "el foco va al aviso");
        Assert.Empty(setup.Module.Of("fieldsChanged"));
    }

    [Fact]
    public async Task Recuperar_la_copia_pone_cuerpo_y_campos_y_avisa_al_editor_de_que_cambiaron()
    {
        var setup = await OpenWithDraftAsync(serverChanged: false);

        await setup.Form.ClickTextAsync("Recuperar");

        var html = setup.Form.Html();
        Assert.Equal("Título de la copia", html.QuerySelector("#title")!.GetAttribute("value"));
        Assert.Equal("titulo-de-la-copia", html.QuerySelector("#slug")!.GetAttribute("value"));
        Assert.Equal("De la copia", html.QuerySelector("#subtitle")!.GetAttribute("value"));
        Assert.Null(html.QuerySelector("[data-draft-field=showInFooter]")!.GetAttribute("checked"));
        Assert.False(html.QuerySelector("[data-local-draft]") is not null);
        Assert.Single(setup.Module.Of("restoreDraftBody"));
        await setup.Form.UntilAsync(() => setup.Module.Of("fieldsChanged").Any(), "el editor mira los campos ya pintados");
        var calls = setup.Module.Calls.Select(c => c.Identifier).ToList();
        Assert.True(calls.IndexOf("restoreDraftBody") < calls.IndexOf("fieldsChanged"));
    }

    [Fact]
    public async Task Descartar_la_copia_la_borra_y_deja_el_formulario_como_estaba()
    {
        var setup = await OpenWithDraftAsync(serverChanged: false);

        await setup.Form.ClickTextAsync("Descartar");

        Assert.False(setup.Form.Has("[data-local-draft]"));
        Assert.Single(setup.Module.Of("discardDraft"));
        Assert.Equal("Términos de uso", setup.Form.Html().QuerySelector("#title")!.GetAttribute("value"));
    }

    // ── Medios ────────────────────────────────────────────────────────────

    [Fact]
    public async Task El_selector_de_medios_queda_fuera_del_formulario()
    {
        var html = (await OpenAsync(Page())).Form.Html();

        Assert.Empty(html.QuerySelectorAll("form form"));
        Assert.Empty(html.QuerySelectorAll("form dialog"));
    }

    [Fact]
    public async Task Guardar_o_pulsar_intro_no_se_hace_con_un_boton_de_envio()
    {
        var html = (await OpenAsync(Page())).Form.Html();

        Assert.Empty(html.QuerySelectorAll("form button:not([type=button])"));
        Assert.Empty(html.QuerySelectorAll("form [type=submit]"));
    }
}
