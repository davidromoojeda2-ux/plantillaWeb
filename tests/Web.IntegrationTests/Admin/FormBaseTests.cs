using System.Runtime.ExceptionServices;
using Application.Common;
using Application.Configuration;
using Application.DTOs;
using Application.Services;
using AngleSharp.Html.Dom;
using AngleSharp.Html.Parser;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Components.Rendering;
using Microsoft.AspNetCore.Components.RenderTree;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Microsoft.JSInterop;
using paginaWeb.Components.Admin;

#pragma warning disable BL0006 // RenderBatch: un renderizador propio no tiene otra forma de ver los lotes.

namespace Web.IntegrationTests.Admin;

/// <summary>
/// Base de los formularios del panel (cambio <c>fase-7-formularios-blazor</c>): errores por campo, guardar sin recargar,
/// dirección que sigue al título y contenedor del editor de bloques. Sin servidor: solo el renderizador y un JS simulado.
/// </summary>
public class FormBaseTests
{
    private static readonly Dictionary<string, object?> NoParameters = [];

    private static ServiceProvider Services(FakeJs? js = null, ContentSecurityOptions? security = null) =>
        new ServiceCollection()
            .AddLogging()
            .AddSingleton<IJSRuntime>(js ?? new FakeJs())
            .AddSingleton<IFileVersionProvider, FakeFileVersion>()
            .AddSingleton<IOptions<ContentSecurityOptions>>(Options.Create(security ?? new ContentSecurityOptions()))
            .BuildServiceProvider();

    private static async Task<IHtmlDocument> HtmlAsync<T>(Dictionary<string, object?> parameters) where T : IComponent
    {
        await using var services = Services();
        await using var renderer = new HtmlRenderer(services, services.GetRequiredService<ILoggerFactory>());
        var html = await renderer.Dispatcher.InvokeAsync(async () =>
            (await renderer.RenderComponentAsync<T>(ParameterView.FromDictionary(parameters))).ToHtmlString());
        return new HtmlParser().ParseDocument(html);
    }

    // ── Errores por campo y guardar sin recargar ──────────────────────────

    [Fact]
    public async Task Un_error_con_campo_sale_junto_a_su_campo_y_tambien_como_mensaje()
    {
        await using var services = Services();
        using var renderer = new TestRenderer(services);
        var screen = await renderer.StartProbeAsync();

        var saved = await renderer.Dispatcher.InvokeAsync(() => screen.Save(Error.Validation("Escribe un título.", "title")));

        Assert.False(saved);
        Assert.Equal("Escribe un título.", screen.ErrorOf("title"));
        Assert.Equal("Escribe un título.", screen.ErrorOf("TITLE"));
        Assert.Equal("Escribe un título.", screen.Text);
        Assert.True(screen.Failed);
        Assert.Equal("true", screen.Invalid("title"));
        Assert.Equal("title-error", screen.Described("title"));
        Assert.Null(screen.ErrorOf("slug"));
        Assert.Null(screen.Invalid("slug"));
        Assert.Null(screen.Described("slug"));
    }

    [Fact]
    public async Task Un_error_sin_campo_no_marca_ningun_campo()
    {
        await using var services = Services();
        using var renderer = new TestRenderer(services);
        var screen = await renderer.StartProbeAsync();

        await renderer.Dispatcher.InvokeAsync(() => screen.Save(Error.Conflict("Otra persona lo guardó antes.")));

        Assert.Equal("Otra persona lo guardó antes.", screen.Text);
        Assert.Empty(screen.AllFieldErrors);
    }

    [Fact]
    public async Task La_siguiente_accion_limpia_los_errores_de_campo()
    {
        await using var services = Services();
        using var renderer = new TestRenderer(services);
        var screen = await renderer.StartProbeAsync();
        await renderer.Dispatcher.InvokeAsync(() => screen.Save(Error.Validation("Escribe un título.", "title")));

        var saved = await renderer.Dispatcher.InvokeAsync(() => screen.Save(Result.Success(1)));

        Assert.True(saved);
        Assert.Empty(screen.AllFieldErrors);
        Assert.Equal("Guardado.", screen.Text);
        Assert.False(screen.Failed);
    }

