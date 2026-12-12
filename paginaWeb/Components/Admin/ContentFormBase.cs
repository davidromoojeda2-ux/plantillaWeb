using System.Globalization;
using System.Text.Json;
using System.Text.RegularExpressions;
using Application.Common;
using Application.DTOs;
using Application.DTOs.ContentBlocks;
using Application.Security;
using Application.Serialization;
using Domain.Exceptions;
using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;

namespace paginaWeb.Components.Admin;

/// <summary>
/// Lo que comparten los formularios de contenido (página y artículo): el editor de bloques, la copia local,
/// el aviso de cambios sin guardar y el guardado sin salir, con su aviso de edición simultánea y los errores del cuerpo.
/// Cada formulario pinta sus campos y arma su comando.
/// </summary>
public abstract partial class ContentFormBase : AdminScreenBase
{
    /// <summary>Campo con el que los casos de uso señalan un error del cuerpo (<c>Bloque N: …</c>).</summary>
    protected const string BodyField = "Blocks";

    private static readonly Regex BlockNumber = BlockNumberPattern();

    /// <summary>Id del aviso de la pantalla: allí va el foco cuando un error no señala ningún campo.</summary>
    protected const string MessageId = "formMessage";

    private bool _fieldsRestored;
    private string? _focusNext;

    [Inject] private ICurrentActor CurrentActor { get; set; } = default!;

    /// <summary>El editor de bloques del formulario: <c>&lt;BlockEditor @ref="Editor" …/&gt;</c>.</summary>
    protected BlockEditor? Editor { get; set; }

    /// <summary>Hay algo sin guardar, en cualquier campo o en el cuerpo.</summary>
    protected bool Dirty { get; private set; }

    /// <summary>La copia local que se ofrece recuperar, mientras no se decida qué hacer con ella.</summary>
    protected BlockEditor.LocalDraft? Draft { get; private set; }

    /// <summary>El último guardado se rechazó porque otra persona guardó antes.</summary>
    protected bool Stale { get; set; }

    /// <summary>Marca de versión del contenido abierto (<c>UpdatedAt</c>); <c>null</c> en uno nuevo.</summary>
    protected DateTime? Version { get; set; }

    private bool _overwrite;

    // Se acaba de crear y la página va a cambiar a la dirección de edición: hasta entonces no se vuelve a guardar.
    private bool _leaving;

    /// <summary>La versión que se manda al guardar. Tras «guardar encima» va vacía, y el caso de uso no la comprueba.</summary>
    protected DateTime? ExpectedVersion => _overwrite ? null : Version;

    /// <summary>
    /// La versión para la copia local, en milisegundos: es la precisión que guarda MongoDB. Con más, lo recién guardado
    /// no coincidiría con lo que se lee al volver a abrir, y el aviso diría que otra persona guardó después.
    /// </summary>
    protected string? VersionStamp => Version?.ToString("yyyy-MM-ddTHH:mm:ss.fffZ", CultureInfo.InvariantCulture);

    /// <summary>El error del cuerpo, si lo hay.</summary>
    protected string? BodyError => ErrorFor(BodyField);

    /// <summary>Número del bloque (desde 1) al que apunta el error del cuerpo, si lo dice.</summary>
    protected int? BodyErrorBlock =>
        BodyError is { } text && BlockNumber.Match(text) is { Success: true } match ? int.Parse(match.Groups[1].Value, CultureInfo.InvariantCulture) : null;

    /// <summary>Clave de la copia local: una por contenido y persona.</summary>
    protected async Task<string> DraftKeyAsync(string kind, string? id)
    {
        var actor = await CurrentActor.GetAsync();
        return BlockEditor.DraftKeyFor(kind, id, actor.Id ?? actor.Name);
    }

    /// <summary>Los campos que se pintan por nombre de <c>data-draft-field</c>: se llama al recuperar la copia local.</summary>
    protected abstract void ApplyDraftFields(BlockEditor.LocalDraft draft);

    // ── Editor ────────────────────────────────────────────────────────────

    protected void SetDirty(bool dirty) => Dirty = dirty;

    /// <summary>
    /// El código cambió campos que la persona no tocó (portada, documentos): al terminar de pintar, el editor los cuenta
    /// como cambios sin guardar y los guarda en la copia local.
    /// </summary>
    protected void MarkFieldsChanged() => _fieldsRestored = true;

    /// <summary>El editor ya está montado: busca la copia local de una sesión anterior.</summary>
    protected async Task EditorMountedAsync()
    {
        try
        {
            Draft = await Editor!.FindDraftAsync();
        }
        catch (Exception ex) when (ex is JSException or JSDisconnectedException)
        {
            // Sin copia local el formulario funciona igual.
            Draft = null;
        }
    }

    protected async Task RecoverDraftAsync()
    {
        if (Draft is not { } draft || Busy) return;
        Draft = null;
        var restored = await PerformAsync(async () => await Editor!.RestoreDraftBodyAsync()
            ? null
            : Error.Failure("La copia ya no está en este navegador o no se puede leer. No se ha cambiado nada."));
        if (!restored)
        {
            FocusAfterRender(MessageId);
            return;
        }

        ApplyDraftFields(draft);
        _fieldsRestored = true; // el editor debe mirar los campos cuando ya estén pintados
        FocusAfterRender(FirstFieldId);
    }

