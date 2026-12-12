using System.Net;
using System.Runtime.ExceptionServices;
using System.Text;
using AngleSharp.Html.Dom;
using AngleSharp.Html.Parser;
using Application.Common;
using Application.Configuration;
using Application.Security;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.RenderTree;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Microsoft.JSInterop;

namespace Web.IntegrationTests.Admin;

/// <summary>
/// Para probar un formulario del panel con eventos de verdad y sin servidor: pinta el componente, devuelve su HTML actual,
/// pulsa botones y cambia campos por su <c>id</c>, y deja el JavaScript de Blazor en un doble que apunta las llamadas.
/// </summary>
internal sealed class FormHarness<T> : Renderer where T : IComponent
{
    private static readonly HashSet<string> VoidTags = ["input", "br", "img", "hr", "meta", "link"];
    private int _rootId;

    private FormHarness(IServiceProvider services) : base(services, services.GetRequiredService<ILoggerFactory>()) { }

    public override Dispatcher Dispatcher { get; } = Dispatcher.CreateDefault();

    internal FakeFormJs Js { get; private init; } = default!;
    internal RecordingNavigation Navigation { get; private init; } = default!;
    public T Component { get; private set; } = default!;
    private Action? Before { get; init; }

    /// <summary>Servicios mínimos de un formulario; <paramref name="configure"/> añade los casos de uso de cada prueba.</summary>
    public static Task<FormHarness<T>> StartAsync(
        Action<IServiceCollection> configure, Dictionary<string, object?>? parameters = null, Action<FakeModule>? prepareJs = null)
    {
        var js = new FakeFormJs();
        var navigation = new RecordingNavigation();
        var services = new ServiceCollection().AddLogging();
        services.AddSingleton<IJSRuntime>(js);
        services.AddSingleton<NavigationManager>(navigation);
        services.AddSingleton<IFileVersionProvider, FakeVersion>();
        services.AddSingleton<IOptions<ContentSecurityOptions>>(Options.Create(new ContentSecurityOptions()));
        services.AddSingleton<ICurrentActor>(new FixedActor(Actor.User("u1", "ana", Domain.Entities.AdminRole.Editor)));
        services.AddSingleton(TimeProvider.System);
        configure(services);
        return StartAsync(services.BuildServiceProvider(), js, navigation, parameters, prepareJs);
    }

    /// <summary>
    /// El formulario con los servicios reales de la aplicación (casos de uso, base de datos y sesión incluidos): solo lo que es del
    /// navegador (JavaScript, navegación y versión de los archivos) se sustituye por dobles.
    /// </summary>
    /// <param name="before">Se ejecuta antes de cada evento, en el mismo flujo que lo atiende: así se fija la sesión de quien actúa.</param>
    public static Task<FormHarness<T>> StartWithAsync(
        IServiceProvider application, Dictionary<string, object?>? parameters = null, Action<FakeModule>? prepareJs = null, Action? before = null)
    {
        var js = new FakeFormJs();
        var navigation = new RecordingNavigation();
        return StartAsync(new BrowserServices(application, js, navigation), js, navigation, parameters, prepareJs, before);
    }

    private static async Task<FormHarness<T>> StartAsync(
        IServiceProvider services, FakeFormJs js, RecordingNavigation navigation, Dictionary<string, object?>? parameters,
        Action<FakeModule>? prepareJs, Action? before = null)
    {
        prepareJs?.Invoke(js.Module);

        var harness = new FormHarness<T>(services) { Js = js, Navigation = navigation, Before = before };
        navigation.Module = js.Module;
        harness.ElementReferenceContext = new WebElementReferenceContext(js); // para FocusAsync
        harness.Component = (T)harness.InstantiateComponent(typeof(T));
        harness._rootId = harness.AssignRootComponentId(harness.Component);
        await harness.RenderAsync(parameters ?? []);
        return harness;
    }

    public Task RenderAsync(Dictionary<string, object?> parameters) =>
        Dispatcher.InvokeAsync(() =>
        {
            Before?.Invoke();
            return RenderRootComponentAsync(_rootId, ParameterView.FromDictionary(parameters));
        });

    /// <summary>Ejecuta algo en el hilo del renderizador, como hace Blazor con lo que llega del navegador.</summary>
    public Task<TResult> RunAsync<TResult>(Func<Task<TResult>> action) => Dispatcher.InvokeAsync(() => { Before?.Invoke(); return action(); });

    public Task RunAsync(Func<Task> action) => Dispatcher.InvokeAsync(() => { Before?.Invoke(); return action(); });

    // ── Lo que ve la persona ──────────────────────────────────────────────