    [Fact]
    public async Task Guardar_no_vuelve_a_cargar_los_datos_y_enviar_si()
    {
        await using var services = Services();
        using var renderer = new TestRenderer(services);
        var screen = await renderer.StartProbeAsync();
        var received = 0;

        await renderer.Dispatcher.InvokeAsync(() => screen.Save(Result.Success(7), value => received = value));
        Assert.Equal(7, received);
        Assert.Equal(1, screen.Loads);

        await renderer.Dispatcher.InvokeAsync(() => screen.Submit(Result.Success(7)));
        Assert.Equal(2, screen.Loads);
    }

    [Fact]
    public async Task Guardar_con_un_error_de_negocio_lanzado_lo_enseña_como_mensaje()
    {
        await using var services = Services();
        using var renderer = new TestRenderer(services);
        var screen = await renderer.StartProbeAsync();

        var saved = await renderer.Dispatcher.InvokeAsync(() => screen.SaveThrowing());

        Assert.False(saved);
        Assert.Equal("La dirección ya existe.", screen.Text);
        Assert.Empty(screen.AllFieldErrors);
    }

    // ── AdminField ────────────────────────────────────────────────────────

    [Fact]
    public async Task El_campo_enseña_su_error_enlazable_desde_el_control()
    {
        using var page = await HtmlAsync<AdminField>(new()
        {
            ["Label"] = "Título", ["For"] = "title", ["Error"] = "Escribe un título."
        });

        var error = page.QuerySelector("#title-error");
        Assert.NotNull(error);
        Assert.Equal("Escribe un título.", error.TextContent.Trim());
        Assert.Equal("alert", error.GetAttribute("role"));
        Assert.Equal("title-error", AdminField.ErrorId("title"));
    }

    [Fact]
    public async Task El_campo_sin_error_no_pinta_aviso()
    {
        using var page = await HtmlAsync<AdminField>(new() { ["Label"] = "Título", ["For"] = "title" });

        Assert.Null(page.QuerySelector("[role=alert]"));
        Assert.NotNull(page.QuerySelector("label[for=title]"));
    }

    // ── SlugField ─────────────────────────────────────────────────────────

    [Fact]
    public async Task La_direccion_enseña_su_prefijo_y_se_puede_bloquear()
    {
        using var page = await HtmlAsync<SlugField>(new()
        {
            ["Title"] = "Política de privacidad", ["Value"] = "politica-de-privacidad",
            ["Prefix"] = "/info/", ["ReadOnly"] = true
        });

        var input = Assert.IsAssignableFrom<IHtmlInputElement>(page.QuerySelector("input#slug"));
        Assert.Equal("politica-de-privacidad", input.Value);
        Assert.True(input.IsReadOnly);
        Assert.Contains("/info/", page.Body!.TextContent);
        Assert.Equal("Dirección", page.QuerySelector("label[for=slug]")!.TextContent.Trim());
    }

    [Fact]
    public async Task La_direccion_con_error_lo_enlaza_con_el_campo()
    {
        using var page = await HtmlAsync<SlugField>(new()
        {
            ["Title"] = "Algo", ["Value"] = "Mala Dirección", ["Error"] = "Usa minúsculas y guiones."
        });

        var input = page.QuerySelector("input#slug")!;
        Assert.Equal("true", input.GetAttribute("aria-invalid"));
        Assert.Equal("slug-error", input.GetAttribute("aria-describedby"));
        Assert.Equal("Usa minúsculas y guiones.", page.QuerySelector("#slug-error")!.TextContent.Trim());
    }

    [Fact]
    public async Task La_direccion_sigue_al_titulo_con_la_misma_transformacion_que_el_servidor()
    {
        var slugs = await FollowAsync(
            followTitle: true, readOnly: false, first: ("", ""), second: ("¿Qué paneles solares elegir en 2026?", ""));

        Assert.Equal([SlugGenerator.Slugify("¿Qué paneles solares elegir en 2026?")], slugs);
        Assert.Equal("que-paneles-solares-elegir-en-2026", slugs[0]);
    }

    [Fact]
    public async Task La_direccion_sigue_al_titulo_mientras_siga_siendo_la_del_titulo_anterior()
    {
        var slugs = await FollowAsync(
            followTitle: true, readOnly: false, first: ("Paneles solares", "paneles-solares"),
            second: ("Paneles solares baratos", "paneles-solares"));

        Assert.Equal(["paneles-solares-baratos"], slugs);
    }

