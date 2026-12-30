using Application.Articles;
using Application.Common;
using Application.DTOs;
using Application.Realtime;
using Application.DTOs.ContentBlocks;
using Application.Serialization;
using Domain.Content;
using Domain.Entities;
using Microsoft.AspNetCore.Components;
using paginaWeb.Components.Admin.Media;
using paginaWeb.Helpers;

namespace paginaWeb.Components.Admin.Articles;

/// <summary>Formulario de artículo: el estado de sus campos, la carga y la copia local (el guardado está en <c>ArticleForm.Save.cs</c>).</summary>
public partial class ArticleForm
{
    private ArticleResponseDto? _article;
    private ArticleFormOptions _options = default!;
    private ArticleReview? _review;
    private string? _savedStatus;
    private string _savedSlug = string.Empty;
    private DateTime? _publishedAt;
    private DateTime? _scheduledStored;
    private bool _featured;
    private List<string> _tags = [];
    private string _title = string.Empty;
    private string _slug = string.Empty;
    private string _summary = string.Empty;
    private string _authorId = string.Empty;
    private string? _categoryId;
    private string? _subcategoryId;
    private string _status = nameof(ArticleStatus.Borrador);
    private string _scheduled = string.Empty;
    private ArticleCover _cover = ArticleCover.None;
    private string? _inheritedCover;
    private List<string> _documentIds = [];
    private IReadOnlyCollection<string> _bodyDocumentIds = [];

    // Adjuntados a mano: se quedan aunque también estén en el cuerpo y se quite su bloque. El servidor guarda una sola lista
    // (los del cuerpo y los de a mano), así que al abrir solo se sabe de los que no están en el cuerpo.
    private HashSet<string> _handDocumentIds = [];
    private IReadOnlyList<DocumentResponseDto> _knownDocuments = [];
    private ExperienceMaterialDto _experience = new();
    private string _blocksJson = "[]";
    private string? _draftKey;
    private ElementReference _titleInput;
    private ElementReference _summaryInput;
    private ElementReference _authorInput;
    private SlugField? _slugField;
    private ArticleStatusField? _statusField;
    private ArticleDocumentsField? _documentsField;
    private MediaPicker? _picker;

    /// <summary>Id del artículo que se edita; sin él, se crea uno.</summary>
    [Parameter] public string? Id { get; set; }

    /// <summary>Se llega justo después de crear el artículo: lo dice el mensaje de arriba.</summary>
    [Parameter] public bool Created { get; set; }

    private bool InReview => _savedStatus == nameof(ArticleStatus.EnRevision);

    private string StatusLabel => Id is null ? "Nuevo" : _savedStatus switch
    {
        nameof(ArticleStatus.Publicado) => "Publicado",
        nameof(ArticleStatus.Programado) => "Programado",
        nameof(ArticleStatus.EnRevision) => "En revisión",
        _ => "Borrador"
    };

    /// <summary>
    /// Acción principal de la barra: publicar (o programar, si se eligió fecha) con permiso, o enviar a revisión sin él.
    /// No aparece en un artículo ya publicado ni en revisión: ahí manda «Guardar cambios» o el panel de aprobación.
    /// </summary>
    private (string Label, string Status)? PublishAction =>
        InReview || _savedStatus == nameof(ArticleStatus.Publicado) ? null
        : _options.Permissions.CanPublish
            ? _status == nameof(ArticleStatus.Programado) ? ("Programar", nameof(ArticleStatus.Programado)) : ("Publicar", nameof(ArticleStatus.Publicado))
            : ("Enviar a revisión", nameof(ArticleStatus.EnRevision));

    private Task SaveAsAsync(string status)
    {
        StatusChanged(status);
        return SaveClickedAsync();
    }

    /// <summary>Comprobaciones rápidas de «Antes de publicar»; la revisión completa está debajo.</summary>
    private IEnumerable<(string Label, string Value, bool Ok)> BeforePublish
    {
        get
        {
            var length = PreviewSummary.Trim().Length;
            yield return ($"Resumen de {ContentLimits.ArticleSummaryMin} a {ContentLimits.ArticleSummaryMax}", SummaryInRange ? "Correcto" : $"{length}", SummaryInRange);
            yield return ("Imagen de portada", _cover.Has || !string.IsNullOrWhiteSpace(_inheritedCover) ? "Correcto" : "Falta", _cover.Has || !string.IsNullOrWhiteSpace(_inheritedCover));
            var hasCategory = !string.IsNullOrWhiteSpace(_categoryId) || !string.IsNullOrWhiteSpace(_subcategoryId);
            yield return ("Categoría", hasCategory ? "Correcto" : "Falta", hasCategory);
            var hasAuthor = !string.IsNullOrWhiteSpace(_authorId);
            yield return ("Autoría", hasAuthor ? "Correcto" : "Falta", hasAuthor);
        }
    }

    private string SaveLabel => Id is null ? "Guardar artículo" : "Guardar cambios";

    private bool SummaryInRange => PreviewSummary.Trim().Length is >= ContentLimits.ArticleSummaryMin and <= ContentLimits.ArticleSummaryMax;

