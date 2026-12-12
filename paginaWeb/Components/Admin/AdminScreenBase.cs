using System.Globalization;
using Application.Common;
using Application.Exceptions;
using Domain.Exceptions;
using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;
using paginaWeb.Helpers;

namespace paginaWeb.Components.Admin;

/// <summary>Base de las pantallas hechas enteras en Blazor: carga, mensajes, confirmación y acciones sin repetir.</summary>
public abstract class AdminScreenBase : ComponentBase
{
    protected internal const string FieldClass = "w-full px-3 py-2 rounded-lg border border-slate-300 bg-white text-sm";
    protected internal const string LabelClass = "block text-sm font-semibold text-slate-700 mb-1";
    protected const string SectionClass = "admin-card p-6";

    /// <summary>Encabezado gris de una tarjeta lateral del editor (prototipo Editor).</summary>
    protected internal const string SideHeading =
        "px-5 py-3.5 bg-slate-100 text-[11px] font-extrabold uppercase tracking-[0.12em] text-brand-ink";
    protected internal const string PrimaryButtonClass =
        "inline-flex items-center gap-2 px-4 py-2 rounded-xl bg-brand-500 hover:bg-brand-700 text-white font-semibold text-sm shadow-sm transition-all disabled:opacity-50";
    protected internal const string SecondaryButtonClass =
        "inline-flex items-center gap-2 px-4 py-2 rounded-xl border border-slate-300 bg-white hover:bg-slate-50 text-slate-700 font-semibold text-sm transition-all disabled:opacity-50";
    protected const string HeadRowClass = "text-left text-xs font-semibold uppercase text-slate-500 tracking-wider";

    private static readonly CultureInfo Spanish = CultureInfo.GetCultureInfo("es-ES");

    [Inject] protected IJSRuntime JS { get; set; } = default!;
    [Inject] private ILoggerFactory LoggerFactory { get; set; } = default!;

    protected string? Message { get; set; }
    protected bool IsError { get; private set; }
    protected bool Busy { get; private set; }
    protected bool Loading { get; private set; } = true;

    private Dictionary<string, string> _fieldErrors = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>Errores de la última acción que indicaban un campo (<see cref="Error.Field"/>), por nombre de campo.</summary>
    protected IReadOnlyDictionary<string, string> FieldErrors => _fieldErrors;

    protected abstract Task<Error?> LoadAsync();

    /// <summary>El error de un campo tras la última acción, o <c>null</c>.</summary>
    protected string? ErrorFor(string field) => _fieldErrors.GetValueOrDefault(field);

    /// <summary>Para <c>aria-invalid</c>: <c>"true"</c> si el campo tiene error; si no, el atributo no se pinta.</summary>
    protected string? InvalidFor(string field) => ErrorFor(field) is null ? null : "true";

    /// <summary>Para <c>aria-describedby</c> del control: el aviso de <see cref="AdminField"/>, si el campo tiene error.</summary>
    protected string? DescribedByFor(string field) => ErrorFor(field) is null ? null : AdminField.ErrorId(field);

    protected static string Number(long value) => value.ToString("N0", Spanish);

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

    /// <summary>
    /// Ejecuta una acción y muestra el resultado sin volver a cargar los datos: lo escrito en un formulario se queda como está.
    /// Si falla con un campo, el error sale junto a él (<see cref="ErrorFor"/>) y también como mensaje de la pantalla.
    /// </summary>
    protected Task<bool> SaveAsync<T>(Func<Task<Result<T>>> action, string success, Action<T>? onSuccess = null) =>
        RunAsync(async () =>
        {
            var result = await action();
            if (result.IsFailure) return result.Error;
            onSuccess?.Invoke(result.Value);
            return null;
        }, success);

    /// <summary>Igual, con un servicio anterior a ADR-002: avisa de los errores de negocio con excepciones.</summary>
    protected Task<bool> SubmitAsync(Func<Task> action, string success) =>
        RunAsync(async () =>
        {
            await action();
            return await LoadAsync();
        }, success);

    /// <summary>Vuelve a cargar los datos por un cambio ajeno, sin tocar el mensaje de la última acción.</summary>
    protected async Task RefreshAsync()
    {
        try
        {
            await LoadAsync();
        }
        catch (Exception ex)
        {
            // Lo que ya se ve sigue valiendo; el siguiente cambio lo vuelve a intentar.
            LoggerFactory.CreateLogger(GetType()).LogWarning(ex, "No se pudo actualizar la pantalla.");
        }
    }

    /// <summary>Ejecuta algo que no cambia datos, con el mismo control de errores y sin mensaje de éxito.</summary>
    protected Task<bool> PerformAsync(Func<Task<Error?>> action) => RunAsync(action, null);

    protected ValueTask<bool> ConfirmAsync(string message, string accept, string type = "primary") =>
        JS.InvokeAsync<bool>("appConfirm", message, new { acceptLabel = accept, type });

    protected static string Fecha(DateTime? utc) => PortalTime.Display(utc);

    private async Task<bool> RunAsync(Func<Task<Error?>> action, string? success)
    {
        if (Busy) return false;
        Busy = true;
        Message = null;
        _fieldErrors = new(StringComparer.OrdinalIgnoreCase);
        try
        {
            var error = await action();
            (Message, IsError) = error is null ? (success, false) : (error.Message, true);
            if (error?.Field is { Length: > 0 } field) _fieldErrors[field] = error.Message;
            return error is null;
        }
        catch (Exception ex) when (ex is DomainException or ConflictException or NotFoundException or PermissionDeniedException)
        {
            (Message, IsError) = (ex.Message, true);
            return false;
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