    [Fact]
    public async Task La_direccion_escrita_a_mano_deja_de_seguir_al_titulo()
    {
        var slugs = await FollowAsync(
            followTitle: true, readOnly: false, first: ("Paneles solares", "mi-direccion"),
            second: ("Paneles solares baratos", "mi-direccion"));

        Assert.Empty(slugs);
    }

    [Theory]
    [InlineData(false, false)]
    [InlineData(true, true)]
    public async Task La_direccion_no_sigue_al_titulo_si_no_se_permite_o_es_de_solo_lectura(bool followTitle, bool readOnly)
    {
        var slugs = await FollowAsync(
            followTitle, readOnly, first: ("Paneles", ""), second: ("Paneles solares", ""));

        Assert.Empty(slugs);
    }

    [Fact]
    public async Task La_direccion_vacia_vuelve_a_seguir_al_titulo()
    {
        var slugs = await FollowAsync(
            followTitle: true, readOnly: false, first: ("Paneles", "paneles"), second: ("Paneles", ""));

        Assert.Equal(["paneles"], slugs);
    }

    [Fact]
    public async Task Vaciar_la_direccion_que_sigue_al_titulo_la_vuelve_a_escribir_en_el_campo()
    {
        await using var services = Services();
        using var renderer = new TestRenderer(services);
        var (id, form) = renderer.Start<SlugForm>();
        await renderer.RenderAsync(id, []);

        await renderer.ChangeInputAsync(id, "");

        // El navegador enseña el campo vacío: si no se le manda el valor otra vez, la persona no ve la dirección que se va a guardar.
        Assert.Equal("paneles", form.Slug);
        Assert.Equal("paneles", renderer.InputValues[^1]);
    }

    /// <summary>Un formulario con el título ya escrito y la dirección que le sigue.</summary>
    private sealed class SlugForm : ComponentBase
    {
        public string Slug { get; private set; } = "paneles";

        protected override void BuildRenderTree(RenderTreeBuilder builder)
        {
            builder.OpenComponent<SlugField>(0);
            builder.AddComponentParameter(1, nameof(SlugField.Title), "Paneles");
            builder.AddComponentParameter(2, nameof(SlugField.Value), Slug);
            builder.AddComponentParameter(3, nameof(SlugField.ValueChanged), EventCallback.Factory.Create<string>(this, value => Slug = value));
            builder.AddComponentParameter(4, nameof(SlugField.FollowTitle), true);
            builder.CloseComponent();
        }
    }

    /// <summary>Pinta el campo con un título y una dirección, lo vuelve a pintar con otros, y devuelve lo que pidió escribir.</summary>
    private static async Task<List<string>> FollowAsync(
        bool followTitle, bool readOnly, (string Title, string Value) first, (string Title, string Value) second)
    {
        await using var services = Services();
        using var renderer = new TestRenderer(services);
        var (id, _) = renderer.Start<SlugField>();
        var written = new List<string>();
        var parameters = (string title, string value) => new Dictionary<string, object?>
        {
            ["Title"] = title, ["Value"] = value, ["FollowTitle"] = followTitle, ["ReadOnly"] = readOnly,
            ["ValueChanged"] = EventCallback.Factory.Create<string>(Receiver, written.Add)
        };

        await renderer.RenderAsync(id, parameters(first.Title, first.Value));
        written.Clear(); // lo que escriba el primer pintado no es lo que se prueba
        await renderer.RenderAsync(id, parameters(second.Title, second.Value));
        return written;
    }

    /// <summary>Quien recibe los callbacks de prueba.</summary>
    private static readonly object Receiver = new();

    // ── BlockEditor ───────────────────────────────────────────────────────

