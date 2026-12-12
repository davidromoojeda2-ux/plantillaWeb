using Application.Common;
using Application.Media;
using Application.Security;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.WebUtilities;

namespace paginaWeb.Components.Admin.Media;

/// <summary>
/// Lo que comparten las bibliotecas de imágenes y de documentos: filtros y página en la dirección,
/// selección múltiple, etiquetado y borrado en una sola llamada con resultado por elemento.
/// </summary>
public abstract class MediaLibraryScreen<TItem> : AdminScreenBase where TItem : class
{
    [Inject] protected NavigationManager Navigation { get; set; } = default!;
    [Inject] protected MediaModule Module { get; set; } = default!;
    [Inject] private ICurrentActor CurrentActor { get; set; } = default!;
    [Inject] private ICommandHandler<TagMediaCommand, int> TagMedia { get; set; } = default!;
    [Inject] private ICommandHandler<DeleteMediaCommand, IReadOnlyList<MediaDeleteResult>> DeleteMedia { get; set; } = default!;
    [Inject] private IQueryHandler<GetMediaInHistoryCountQuery, int> HistoryCount { get; set; } = default!;

    protected abstract MediaKind Kind { get; }
    protected abstract string Singular { get; }
    protected abstract string Plural { get; }
    protected abstract string IdOf(TItem item);
    protected abstract Task<Result<MediaPage<TItem>>> QueryAsync(int page);

    /// <summary>Filtros en la dirección: el valor nulo o vacío no se escribe.</summary>
    protected abstract IEnumerable<KeyValuePair<string, object?>> FilterQuery();

    protected abstract void ReadFilter(Func<string, string?> get);
    protected abstract void ResetFilter();

    protected Actor Actor { get; private set; } = Actor.Anonymous;
    protected MediaPage<TItem>? Library { get; private set; }
    protected int Page { get; private set; } = 1;
    protected HashSet<string> Selected { get; } = [];
    protected TItem? Opened { get; set; }
    protected bool Tagging { get; set; }
    protected IReadOnlyList<MediaDeleteResult>? DeleteReport { get; private set; }
    protected string? TagReport { get; private set; }

    protected int TotalPages => Library is null ? 1 : Math.Max(1, (int)Math.Ceiling(Library.Total / (double)Library.PageSize));
    protected bool CanUpload => Actor.Can(Permission.MediaUpload);

    protected string Count(int number) => number == 1 ? $"1 {Singular}" : $"{number} {Plural}";

    protected override void OnInitialized()
    {
        var query = QueryHelpers.ParseQuery(Navigation.ToAbsoluteUri(Navigation.Uri).Query);
        string? Get(string key) => query.TryGetValue(key, out var value) && !string.IsNullOrWhiteSpace(value) ? value.ToString() : null;

        ReadFilter(Get);
        Page = int.TryParse(Get("page"), out var page) && page > 1 ? page : 1;
    }

    private int _turn;

    protected override async Task<Error?> LoadAsync()
    {
        // Cada carga lleva su turno: si mientras espera empieza otra (un aviso en vivo, un cambio de página), la vieja no pisa a la nueva.
        var turn = ++_turn;
        var actor = await CurrentActor.GetAsync();
        var result = await QueryAsync(Page);
        if (turn != _turn) return null;
        if (result.IsSuccess && result.Value.Items.Count == 0 && Page > 1 && result.Value.Total > 0)
        {
            // La última página se vació (por ejemplo, al borrar): se vuelve a la última que queda.
            Page = (int)Math.Ceiling(result.Value.Total / (double)result.Value.PageSize);
            result = await QueryAsync(Page);
            if (turn != _turn) return null;
        }

        Actor = actor;
        if (result.IsFailure) return result.Error;
        Library = result.Value;
        Selected.IntersectWith(Library.Items.Select(IdOf));
        return null;
    }

    protected Task FilterAsync(Action change) => PerformAsync(() =>
    {
        change();
        return ReloadFromStartAsync();
    });

    protected Task ClearFilterAsync() => FilterAsync(ResetFilter);

    protected Task GoToPageAsync(int page) => PerformAsync(async () =>
    {
        Page = page;
        Selected.Clear();
        await SyncUrlAsync();
        return await LoadAsync();
    });

    private async Task<Error?> ReloadFromStartAsync()
    {
        Page = 1;
        Selected.Clear();
        await SyncUrlAsync();
        return await LoadAsync();
    }

    /// <summary>Pone filtros y página en la barra de direcciones, sin recargar ni añadir entradas al historial.</summary>
    private async Task SyncUrlAsync()
    {
        var parameters = FilterQuery().Append(new("page", Page > 1 ? Page : null)).ToDictionary(p => p.Key, p => p.Value);
        await Module.TryInvokeVoidAsync("replaceUrl", Navigation.GetUriWithQueryParameters(parameters));
    }

    protected void Toggle(string id, bool selected)
    {
        if (selected) Selected.Add(id);
        else Selected.Remove(id);
    }

    protected void TogglePage(bool selected)
    {
        foreach (var item in Library?.Items ?? [])
            Toggle(IdOf(item), selected);
    }

    protected Task TagSelectionAsync(List<string> add, List<string> remove)
    {
        var ids = Selected.ToList();
        return SubmitAsync(() => TagMedia.HandleAsync(new TagMediaCommand(Kind, ids, add, remove)), "Etiquetas guardadas.", changed =>
        {
            Tagging = false;
            TagReport = changed == ids.Count
                ? $"Cambiaron las etiquetas de {Count(changed)}."
                : $"Cambiaron las etiquetas de {changed} de {Count(ids.Count)}; en el resto ya estaban como pedías.";
        });
    }

    protected async Task DeleteSelectionAsync()
    {
        var ids = Selected.ToList();
        var message = $"¿Borrar {Count(ids.Count)}? Lo que se use en algún contenido se queda; el resto no se puede recuperar.";
        // Leer el historial tarda y puede fallar: pasa por PerformAsync para no cerrar el circuito ni admitir otra pulsación.
        var counted = await PerformAsync(async () =>
        {
            var inHistory = await HistoryCount.HandleAsync(new GetMediaInHistoryCountQuery(Kind, ids));
            if (inHistory.IsFailure) return inHistory.Error;
            if (inHistory.Value > 0) message += " " + MediaUseText.HistoryWarning(inHistory.Value);
            return null;
        });
        if (!counted || !await ConfirmAsync(message, "Borrar", "danger")) return;

        await SubmitAsync(() => DeleteMedia.HandleAsync(new DeleteMediaCommand(Kind, ids)), "Borrado terminado. Mira el resultado de cada archivo.", report =>
        {
            DeleteReport = report;
            Selected.ExceptWith(report.Where(r => r.Deleted).Select(r => r.Id));
        });
    }

    protected void DismissReport() => (DeleteReport, TagReport) = (null, null);

    /// <summary>Un borrado hecho desde la ficha: cierra la ventana y lo cuenta.</summary>
    protected Task DeletedAsync(string name)
    {
        Opened = null;
        Selected.Clear();
        return SubmitAsync(() => Task.CompletedTask, $"Se borró «{name}».");
    }
}
