using Application.Articles;
using Application.Common;
using Application.DTOs;
using Application.Services;
using Microsoft.AspNetCore.Components;

namespace paginaWeb.Components.Admin.Articles;

/// <summary>La lógica de <see cref="ArticleValidationPanel"/>: validar, quitar un enlace caído y corregir con IA.</summary>
public partial class ArticleValidationPanel
{
    private static readonly (string Severity, string Heading)[] Groups =
        [(ArticleIssueSeverity.Error, "Errores"), (ArticleIssueSeverity.Warning, "Avisos")];

    private static readonly Error ChangedMeanwhile =
        Error.Failure("Has seguido escribiendo mientras se comprobaba el enlace. No se ha cambiado nada: vuelve a intentarlo.");

    private static readonly Error NotReady = Error.Failure("El editor todavía no ha cargado. Espera un momento y vuelve a intentarlo.");

    private readonly Dictionary<int, int> _cursor = [];
    private ArticleValidationReport? _report;
    private List<ArticleValidationIssue> _shown = [];
    private string _working = string.Empty;
    private bool _stale;
    private bool _edited;
    private IReadOnlyCollection<string> _unvisited = [];

    /// <summary>Lo que hay ahora en el formulario; <c>null</c> si todavía no se puede leer.</summary>
    [Parameter, EditorRequired] public Func<Task<ArticleSnapshot?>> Read { get; set; } = () => Task.FromResult<ArticleSnapshot?>(null);

    /// <summary>El editor de bloques del formulario (todavía no existe en el primer pintado).</summary>
    [Parameter, EditorRequired] public Func<BlockEditor?> Editor { get; set; } = () => null;

    /// <summary>Pone el título y el resumen corregidos en sus campos, sin guardar.</summary>
    [Parameter] public Func<string, string, Task>? ApplyTexts { get; set; }

    /// <summary>Id del artículo; <c>null</c> en uno nuevo.</summary>
    [Parameter] public string? ArticleId { get; set; }

    /// <summary>Quien puede escribir artículos puede pedir la corrección con IA.</summary>
    [Parameter] public bool CanCorrect { get; set; }

    protected override Task<Error?> LoadAsync() => Task.FromResult<Error?>(null);

    private Uri BaseUri => new(Navigation.BaseUri);

    /// <summary>El formulario avisa de que se editó algo después de validar (véase <see cref="BlockEditor.WatchEditAsync"/>).</summary>
    public Task NoteEditAsync()
    {
        _edited = true;
        if (_report is null || _stale) return Task.CompletedTask;
        _stale = true;
        return InvokeAsync(StateHasChanged);
    }

    // Lo que ya dice la revisión SEO (categoría, imágenes, título y resumen, enlaces a otros artículos del sitio) sale solo allí.
    // Un enlace de otra web con «/articulos/» en la ruta no es de este sitio: SEO no lo mira, así que sale aquí.
    private bool Shown(ArticleValidationIssue issue) =>
        issue.Code is not ("category" or "cover")
        && !(issue.Code == "length" && issue.Field is "titleInput" or "Summary")
        && !(issue is { Code: "link", Url: { } url } && Internal(issue) && ArticleFormValidator.ExtractArticleSlug(url, BaseUri) is not null);

    // Solo se quitan los enlaces externos que seguro que ya no existen (404 o 410): un sitio que no responde puede volver, y en un
    // enlace interno lo normal es corregir la dirección.
    private bool Removable(ArticleValidationIssue issue) =>
        issue.Code == "link" && issue.BlockIndexes is { Count: > 0 } && !Internal(issue)
        && _report!.Links.Any(l => l.Url == issue.Url && l.Status == "caido");

    private bool Internal(ArticleValidationIssue issue) => issue.Url is not null && _report!.InternalLinkUrls.Contains(issue.Url);

    /// <summary>Hay enlaces rotos a otros artículos: esta lista no los enseña, y decir que los enlaces están bien sería falso.</summary>
    private bool BrokenArticleLinks => _report!.Issues.Any(i => i.Code == "link" && !Shown(i));

    private List<ArticleValidationIssue> Correctable =>
        [.. _shown.Where(i => i.Code != "status" && !ArticleIssueCode.NeedsPerson(i.Code) && !(i.Code == "link" && (i.Severity != ArticleIssueSeverity.Error || Internal(i))))];

    private static (string Label, string Tone) LinkState(ArticleLinkCheckResult link) => link.Status switch
    {
        "ok" => ("Correcto", "bg-emerald-50 text-emerald-800 border-emerald-200"),
        "restringido" => ("Restringido", "bg-amber-50 text-amber-800 border-amber-200"),
        "caido" => ("Caído", "bg-rose-50 text-rose-800 border-rose-200"),
        "sin-respuesta" => ("Sin respuesta", "bg-rose-50 text-rose-800 border-rose-200"),
        "error-servidor" => ("Error del servidor", "bg-rose-50 text-rose-800 border-rose-200"),
        var other => (other, "bg-slate-100 text-slate-700 border-slate-200")
    };