    [Fact]
    public async Task El_contenedor_del_editor_lleva_el_marcado_de_la_vista_MVC_y_va_vacio()
    {
        using var page = await HtmlAsync<BlockEditor>(new() { ["ArticleBlocks"] = true, ["ContentId"] = "a1" });
        var host = page.QuerySelector("#contentBlocksEditor")!;
        var options = new ContentSecurityOptions();

        Assert.Equal("content-blocks-editor", host.ClassName);
        Assert.True(host.HasAttribute("data-content-blocks-editor"));
        Assert.Equal("/admin/articulos/upload-inline", host.GetAttribute("data-upload-url"));
        Assert.Equal("a1", host.GetAttribute("data-article-id"));
        Assert.Equal("true", host.GetAttribute("data-article-blocks"));
        Assert.Equal(string.Join(",", options.AllowedImageHosts), host.GetAttribute("data-allowed-image-hosts"));
        Assert.Equal(options.MaxBlocks.ToString(), host.GetAttribute("data-max-blocks"));
        Assert.Equal(options.MaxListItems.ToString(), host.GetAttribute("data-max-list-items"));
        Assert.Equal(options.MaxTableRows.ToString(), host.GetAttribute("data-max-table-rows"));
        Assert.Equal(options.MaxTableColumns.ToString(), host.GetAttribute("data-max-table-columns"));
        Assert.Equal(options.MaxUrlLength.ToString(), host.GetAttribute("data-max-url-length"));
        Assert.Equal(0, host.ChildElementCount);
        Assert.Equal("", host.TextContent);
    }

    [Fact]
    public async Task Una_pagina_no_liga_sus_subidas_a_ningun_articulo()
    {
        using var page = await HtmlAsync<BlockEditor>(new() { ["ArticleBlocks"] = false, ["ContentId"] = "p1" });
        var host = page.QuerySelector("#contentBlocksEditor")!;

        Assert.Equal("false", host.GetAttribute("data-article-blocks"));
        Assert.Null(host.GetAttribute("data-article-id"));
    }

    [Fact]
    public void La_clave_de_la_copia_es_una_por_contenido_y_persona()
    {
        Assert.Equal("articulo:abc:ana", BlockEditor.DraftKeyFor("articulo", "abc", "ana"));
        Assert.Equal("articulo:nuevo:ana", BlockEditor.DraftKeyFor("articulo", null, "ana"));
        Assert.Equal("pagina:nuevo:ana", BlockEditor.DraftKeyFor("pagina", "", "ana"));
    }

    [Fact]
    public async Task El_editor_se_monta_con_el_modulo_versionado_y_no_se_vuelve_a_pintar()
    {
        var js = new FakeJs();
        await using var services = Services(js);
        using var renderer = new TestRenderer(services);
        var (id, _) = renderer.Start<BlockEditor>();
        var parameters = (string json) => new Dictionary<string, object?>
        {
            ["BlocksJson"] = json, ["ContentId"] = "a1", ["ArticleBlocks"] = true, ["DraftKey"] = "articulo:a1:ana",
            ["VersionStamp"] = "v1",
            ["RequestImage"] = (Func<string?, Task<BlockEditor.EditorImage?>>)(_ => Task.FromResult<BlockEditor.EditorImage?>(null))
        };

        await renderer.RenderAsync(id, parameters("""[{"type":"paragraph","text":"Hola"}]"""));
        await js.WaitFor("mountForm");

        Assert.Equal("/js/dist/formulario/main.js?v=prueba", js.ImportedUrl);
        var mount = js.Module.Calls.Single(call => call.Identifier == "mountForm");
        Assert.Equal("""[{"type":"paragraph","text":"Hola"}]""", mount.Streams.Single());
        var options = System.Text.Json.JsonSerializer.Serialize(mount.Args[3]);
        Assert.Contains("\"draftKey\":\"articulo:a1:ana\"", options);
        Assert.Contains("\"version\":\"v1\"", options);
        Assert.Contains("\"pickImage\":true", options);
        Assert.Contains("\"pickDocument\":false", options);

        var batches = renderer.Updated.Count;
        await renderer.RenderAsync(id, parameters("""[{"type":"paragraph","text":"Otro"}]"""));
        Assert.Equal(0, renderer.Updated.Skip(batches).Sum());
    }

    [Fact]
    public async Task El_cuerpo_se_lee_como_flujo_con_el_maximo_del_contrato()
    {
        var js = new FakeJs();
        await using var services = Services(js, new ContentSecurityOptions { MaxJsonBytes = 4321 });
        using var renderer = new TestRenderer(services);
        var (id, editor) = renderer.Start<BlockEditor>();
        await renderer.RenderAsync(id, NoParameters);
        await js.WaitFor("mountForm");
        js.Module.Streams["readBody"] = new FakeStream("""[{"type":"divider"}]""");

        var json = await renderer.Dispatcher.InvokeAsync(() => editor.ReadAsync());

        Assert.Equal("""[{"type":"divider"}]""", json);
        Assert.Equal(4321, js.Module.Streams["readBody"].MaxAllowedSize);
    }

