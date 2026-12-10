using Application.Common;
using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;
using paginaWeb.Helpers;

namespace paginaWeb.Components.Admin;

/// <summary>Base de las pantallas hechas enteras en Blazor: carga, mensajes, confirmación y acciones sin repetir.</summary>
public abstract class AdminScreenBase : ComponentBase
{
    protected const string FieldClass = "w-full px-3 py-2 rounded-lg border border-slate-300 bg-white text-sm";
    protected const string LabelClass = "block text-sm font-semibold text-slate-700 mb-1";
    protected const string SectionClass = "bg-white rounded-2xl border border-slate-200/80 shadow-xs p-6";
    protected const string PrimaryButtonClass =
        "inline-flex items-center gap-2 px-4 py-2 rounded-xl bg-brand-500 hover:bg-brand-700 text-white font-semibold text-sm shadow-sm transition-all disabled:opacity-50";
    protected const string HeadRowClass = "text-left text-xs font-semibold uppercase text-slate-500 tracking-wider";

    [Inject] protected IJSRuntime JS { get; set; } = default!;
    [Inject] private ILoggerFactory LoggerFactory { get; set; } = default!;

    protected string? Message { get; private set; }
    protected bool IsError { get; private set; }
    protected bool Busy { get; private set; }
    protected bool Loading { get; private set; } = true;

    protected abstract Task<Error?> LoadAsync();

    protected override async Task OnInitializedAsync()
    {
        await RunAsync(LoadAsync, null);
        Loading = false;
    }

    /// <summary>Ejecuta una acción, vuelve a cargar los datos si sale bien y muestra el resultado.</summary>
    protected Task<bool> SubmitAsync<T>(Func<Task<Result<T>>> action, string success, Action<T>? onSuccess = null) =>
        RunAsync(async () =>
        {
            var result = await action();
            if (result.IsFailure) return result.Error;
            onSuccess?.Invoke(result.Value);
            return await LoadAsync();
        }, success);

    /// <summary>Ejecuta algo que no cambia datos, con el mismo control de errores y sin mensaje de éxito.</summary>
    protected Task<bool> PerformAsync(Func<Task<Error?>> action) => RunAsync(action, null);

    protected ValueTask<bool> ConfirmAsync(string message, string accept, string type = "primary") =>
        JS.InvokeAsync<bool>("appConfirm", message, new { acceptLabel = accept, type });

    protected static string Fecha(DateTime? utc) =>
        utc is { } date ? PortalTime.ToPortal(date).ToString("dd/MM/yyyy HH:mm") : "—";

    private async Task<bool> RunAsync(Func<Task<Error?>> action, string? success)
    {
        if (Busy) return false;
        Busy = true;
        Message = null;
        try
        {
            var error = await action();
            (Message, IsError) = error is null ? (success, false) : (error.Message, true);
            return error is null;
        }
        catch (Exception ex)
        {
            LoggerFactory.CreateLogger(GetType()).LogError(ex, "Falló una acción del panel.");
            (Message, IsError) = ("No se pudo completar la acción. Inténtalo de nuevo.", true);
            return false;
        }
        finally
        {
            Busy = false;
        }
    }
}