    // ── Ir al campo o al bloque ───────────────────────────────────────────

    private string? Target(int position, ArticleValidationIssue issue)
    {
        if (ArticleFieldIds.Of(issue.Field) is { } field) return field == ArticleFieldIds.Body ? "Ir al texto" : "Ir al campo";
        if (issue.BlockIndexes is not { Count: > 0 } blocks) return null;

        var next = _cursor.GetValueOrDefault(position) % blocks.Count;
        return blocks.Count == 1 ? $"Ir al bloque {blocks[0] + 1}" : $"Ir al bloque {blocks[next] + 1} ({next + 1} de {blocks.Count})";
    }

    private async Task GoToAsync(int position, ArticleValidationIssue issue)
    {
        if (Editor() is not { } editor) return;
        try
        {
            if (ArticleFieldIds.Of(issue.Field) is { } field) await editor.FocusFieldAsync(field);
            else if (issue.BlockIndexes is { Count: > 0 } blocks)
            {
                // Un aviso que afecta a varios bloques lleva al siguiente cada vez.
                var next = _cursor.GetValueOrDefault(position) % blocks.Count;
                _cursor[position] = next + 1;
                await editor.FocusBlockAsync(blocks[next]);
            }
        }
        catch (InvalidOperationException)
        {
            // El editor aún no está montado: no hay nada a lo que llevar.
        }
    }

    // ── Validar ───────────────────────────────────────────────────────────

    private Task ValidateClickedAsync() => GuardedAsync(() =>
    {
        _working = "Validando el artículo y comprobando los enlaces. Puede tardar unos segundos.";
        _unvisited = []; // ya los ha visto: pedir la validación es pedir que se comprueben
        return ValidateCoreAsync();
    });

    private async Task<Error?> ValidateCoreAsync()
    {
        if (Editor() is not { } editor) return NotReady;
        await editor.ClearIssueMarksAsync();
        await editor.WatchEditAsync();
        (_edited, _stale) = (false, false);
        if (await Read() is not { } snapshot) return NotReady;

        var result = await ValidateArticle.HandleAsync(new ValidateArticleQuery(
            snapshot.Title, snapshot.Summary, snapshot.Slug, snapshot.Author, snapshot.CategoryId, snapshot.CoverUrl, snapshot.Status,
            snapshot.BlocksJson, BaseUri, snapshot.Experience) { UnvisitedLinks = _unvisited });
        if (result.IsFailure)
        {
            (_report, _shown) = (null, []);
            return result.Error;
        }

        _report = result.Value;
        _shown = [.. _report.Issues.Where(Shown)];
        _cursor.Clear();

        // Si se siguió escribiendo mientras tanto, los índices de los bloques ya no valen: no se marcan.
        _stale = _edited;
        if (!_stale) await editor.MarkIssuesAsync(_report.BlockIssues.Where(Shown));
        return null;
    }

    private async Task GuardedAsync(Func<Task<Error?>> action) =>
        await PerformAsync(async () =>
        {
            try
            {
                return await action();
            }
            catch (InvalidOperationException)
            {
                // El editor se desmontó o aún no estaba montado.
                return NotReady;
            }
        });

    // ── Quitar un enlace caído ────────────────────────────────────────────

    private async Task RemoveLinkAsync(string url)
    {
        if (!await ConfirmAsync($"¿Quitar el enlace caído {url}? El texto que lo enlazaba se conserva.", "Quitar enlace", "danger")) return;

        var removed = 0;
        await GuardedAsync(async () =>
        {
            _working = "Quitando el enlace y volviendo a validar…";
            if (Editor() is not { } editor) return NotReady;
            var before = await editor.ReadAsync();
            var result = await RemoveLinks.HandleAsync(new RemoveBrokenLinksCommand(before, [url], true, BaseUri));
            if (result.IsFailure) return result.Error;
            if (result.Value.Applied > 0 && await editor.ReadAsync() != before) return ChangedMeanwhile;

            removed = result.Value.Applied;
            if (removed > 0 && !await editor.ReplaceAsync(result.Value.BlocksJson))
                return Error.Failure("El editor no pudo leer el cuerpo sin el enlace. No se ha cambiado nada.");
            return await ValidateCoreAsync();
        });
        if (!IsError) Message = removed > 0 ? "Enlace quitado. Revisa el cambio antes de guardar." : "El enlace ya no está caído: no se ha quitado.";
    }