    [Fact]
    public async Task Las_ventanas_de_medios_llaman_a_los_callbacks_del_formulario()
    {
        var js = new FakeJs();
        await using var services = Services(js);
        using var renderer = new TestRenderer(services);
        var (id, editor) = renderer.Start<BlockEditor>();
        string? asked = null;
        await renderer.RenderAsync(id, new()
        {
            ["ContentId"] = "a1",
            ["ArticleBlocks"] = true,
            ["RequestImage"] = (Func<string?, Task<BlockEditor.EditorImage?>>)(contentId =>
            {
                asked = contentId;
                return Task.FromResult<BlockEditor.EditorImage?>(new("i1", "/uploads/a.webp", null, "Un tejado", null, 800, 600));
            })
        });

        var image = await renderer.Dispatcher.InvokeAsync(() => editor.PickImageAsync("a1"));
        var document = await renderer.Dispatcher.InvokeAsync(() => editor.PickDocumentAsync("a1"));

        Assert.Equal("a1", asked);
        Assert.Equal("i1", image!.Id);
        Assert.Null(document);
    }

    [Fact]
    public async Task El_aviso_de_cambios_llega_al_formulario()
    {
        await using var services = Services();
        using var renderer = new TestRenderer(services);
        var (id, editor) = renderer.Start<BlockEditor>();
        var received = new List<bool>();
        await renderer.RenderAsync(id, new() { ["OnDirtyChanged"] = EventCallback.Factory.Create<bool>(Receiver, received.Add) });

        await renderer.Dispatcher.InvokeAsync(() => editor.HandleDirtyChanged(true));
        await renderer.Dispatcher.InvokeAsync(() => editor.HandleDirtyChanged(false));

        Assert.Equal([true, false], received);
    }

    [Fact]
    public async Task Al_desmontar_retira_el_modulo_y_ignora_un_circuito_ya_cerrado()
    {
        var js = new FakeJs();
        await using var services = Services(js);
        using var renderer = new TestRenderer(services);
        var (id, editor) = renderer.Start<BlockEditor>();
        await renderer.RenderAsync(id, NoParameters);
        await js.WaitFor("mountForm");

        await editor.DisposeAsync();
        Assert.Contains(js.Module.Calls, call => call.Identifier == "unmountForm");
        Assert.True(js.Module.Disposed);

        var closed = new FakeJs();
        await using var closedServices = Services(closed);
        using var closedRenderer = new TestRenderer(closedServices);
        var (closedId, closedEditor) = closedRenderer.Start<BlockEditor>();
        await closedRenderer.RenderAsync(closedId, NoParameters);
        await closed.WaitFor("mountForm");
        closed.Module.Disconnected = true;

        await closedEditor.DisposeAsync();
    }

    [Fact]
    public async Task Usar_el_editor_antes_de_montarlo_avisa()
    {
        await using var services = Services();
        using var renderer = new TestRenderer(services);
        var (_, editor) = renderer.Start<BlockEditor>();

        await Assert.ThrowsAsync<InvalidOperationException>(() => editor.ReadAsync());
    }

    [Fact]
    public async Task El_editor_avisa_cuando_ya_esta_montado_y_activa_el_atajo_de_guardar_solo_si_hay_quien_lo_atienda()
    {
        var js = new FakeJs();
        await using var services = Services(js);
        using var renderer = new TestRenderer(services);
        var (id, editor) = renderer.Start<BlockEditor>();
        var mounted = 0;
        var saves = 0;
        await renderer.RenderAsync(id, new()
        {
            ["OnMounted"] = EventCallback.Factory.Create(Receiver, () => mounted++),
            ["OnSaveRequested"] = EventCallback.Factory.Create(Receiver, () => saves++)
        });
        await js.WaitFor("mountForm");
        for (var i = 0; i < 200 && mounted == 0; i++) await Task.Delay(10);

        await renderer.Dispatcher.InvokeAsync(() => editor.HandleSaveRequested());

        Assert.Equal(1, mounted);
        Assert.Equal(1, saves);
        Assert.Contains("\"save\":true", System.Text.Json.JsonSerializer.Serialize(js.Module.Calls.Single(c => c.Identifier == "mountForm").Args[3]));
    }