    private string SlugHelp => _publishedAt is null
        ? "Sale del título mientras no la cambies. Puedes escribir otra."
        : "Esta dirección ya es pública. Si la cambias, la anterior redirige a la nueva.";

    protected override async Task<Error?> LoadAsync()
    {
        if (Id is null)
        {
            var defaults = await GetDefaults.HandleAsync(new GetArticleFormDefaultsQuery());
            if (defaults.IsFailure) return defaults.Error;
            (_options, _article) = (defaults.Value.Options, new ArticleResponseDto { Status = defaults.Value.Article.Status });
            _authorId = defaults.Value.Article.AuthorId ?? string.Empty;
            _status = defaults.Value.Article.Status;
        }
        else
        {
            var result = await GetArticle.HandleAsync(new GetArticleForEditQuery(Id));
            if (result.IsFailure) return result.Error;
            var form = result.Value;
            (_options, _article, _review, _inheritedCover) = (form.Options, form.Article, form.Review, form.InheritedCoverUrl);
            (_title, _slug, _summary, _authorId) = (_article.Title, _article.Slug, _article.Summary, _article.AuthorId ?? string.Empty);
            (_categoryId, _subcategoryId) = KnownCategories(_article.CategoryId, _article.SubcategoryId);
            _knownDocuments = form.Documents;
            _experience = form.Experience ?? new();
            _blocksJson = ContentBlockJson.Serialize(_article.Blocks);
            _status = _article.Status;
            Version = form.VersionStamp;
            Remember(_article);
        }

        _draftKey = await DraftKeyAsync("articulo", Id);
        return null;
    }

    /// <summary>Lo que guardó el servidor y el formulario no edita ahí mismo: se conserva para volver a mandarlo.</summary>
    private void Remember(ArticleResponseDto saved)
    {
        (_article, _savedStatus, _savedSlug, _publishedAt) = (saved, saved.Id is { Length: > 0 } ? saved.Status : null, saved.Slug, saved.PublishedAt);
        (_featured, _tags, _scheduledStored) = (saved.Featured, [.. saved.Tags], saved.ScheduledAt);
        _scheduled = PortalTime.ToInput(saved.ScheduledAt);
        _cover = new ArticleCover(saved.CoverImageId, saved.CoverImageUrl);
        _documentIds = [.. saved.DocumentIds];
        _bodyDocumentIds = DocumentsIn(saved.Blocks);
        _handDocumentIds.UnionWith(_documentIds.Where(id => !_bodyDocumentIds.Contains(id)));
    }

    /// <summary>Los que solo vienen de un bloque del cuerpo: no se quitan desde la lista ni salen marcados al elegir.</summary>
    private IReadOnlyCollection<string> BodyOnlyDocuments => [.. _bodyDocumentIds.Where(id => !_handDocumentIds.Contains(id))];

    private static HashSet<string> DocumentsIn(IEnumerable<ContentBlockDto> blocks) =>
        [.. blocks.OfType<ContentDocumentBlockDto>().Select(b => b.DocumentId).OfType<string>()];

    /// <summary>
    /// Lo que ya no existe se queda en blanco, y una subcategoría guardada como categoría se pone donde va. Si solo se borró la
    /// subcategoría, la categoría se conserva.
    /// </summary>
    private (string? Category, string? Subcategory) KnownCategories(string? category, string? subcategory)
    {
        var all = _options.Categories;
        var chosen = all.FirstOrDefault(c => c.Id == subcategory) ?? all.FirstOrDefault(c => c.Id == category);
        return chosen is null ? (null, null)
            : chosen.ParentId is { } parent && all.Any(c => c.Id == parent) ? (parent, chosen.Id)
            : (chosen.Id, null);
    }

    private async Task CategoriesChangedAsync(CmsChangeEvent change)
    {
        // Otra pestaña cambió las categorías: la lista se renueva y lo elegido se conserva si sigue existiendo.
        if (Loading || _article is null) return;
        _options = _options with { Categories = [.. (await CategoryService.GetAllAsync()).OrderBy(c => c.Order)] };
        var before = (_categoryId, _subcategoryId);
        (_categoryId, _subcategoryId) = KnownCategories(_categoryId, _subcategoryId);
        if (before != (_categoryId, _subcategoryId)) MarkFieldsChanged();
    }

