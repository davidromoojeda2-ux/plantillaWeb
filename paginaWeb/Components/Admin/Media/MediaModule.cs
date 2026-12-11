using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.JSInterop;

namespace paginaWeb.Components.Admin.Media;

/// <summary>
/// Carga una vez por circuito el módulo <c>medios</c> (ventanas, punto focal y subida).
/// Los estáticos se guardan 7 días: la dirección lleva la versión del archivo.
/// </summary>
public sealed class MediaModule(IJSRuntime js, IFileVersionProvider versions) : IAsyncDisposable
{
    public const string Path = "/js/dist/medios/main.js";

    private Task<IJSObjectReference>? _module;

    public async Task InvokeVoidAsync(string function, params object?[] args) =>
        await (await LoadAsync()).InvokeVoidAsync(function, args);

    public async Task<T> InvokeAsync<T>(string function, params object?[] args) =>
        await (await LoadAsync()).InvokeAsync<T>(function, args);

    /// <summary>Lo que no cambia datos y puede fallar sin avisar: el circuito cerrado o el script sin cargar.</summary>
    public async Task TryInvokeVoidAsync(string function, params object?[] args)
    {
        try
        {
            await InvokeVoidAsync(function, args);
        }
        catch (Exception ex) when (ex is JSDisconnectedException or JSException or InvalidOperationException or TaskCanceledException)
        {
        }
    }

    private Task<IJSObjectReference> LoadAsync() =>
        _module ??= js.InvokeAsync<IJSObjectReference>("import", versions.AddFileVersionToPath(PathString.Empty, Path)).AsTask();

    public async ValueTask DisposeAsync()
    {
        if (_module is not { IsCompletedSuccessfully: true }) return;
        try
        {
            await _module.Result.DisposeAsync();
        }
        catch (JSDisconnectedException)
        {
        }
    }
}