    [Fact]
    public void La_imagen_elegida_llega_al_editor_con_la_variante_mayor_y_la_miniatura_de_la_menor()
    {
        var image = new ImageMetadataResponseDto
        {
            Id = "i1", OriginalFileName = "tejado.jpg", Alt = "Un tejado", OriginalWidth = 1600, OriginalHeight = 900,
            Variants = [new ImageVariantDto { Width = 1600, PublicUrl = "/u/grande.webp" }, new ImageVariantDto { Width = 400, PublicUrl = "/u/pequena.webp" }]
        };

        var picked = BlockEditor.EditorImage.From(image);

        Assert.Equal(new BlockEditor.EditorImage("i1", "/u/grande.webp", "/u/pequena.webp", "Un tejado", "tejado.jpg", 1600, 900), picked);
    }

    [Fact]
    public void El_documento_elegido_llega_al_editor_con_su_tamaño_legible()
    {
        var document = new DocumentResponseDto { Id = "d1", DisplayName = "Guía", OriginalFileName = "guia.pdf", Extension = ".pdf", SizeBytes = 2048 };

        var picked = BlockEditor.EditorDocument.From(document);

        Assert.Equal("d1", picked.Id);
        Assert.Equal("Guía", picked.DisplayName);
        Assert.Equal("guia.pdf", picked.OriginalFileName);
        Assert.Equal(Application.Mappers.DocumentMapper.FormatSize(2048), picked.SizeLabel);
    }

    // ── Piezas de las pruebas ─────────────────────────────────────────────

    /// <summary>Una pantalla mínima sobre la base, con sus acciones abiertas a la prueba.</summary>
    public sealed class ProbeScreen : AdminScreenBase
    {
        public int Loads { get; private set; }
        public string? Text => Message;
        public bool Failed => IsError;
        public IReadOnlyDictionary<string, string> AllFieldErrors => FieldErrors;

        protected override Task<Error?> LoadAsync()
        {
            Loads++;
            return Task.FromResult<Error?>(null);
        }

        public Task<bool> Save(Result<int> result, Action<int>? onSuccess = null) =>
            SaveAsync(() => Task.FromResult(result), "Guardado.", onSuccess);

        public Task<bool> Submit(Result<int> result) => SubmitAsync(() => Task.FromResult(result), "Hecho.");

        public Task<bool> SaveThrowing() =>
            SaveAsync<int>(() => throw new Domain.Exceptions.DomainValidationException("La dirección ya existe."), "Guardado.");

        public string? ErrorOf(string field) => ErrorFor(field);
        public string? Invalid(string field) => InvalidFor(field);
        public string? Described(string field) => DescribedByFor(field);
    }

    private sealed class FakeFileVersion : IFileVersionProvider
    {
        public string AddFileVersionToPath(PathString requestPathBase, string path) => $"{path}?v=prueba";
    }

    /// <summary>Renderiza sin HTML y deja pasar parámetros nuevos a un mismo componente.</summary>
    private sealed class TestRenderer(IServiceProvider services)
        : Renderer(services, services.GetRequiredService<ILoggerFactory>()), IDisposable
    {
        public override Dispatcher Dispatcher { get; } = Dispatcher.CreateDefault();

        /// <summary>Componentes pintados de nuevo en cada lote.</summary>
        public List<int> Updated { get; } = [];

        public async Task<ProbeScreen> StartProbeAsync()
        {
            var (id, screen) = Start<ProbeScreen>();
            await RenderAsync(id, []);
            return screen;
        }

        public (int Id, T Component) Start<T>() where T : IComponent
        {
            var component = (T)InstantiateComponent(typeof(T));
            return (AssignRootComponentId(component), component);
        }

        public Task RenderAsync(int id, Dictionary<string, object?> parameters) =>
            Dispatcher.InvokeAsync(() => RenderRootComponentAsync(id, ParameterView.FromDictionary(parameters)));

        protected override void HandleException(Exception exception) => ExceptionDispatchInfo.Capture(exception).Throw();

        /// <summary>Lo que se ha mandado escribir en el campo tras el primer pintado.</summary>
        public List<string?> InputValues { get; } = [];

        /// <summary>Cambia el único campo, contando lo que enseña el navegador en ese momento, como hace Blazor.</summary>
        public Task ChangeInputAsync(int rootId, string value)
        {
            var (component, handler) = FindChange(rootId) ?? throw new InvalidOperationException("No hay ningún campo con onchange.");
            return Dispatcher.InvokeAsync(() => DispatchEventAsync(
                handler, new EventFieldInfo { ComponentId = component, FieldValue = value }, new ChangeEventArgs { Value = value }));
        }

        private (int Component, ulong Handler)? FindChange(int componentId)
        {
            var frames = GetCurrentRenderTreeFrames(componentId);
            foreach (var frame in frames.Array.Take(frames.Count))
            {
                if (frame is { FrameType: RenderTreeFrameType.Attribute, AttributeName: "onchange", AttributeEventHandlerId: not 0 })
                    return (componentId, frame.AttributeEventHandlerId);
                if (frame.FrameType == RenderTreeFrameType.Component && FindChange(frame.ComponentId) is { } found) return found;
            }

            return null;
        }

        protected override Task UpdateDisplayAsync(in RenderBatch renderBatch)
        {
            Updated.Add(renderBatch.UpdatedComponents.Count);
            foreach (var diff in renderBatch.UpdatedComponents.Array.Take(renderBatch.UpdatedComponents.Count))
                foreach (var edit in diff.Edits.Where(e => e.Type == RenderTreeEditType.SetAttribute))
                    if (renderBatch.ReferenceFrames.Array[edit.ReferenceFrameIndex] is { AttributeName: "value" } frame)
                        InputValues.Add(frame.AttributeValue as string);
            return Task.CompletedTask;
        }
    }