    public IHtmlDocument Html() => new HtmlParser().ParseDocument(ToHtml(Tree(_rootId)));

    public bool Has(string selector) => Html().QuerySelector(selector) is not null;

    public string Text(string selector) => Html().QuerySelector(selector)?.TextContent.Trim() ?? string.Empty;

    /// <summary>Espera a que se cumpla algo que llega por otro camino (el montaje del editor, un aviso del navegador).</summary>
    public async Task UntilAsync(Func<bool> condition, string what)
    {
        for (var i = 0; i < 300 && !condition(); i++) await Task.Delay(10);
        Assert.True(condition(), $"No ocurrió: {what}");
    }

    /// <summary>Espera a que el editor esté montado y haya buscado la copia local.</summary>
    public Task MountedAsync() => UntilAsync(() => Js.Module.Calls.Any(c => c.Identifier == "findDraft"), "el editor se monta");

    // ── Lo que hace la persona ────────────────────────────────────────────

    public Task ClickAsync(string id) => Dispatch(id, "onclick", new MouseEventArgs());

    public Task ChangeAsync(string id, string value) => Dispatch(id, "onchange", new ChangeEventArgs { Value = value });

    public Task CheckAsync(string id, bool value) => Dispatch(id, "onchange", new ChangeEventArgs { Value = value });

    /// <summary>Pulsa el botón con ese texto (dentro del elemento <paramref name="within"/>, si se indica).</summary>
    public Task ClickTextAsync(string text, string? within = null)
    {
        var root = Tree(_rootId);
        var scope = within is null ? root : Find(root, n => n.Attrs.GetValueOrDefault("id") == within || n.Attrs.GetValueOrDefault("data-testid") == within) ?? root;
        var button = Find(scope, n => n.Tag == "button" && n.Events.ContainsKey("onclick") && n.TextContent().Trim().StartsWith(text, StringComparison.Ordinal))
            ?? throw new InvalidOperationException($"No hay un botón «{text}».");
        return Dispatch(button, "onclick", new MouseEventArgs());
    }

    /// <summary>Pulsa el botón con ese nombre accesible (<c>aria-label</c>): los que solo llevan un icono.</summary>
    public Task ClickLabelAsync(string label) =>
        Dispatch(Find(Tree(_rootId), n => n.Tag == "button" && n.Attrs.GetValueOrDefault("aria-label") == label)
            ?? throw new InvalidOperationException($"No hay un botón «{label}»."), "onclick", new MouseEventArgs());

    /// <summary>Envía el formulario que lo escucha, como al pulsar su botón de enviar.</summary>
    public Task SubmitAsync() =>
        Dispatch(Find(Tree(_rootId), n => n.Tag == "form" && n.Events.ContainsKey("onsubmit"))
            ?? throw new InvalidOperationException("No hay un formulario que se envíe."), "onsubmit", EventArgs.Empty);

    private Task Dispatch(string id, string eventName, EventArgs args) =>
        Dispatch(Find(Tree(_rootId), n => n.Attrs.GetValueOrDefault("id") == id) ?? throw new InvalidOperationException($"No hay #{id}."), eventName, args);

    private Task Dispatch(Node node, string eventName, EventArgs args)
    {
        if (!node.Events.TryGetValue(eventName, out var handler))
            throw new InvalidOperationException($"<{node.Tag}> no tiene {eventName}.");
        return Dispatcher.InvokeAsync(() =>
        {
            Before?.Invoke();
            return DispatchEventAsync(handler, null, args);
        });
    }

    /// <summary>Lanza un evento que no es ni un clic ni un cambio (por ejemplo, el error de carga de una imagen).</summary>
    public Task RaiseAsync(string id, string eventName, EventArgs args) => Dispatch(id, eventName, args);

    // ── Árbol de pintado ──────────────────────────────────────────────────

    private sealed record Raw(string Html);

    private sealed class Node(string tag)
    {
        public string Tag { get; } = tag;
        public Dictionary<string, string?> Attrs { get; } = [];
        public Dictionary<string, ulong> Events { get; } = [];
        public List<object> Children { get; } = [];

        public string TextContent() => string.Concat(Children.Select(c => c switch
        {
            Node n => n.TextContent(),
            string text => text,
            _ => string.Empty
        }));
    }

    private Node Tree(int componentId)
    {
        var root = new Node("#root");
        Parse(componentId, root);
        return root;
    }

    private void Parse(int componentId, Node parent)
    {
        var frames = GetCurrentRenderTreeFrames(componentId);
        Parse(frames.Array, 0, frames.Count, parent);
    }

