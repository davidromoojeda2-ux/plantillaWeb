using System.Text.Json;
using Application.Seo;
using Application.Serialization;
using Microsoft.AspNetCore.Components;

namespace paginaWeb.Components.Admin.Articles;

/// <summary>Lo que el formulario da a los paneles de revisión (validación, SEO y reescritura): leer lo que hay en pantalla y llevar a un campo.</summary>
public partial class ArticleForm
{
    private ArticleValidationPanel? _validation;
    private bool _ready;

    // Lo que se está escribiendo, solo para la vista previa: el campo guarda su valor al salir de él, no en cada tecla,
    // y no se vuelve a pintar con lo escrito (así no se pierden pulsaciones con el circuito lento).
    private string? _typedTitle;
    private string? _typedSummary;

    private string PreviewTitle => _typedTitle ?? _title;

    private string PreviewSummary => _typedSummary ?? _summary;

    private async Task MountedAsync()
    {
        await EditorMountedAsync();
        _ready = true;
    }

    private Task EditedAsync() => _validation?.NoteEditAsync() ?? Task.CompletedTask;

    private void SummaryChanged(ChangeEventArgs e)
    {
        _summary = e.Value?.ToString() ?? string.Empty;
        _typedSummary = null;
    }

    /// <summary>Lo que hay en pantalla, también lo que se está escribiendo en el título o el resumen.</summary>
    private async Task<ArticleSnapshot?> ReadSnapshotAsync()
    {
        if (Editor is null) return null;
        try
        {
            var author = _options.Authors.FirstOrDefault(a => a.Id == _authorId)?.Name ?? string.Empty;
            return new ArticleSnapshot(
                OneLine(PreviewTitle), PreviewSummary, _slug, author, _categoryId ?? _subcategoryId, _cover.Url, _status, await Editor.ReadAsync(),
                _experience);
        }
        catch (InvalidOperationException)
        {
            return null; // el editor aún no está montado
        }
    }

    private async Task<ArticleSeoDraft?> SeoDraftAsync()
    {
        if (await ReadSnapshotAsync() is not { } snapshot) return null;
        try
        {
            var blocks = ContentBlockJson.Deserialize(snapshot.BlocksJson, Editor!.MaxJsonBytes);
            return new ArticleSeoDraft(
                snapshot.Title, snapshot.Summary, snapshot.Slug, snapshot.CategoryId, _cover.ImageId, _cover.Url, blocks, _tags);
        }
        catch (JsonException)
        {
            return null;
        }
    }

    private async Task GoToIssueAsync(SeoIssue issue)
    {
        if (Editor is null || ArticleFieldIds.Of(issue.Field) is not { } field) return;
        try
        {
            await Editor.FocusFieldAsync(field);
        }
        catch (InvalidOperationException)
        {
            // El editor aún no está montado.
        }
    }

    /// <summary>Pone el título y el resumen corregidos por la IA en sus campos, sin guardar: el editor los cuenta como cambios.</summary>
    private Task ApplyTextsAsync(string title, string summary)
    {
        (_title, _summary) = (OneLine(title), summary);
        (_typedTitle, _typedSummary) = (null, null);
        MarkFieldsChanged();
        StateHasChanged();
        return Task.CompletedTask;
    }
}