    private sealed record JsCall(string Identifier, object?[] Args, List<string> Streams);

    /// <summary>El JS de Blazor, simulado: apunta las llamadas al módulo y le da los flujos que se pidan.</summary>
    private sealed class FakeJs : IJSRuntime
    {
        public FakeModule Module { get; } = new();
        public string? ImportedUrl { get; private set; }

        public ValueTask<TValue> InvokeAsync<TValue>(string identifier, object?[]? args)
        {
            Assert.Equal("import", identifier);
            ImportedUrl = (string)args![0]!;
            return new((TValue)(object)Module);
        }

        public ValueTask<TValue> InvokeAsync<TValue>(string identifier, CancellationToken cancellationToken, object?[]? args) =>
            InvokeAsync<TValue>(identifier, args);

        public async Task WaitFor(string identifier)
        {
            for (var i = 0; i < 200 && !Module.Calls.Any(call => call.Identifier == identifier); i++)
                await Task.Delay(10);
            Assert.Contains(Module.Calls, call => call.Identifier == identifier);
        }
    }

    private sealed class FakeModule : IJSObjectReference
    {
        public List<JsCall> Calls { get; } = [];
        public Dictionary<string, FakeStream> Streams { get; } = [];
        public bool Disposed { get; private set; }
        public bool Disconnected { get; set; }

        public ValueTask<TValue> InvokeAsync<TValue>(string identifier, object?[]? args)
        {
            if (Disconnected) throw new JSDisconnectedException("El circuito se cerró.");
            var streams = new List<string>();
            foreach (var arg in args ?? [])
            {
                if (arg is DotNetStreamReference reference)
                {
                    using var reader = new StreamReader(reference.Stream);
                    streams.Add(reader.ReadToEnd());
                }
            }
            Calls.Add(new(identifier, args ?? [], streams));

            if (typeof(TValue) == typeof(IJSStreamReference))
                return new((TValue)(object)Streams[identifier]);
            return new(default(TValue)!);
        }

        public ValueTask<TValue> InvokeAsync<TValue>(string identifier, CancellationToken cancellationToken, object?[]? args) =>
            InvokeAsync<TValue>(identifier, args);

        public ValueTask DisposeAsync()
        {
            if (Disconnected) throw new JSDisconnectedException("El circuito se cerró.");
            Disposed = true;
            return ValueTask.CompletedTask;
        }
    }

    private sealed class FakeStream(string content) : IJSStreamReference
    {
        public long Length => content.Length;
        public long MaxAllowedSize { get; private set; }

        public ValueTask<Stream> OpenReadStreamAsync(long maxAllowedSize = 512000, CancellationToken cancellationToken = default)
        {
            MaxAllowedSize = maxAllowedSize;
            return new(new MemoryStream(System.Text.Encoding.UTF8.GetBytes(content)));
        }

        public ValueTask DisposeAsync() => ValueTask.CompletedTask;
    }
}