    private void Parse(RenderTreeFrame[] frames, int start, int end, Node parent)
    {
        var i = start;
        while (i < end)
        {
            var frame = frames[i];
            switch (frame.FrameType)
            {
                case RenderTreeFrameType.Element:
                    var node = new Node(frame.ElementName);
                    parent.Children.Add(node);
                    var elementEnd = i + frame.ElementSubtreeLength;
                    var next = i + 1;
                    for (; next < elementEnd && frames[next].FrameType == RenderTreeFrameType.Attribute; next++)
                        AddAttribute(node, frames[next]);
                    Parse(frames, next, elementEnd, node);
                    i = elementEnd;
                    break;
                case RenderTreeFrameType.Text:
                    parent.Children.Add(frame.TextContent);
                    i++;
                    break;
                case RenderTreeFrameType.Markup:
                    parent.Children.Add(new Raw(frame.MarkupContent));
                    i++;
                    break;
                case RenderTreeFrameType.Component:
                    Parse(frame.ComponentId, parent);
                    i += frame.ComponentSubtreeLength;
                    break;
                case RenderTreeFrameType.Region:
                    Parse(frames, i + 1, i + frame.RegionSubtreeLength, parent);
                    i += frame.RegionSubtreeLength;
                    break;
                default:
                    i++;
                    break;
            }
        }
    }

    private static void AddAttribute(Node node, RenderTreeFrame frame)
    {
        if (frame.AttributeEventHandlerId != 0)
        {
            node.Events[frame.AttributeName] = frame.AttributeEventHandlerId;
            return;
        }

        switch (frame.AttributeValue)
        {
            case null or false: break;
            case true: node.Attrs[frame.AttributeName] = string.Empty; break;
            default: node.Attrs[frame.AttributeName] = frame.AttributeValue.ToString(); break;
        }
    }

    private static Node? Find(Node node, Func<Node, bool> match)
    {
        foreach (var child in node.Children.OfType<Node>())
        {
            if (match(child)) return child;
            if (Find(child, match) is { } found) return found;
        }

        return null;
    }

    private static string ToHtml(Node node)
    {
        var html = new StringBuilder();
        foreach (var child in node.Children)
        {
            switch (child)
            {
                case string text:
                    html.Append(WebUtility.HtmlEncode(text));
                    break;
                case Raw raw:
                    html.Append(raw.Html);
                    break;
                case Node element:
                    html.Append('<').Append(element.Tag);
                    foreach (var (name, value) in element.Attrs)
                        html.Append(' ').Append(name).Append("=\"").Append(WebUtility.HtmlEncode(value ?? string.Empty)).Append('"');
                    html.Append('>');
                    if (VoidTags.Contains(element.Tag)) break;
                    html.Append(ToHtml(element)).Append("</").Append(element.Tag).Append('>');
                    break;
            }
        }

        return html.ToString();
    }

    protected override void HandleException(Exception exception) => ExceptionDispatchInfo.Capture(exception).Throw();

    protected override Task UpdateDisplayAsync(in RenderBatch renderBatch) => Task.CompletedTask;
}

// ── Dobles ────────────────────────────────────────────────────────────────


internal sealed record JsCall(string Identifier, object?[] Args);

/// <summary>Los servicios de la aplicación con el navegador sustituido.</summary>
internal sealed class BrowserServices(IServiceProvider application, FakeFormJs js, RecordingNavigation navigation) : IServiceProvider
{
    private readonly FakeVersion _versions = new();

    public object? GetService(Type serviceType) =>
        serviceType == typeof(IJSRuntime) ? js
        : serviceType == typeof(NavigationManager) ? navigation
        : serviceType == typeof(IFileVersionProvider) ? _versions
        : application.GetService(serviceType);
}

/// <summary>El JavaScript de Blazor: apunta lo que se le pide y devuelve lo que la prueba deje en <see cref="FakeModule.Results"/>.</summary>
internal sealed class FakeFormJs : IJSRuntime
{
    public FakeModule Module { get; } = new();

    /// <summary>Llamadas que no van al módulo del formulario (foco de un campo, por ejemplo).</summary>
    public List<string> RuntimeCalls { get; } = [];

    /// <summary>Lo que se pregunta a la persona con las ventanas del panel (<c>appConfirm</c>): lo que dice cada una y lo que se contesta.</summary>
    public List<string> Asked { get; } = [];

    /// <summary>La respuesta a <c>appConfirm</c>; por defecto, que no.</summary>
    public bool Confirm { get; set; }

    /// <summary>Si se indica, decide la respuesta según lo que se pregunta.</summary>
    public Func<string, bool>? ConfirmWhen { get; set; }