    protected override void ApplyDraftFields(BlockEditor.LocalDraft draft)
    {
        var fields = draft.Fields;
        (_typedTitle, _typedSummary) = (null, null);
        if (fields.TryGetValue("title", out var title)) _title = OneLine(title);
        if (fields.TryGetValue("slug", out var slug)) _slug = slug;
        if (fields.TryGetValue("summary", out var summary)) _summary = summary;
        if (fields.TryGetValue("authorId", out var author)) _authorId = _options.Authors.Any(a => a.Id == author) ? author : string.Empty;
        if (fields.TryGetValue("category", out var category) | fields.TryGetValue("subcategory", out var subcategory))
            (_categoryId, _subcategoryId) = KnownCategories(Blank(category), Blank(subcategory));
        ApplyDraftExperience(fields);
        // Si el artículo se guardó o se aprobó después, la copia trae el estado de entonces: recuperarla no puede despublicarlo.
        if (!draft.ServerChanged && !InReview)
        {
            if (fields.TryGetValue("status", out var status) && AllowedStatuses.Contains(status)) _status = status;
            if (fields.TryGetValue("scheduledAt", out var at)) _scheduled = at;
        }
        if (fields.ContainsKey("coverUrl") || fields.ContainsKey("coverImageId"))
            _cover = new ArticleCover(Blank(fields.GetValueOrDefault("coverImageId")), Blank(fields.GetValueOrDefault("coverUrl")));
        if (fields.TryGetValue("documentIds", out var documents))
        {
            _documentIds = [.. documents.Split(',', StringSplitOptions.RemoveEmptyEntries).Where(Domain.Common.EntityId.IsValid)];
            _handDocumentIds.UnionWith(_documentIds.Where(id => !_bodyDocumentIds.Contains(id)));
        }
    }

    private void ApplyDraftExperience(Dictionary<string, string> fields)
    {
        if (!fields.ContainsKey("experienceSituation")) return; // copia anterior a este panel
        _experience = new()
        {
            Situation = fields.GetValueOrDefault("experienceSituation"),
            Problem = fields.GetValueOrDefault("experienceProblem"),
            Diagnosis = fields.GetValueOrDefault("experienceDiagnosis"),
            Solution = fields.GetValueOrDefault("experienceSolution"),
            Outcome = fields.GetValueOrDefault("experienceOutcome"),
            Lesson = fields.GetValueOrDefault("experienceLesson"),
            Origin = Blank(fields.GetValueOrDefault("experienceOrigin")) ?? "propia",
            Attribution = fields.GetValueOrDefault("experienceAttribution"),
            PermissionConfirmed = fields.GetValueOrDefault("experiencePermission") == "true",
            CaseDate = DateOnly.TryParseExact(fields.GetValueOrDefault("experienceDate"), "yyyy-MM-dd", out var date) ? date : null
        };
    }

    private string[] AllowedStatuses => _options.Permissions.CanPublish
        ? [nameof(ArticleStatus.Publicado), nameof(ArticleStatus.Programado), nameof(ArticleStatus.Borrador)]
        : [nameof(ArticleStatus.Borrador), nameof(ArticleStatus.EnRevision)];

    private void TitleChanged(ChangeEventArgs e)
    {
        _title = OneLine(e.Value?.ToString());
        _typedTitle = null;
        MarkFieldsChanged(); // la dirección puede seguir al título
    }

    private void StatusChanged(string status)
    {
        _status = status;
        MarkFieldsChanged(); // la fecha aparece o desaparece con el estado
    }

    // El título es una sola línea aunque se pegue un texto con saltos.
    private static string OneLine(string? text) => (text ?? string.Empty).ReplaceLineEndings(" ").Trim();

    private static string? Blank(string? value) => string.IsNullOrWhiteSpace(value) ? null : value;

    // La subcategoría se vacía al cambiar la categoría sin que la persona la toque: el editor tiene que saberlo para no darla
    // por guardada si eso pasa mientras se guarda.
    private void CategoryChanged(string? id)
    {
        _categoryId = id;
        MarkFieldsChanged();
    }

    private void SubcategoryChanged(string? id)
    {
        _subcategoryId = id;
        MarkFieldsChanged();
    }

    private void CoverChanged(ArticleCover cover)
    {
        _cover = cover;
        MarkFieldsChanged();
    }

    private void DocumentsChanged(IReadOnlyList<string> ids)
    {
        _documentIds = [.. ids];
        _handDocumentIds.IntersectWith(ids);
        MarkFieldsChanged();
    }

    /// <summary>Lo marcado en la biblioteca es lo adjuntado a mano, esté o no también en el cuerpo.</summary>
    private void DocumentsPicked(IReadOnlyList<string> ids) => _handDocumentIds = [.. ids];

    // ── Selector de medios (fuera del <form>) ─────────────────────────────

    private Task<ImageMetadataResponseDto?> PickCoverAsync(string? selectedId) => _picker!.PickImageAsync(selectedId, Id);

    private Task<IReadOnlyList<DocumentResponseDto>?> PickDocumentsAsync(IReadOnlyCollection<string> selected) =>
        _picker!.PickDocumentsAsync(selected, true, Id);

    private async Task<BlockEditor.EditorImage?> PickInlineImageAsync(string? articleId)
    {
        var image = await _picker!.PickImageAsync(null, articleId);
        return image is null ? null : BlockEditor.EditorImage.From(image);
    }

    private async Task<BlockEditor.EditorDocument?> PickInlineDocumentAsync(string? articleId)
    {
        var documents = await _picker!.PickDocumentsAsync([], false, articleId);
        return documents is { Count: > 0 } ? BlockEditor.EditorDocument.From(documents[0]) : null;
    }
}