    protected async Task DiscardDraftAsync()
    {
        Draft = null;
        await Editor!.DiscardDraftAsync();
        FocusAfterRender(FirstFieldId);
    }

    /// <summary>El primer campo de los dos formularios: recibe el foco cuando desaparece el aviso donde estaba.</summary>
    private const string FirstFieldId = "title";

    /// <summary>Lleva el foco a ese elemento cuando ya esté pintado.</summary>
    protected void FocusAfterRender(string id) => _focusNext = id;

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (Editor is null) return;
        try
        {
            var (fields, focus) = (_fieldsRestored, _focusNext);
            (_fieldsRestored, _focusNext) = (false, null);
            if (fields) await Editor.FieldsChangedAsync();
            if (focus is not null) await Editor.FocusFieldAsync(focus);
        }
        catch (InvalidOperationException)
        {
            // El editor aún no está montado (al montarse toma los campos como estén), o se desmontó mientras tanto.
        }
    }

    // ── Guardar ───────────────────────────────────────────────────────────

    /// <summary>Guarda encima de lo que otra persona guardó: no comprueba la versión.</summary>
    protected Task<bool> OverwriteAsync()
    {
        _overwrite = true;
        return SaveFormAsync();
    }

    /// <summary>Guarda el formulario con lo que hay en pantalla. Lo implementa cada formulario con <see cref="SaveContentAsync{T}"/>.</summary>
    protected abstract Task<bool> SaveFormAsync();

    /// <summary>
    /// Lleva el foco al primer campo con error. Cada formulario lo amplía con los suyos. Devuelve <c>false</c> si el error
    /// no señala ninguno: entonces el foco va al aviso de la pantalla.
    /// </summary>
    protected virtual async Task<bool> FocusFirstErrorAsync() =>
        BodyErrorBlock is { } number && await Editor!.FocusBlockAsync(number - 1);

    /// <summary>
    /// Lee el cuerpo del editor, lo entrega a <paramref name="save"/> y, si sale bien, da todo por guardado
    /// (copia local y aviso de salida) con la versión nueva, salvo lo que se haya escrito mientras tanto. Si falla, el
    /// formulario se queda como está: el error sale junto a su campo, los del cuerpo marcan el bloque, y si otra persona
    /// guardó antes se ofrece qué hacer.
    /// </summary>
    protected async Task<bool> SaveContentAsync<T>(
        Func<List<ContentBlockDto>, Task<Result<T>>> save, string success, Func<T, DateTime> updatedAt, Action<T>? onSaved = null,
        Func<T, Task<string>>? nextDraftKey = null)
    {
        // Un segundo Ctrl+S mientras se guarda, o justo después de crear (la página va a cambiar a su dirección): no se hace
        // nada. Ni se vuelve a crear ni se mueve el foco de donde se está escribiendo.
        if (Busy || _leaving) return false;
        T? saved = default;
        Stale = false;

        var ok = await SaveAsync<T>(async () =>
        {
            var blocks = await ReadBlocksAsync();
            if (blocks.IsFailure) return blocks.Error!;
            return await save(blocks.Value);
        }, success, value =>
        {
            saved = value;
            onSaved?.Invoke(value);
        });
        _overwrite = false;

        if (ok)
        {
            Advance(updatedAt(saved!));
            _leaving = nextDraftKey is not null;
            Dirty = await Editor!.MarkSavedAsync(VersionStamp, nextDraftKey is null ? null : await nextDraftKey(saved!));
            return true;
        }

        Stale = ErrorFor(SaveStaleField) is not null;
        if (BodyErrorBlock is { } number && BodyError is { } text)
            await Editor!.MarkIssuesAsync([new ArticleValidationIssue("error", "bloque", text, BodyField, [number - 1])]);
        if (Stale) FocusAfterRender(ConcurrentEditNotice.ElementId);
        else if (!await FocusFirstErrorAsync()) FocusAfterRender(MessageId);
        return false;
    }

    /// <summary>El servidor tiene una versión nueva. Si hay una copia local por decidir, ahora es anterior a lo guardado, y su aviso lo dice.</summary>
    protected void Advance(DateTime version)
    {
        Version = version;
        if (Draft is { } pending) Draft = pending with { ServerChanged = true };
    }

    /// <summary>Campo con el que <c>SavePageCommand</c> y <c>UpdateArticleCommand</c> avisan de una edición simultánea.</summary>
    protected const string SaveStaleField = "UpdatedAt";

    private async Task<Result<List<ContentBlockDto>>> ReadBlocksAsync()
    {
        try
        {
            await Editor!.ClearIssueMarksAsync();
            var json = await Editor.ReadForSaveAsync();
            return ContentBlockJson.Deserialize(json, Editor.MaxJsonBytes);
        }
        catch (JsonException ex)
        {
            return Error.Validation($"El cuerpo no se puede leer: {ex.Message}", BodyField);
        }
        catch (DomainValidationException ex)
        {
            return Error.Validation(ex.Message, BodyField);
        }
        catch (InvalidOperationException)
        {
            return Error.Failure("El editor todavía no ha cargado. Espera un momento y vuelve a guardar.");
        }
    }

    [GeneratedRegex(@"^Bloque (\d+):")]
    private static partial Regex BlockNumberPattern();
}