    public ValueTask<TValue> InvokeAsync<TValue>(string identifier, object?[]? args)
    {
        if (identifier == "import") return new((TValue)(object)Module);
        RuntimeCalls.Add(identifier);
        if (identifier == "appConfirm")
        {
            Asked.Add((string)args![0]!);
            return new((TValue)(object)(ConfirmWhen?.Invoke((string)args[0]!) ?? Confirm));
        }
        return new(default(TValue)!);
    }

    public ValueTask<TValue> InvokeAsync<TValue>(string identifier, CancellationToken cancellationToken, object?[]? args) =>
        InvokeAsync<TValue>(identifier, args);
}

internal sealed class FakeModule : IJSObjectReference
{
    public List<JsCall> Calls { get; } = [];

    /// <summary>Lo que devuelve cada función; <c>readBody</c> es el cuerpo como texto, también al leerlo para guardar.</summary>
    public Dictionary<string, object?> Results { get; } = new() { ["readBody"] = "[]", ["restoreDraftBody"] = true };

    /// <summary>El editor devuelve el cuerpo con el que se montó, como si nadie lo hubiera tocado.</summary>
    public bool EchoBody { get; set; }

    public ValueTask<TValue> InvokeAsync<TValue>(string identifier, object?[]? args)
    {
        Calls.Add(new(identifier, args ?? []));
        if (EchoBody && identifier == "mountForm" && args is [_, DotNetStreamReference body, ..])
            Results["readBody"] = new StreamReader(body.Stream, Encoding.UTF8, leaveOpen: true).ReadToEnd();
        if (typeof(TValue) == typeof(IJSStreamReference))
            return new((TValue)(object)new FakeStream((string)Results[identifier == "readForSave" ? "readBody" : identifier]!));
        return new(Results.TryGetValue(identifier, out var result) ? (TValue)result! : default!);
    }

    public ValueTask<TValue> InvokeAsync<TValue>(string identifier, CancellationToken cancellationToken, object?[]? args) =>
        InvokeAsync<TValue>(identifier, args);

    public IEnumerable<JsCall> Of(string identifier) => Calls.Where(c => c.Identifier == identifier);

    public ValueTask DisposeAsync() => ValueTask.CompletedTask;
}

internal sealed class FakeStream(string content) : IJSStreamReference
{
    public long Length => content.Length;

    public ValueTask<Stream> OpenReadStreamAsync(long maxAllowedSize = 512000, CancellationToken cancellationToken = default) =>
        new(new MemoryStream(Encoding.UTF8.GetBytes(content)));

    public ValueTask DisposeAsync() => ValueTask.CompletedTask;
}

internal sealed class RecordingNavigation : NavigationManager
{
    public RecordingNavigation() => Initialize("http://localhost/", "http://localhost/admin/secciones/nueva");

    /// <summary>A dónde se navegó y qué se había pedido ya al módulo del formulario en ese momento.</summary>
    public List<(string Uri, bool ForceLoad, string[] ModuleCalls)> Visits { get; } = [];

    public FakeModule? Module { get; set; }

    protected override void NavigateToCore(string uri, NavigationOptions options) =>
        Visits.Add((uri, options.ForceLoad, [.. Module?.Calls.Select(c => c.Identifier) ?? []]));
}

internal sealed class FakeVersion : IFileVersionProvider
{
    public string AddFileVersionToPath(PathString requestPathBase, string path) => $"{path}?v=prueba";
}

internal sealed class FixedActor(Actor actor) : ICurrentActor
{
    public ValueTask<Actor> GetAsync(CancellationToken ct = default) => new(actor);
}

/// <summary>Una consulta de pruebas: responde con lo que se le diga.</summary>
internal sealed class QueryDouble<TQuery, TResponse>(Func<TQuery, Result<TResponse>> respond) : IQueryHandler<TQuery, TResponse>
    where TQuery : IQuery<TResponse>
{
    public Task<Result<TResponse>> HandleAsync(TQuery query, CancellationToken ct = default) => Task.FromResult(respond(query));
}

/// <summary>Un comando de pruebas: apunta lo que recibe y responde con lo que se le diga.</summary>
internal sealed class CommandDouble<TCommand, TResponse>(Func<TCommand, Result<TResponse>> respond) : ICommandHandler<TCommand, TResponse>
    where TCommand : ICommand<TResponse>
{
    public List<TCommand> Received { get; } = [];

    /// <summary>Si se pone, el comando no responde hasta que termine: así se ve qué pasa mientras el servidor trabaja.</summary>
    public TaskCompletionSource? Gate { get; set; }

    public async Task<Result<TResponse>> HandleAsync(TCommand command, CancellationToken ct = default)
    {
        Received.Add(command);
        if (Gate is not null) await Gate.Task;
        return respond(command);
    }
}