    // ── Corregir con IA ───────────────────────────────────────────────────

    private async Task CorrectClickedAsync()
    {
        const string ask = "La IA reescribirá el título, el resumen y el cuerpo para corregir los avisos. No se guarda nada: podrás revisar los cambios y deshacer el cuerpo. ¿Continuar?";
        if (!await ConfirmAsync(ask, "Corregir", "warning")) return;

        var done = string.Empty;
        await GuardedAsync(async () =>
        {
            _working = "La IA está corrigiendo el artículo. Puede tardar un minuto.";
            if (Editor() is not { } editor || await Read() is not { } snapshot) return NotReady;

            var issues = Correctable.Select(i => new ArticleCorrectionIssue(i.Code, i.Message, i.Severity, i.Url)).ToList();
            var proposal = await CorrectArticle.HandleAsync(new CorrectArticleWithAiCommand(
                snapshot.Title, snapshot.Summary, snapshot.BlocksJson, issues, BaseUri, ArticleId, snapshot.Experience)
                { UnvisitedLinks = _unvisited });
            if (proposal.IsFailure) return proposal.Error;

            // Tarda, y mientras tanto se puede seguir escribiendo: lo escrito después no se sustituye sin preguntar.
            if (await Read() != snapshot && !await ConfirmAsync(
                "Has seguido escribiendo mientras la IA corregía. La corrección parte del texto de antes: si la aplicas, sustituye lo que has escrito en el título, el resumen y el cuerpo. ¿Aplicarla?",
                "Aplicar", "danger"))
            {
                done = "No se ha aplicado la corrección: se queda lo que has escrito.";
                return null;
            }

            // El cuerpo primero: si el editor no lo acepta, el título y el resumen se quedan como estaban.
            var fix = proposal.Value;
            if (!await editor.ReplaceAsync(fix.BlocksJson))
                return Error.Failure("La IA devolvió un cuerpo que el editor no puede leer. No se ha cambiado nada.");
            _unvisited = fix.UnvisitedLinks;
            if (ApplyTexts is not null) await ApplyTexts(fix.Title, fix.Summary);

            done = $"Corrección aplicada{(fix.Attempts > 1 ? $" tras {fix.Attempts} intentos" : null)}."
                + await ApplyLinkChangesAsync(editor, fix.LinkActions)
                + (fix.RemainingStyleIssues > 0 ? $" Quedan {fix.RemainingStyleIssues} avisos de estilo: puedes volver a corregir." : null)
                + (fix.RemainingErrors.Count > 0 ? $" Queda por resolver: {string.Join(" ", fix.RemainingErrors)}" : null)
                + " Revisa los cambios antes de guardar.";

            _working = "Volviendo a validar…";
            return await ValidateCoreAsync();
        });
        if (!IsError) Message = done;
    }

    /// <summary>Los cambios de enlaces que la IA propone y el servidor comprobó se aplican solo si la persona los confirma.</summary>
    private async Task<string> ApplyLinkChangesAsync(BlockEditor editor, IReadOnlyList<ProposedLinkAction> proposed)
    {
        var verified = proposed.Where(a => a.Verified).ToList();
        if (proposed.Count == 0) return string.Empty;
        if (verified.Count == 0) return " La IA propuso cambios de enlaces, pero no se pudo comprobar ninguno: no se ha aplicado ninguno.";

        var list = string.Join("; ", verified.Select(a => a.Type == "replace" ? $"sustituir {a.Url} por {a.Replacement}" : $"quitar {a.Url}"));
        var ask = $"La IA propone {(verified.Count == 1 ? "un cambio" : $"{verified.Count} cambios")} de enlaces, ya comprobados: {list}. ¿Aplicarlos?";
        if (!await ConfirmAsync(ask, "Aplicar", "warning")) return " No se han aplicado los cambios de enlaces.";

        var actions = verified.Select(a => new LinkActionInput(a.Type, a.Url, a.Replacement)).ToList();
        var before = await editor.ReadAsync();
        var result = await ApplyLinks.HandleAsync(new ApplyLinkActionsCommand(before, actions, true, BaseUri));
        if (result.IsFailure) return $" No se han aplicado los cambios de enlaces: {result.Error!.Message}";
        if (result.Value.Applied > 0 && await editor.ReadAsync() != before)
            return " No se han aplicado los cambios de enlaces porque has seguido escribiendo.";
        if (result.Value.Applied > 0 && !await editor.ReplaceAsync(result.Value.BlocksJson))
            return " El editor no pudo leer el cuerpo con los enlaces cambiados: no se han aplicado.";

        return $" Enlaces cambiados: {result.Value.Applied}; sin cambiar: {result.Value.Skipped}.";
    }
}
