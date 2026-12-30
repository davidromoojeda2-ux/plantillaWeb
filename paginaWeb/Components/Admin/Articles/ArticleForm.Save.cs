using Application.Articles;
using Application.Common;
using Application.DTOs;
using Application.DTOs.ContentBlocks;
using Application.Services;
using Domain.Entities;
using Microsoft.AspNetCore.Components;
using paginaWeb.Helpers;

namespace paginaWeb.Components.Admin.Articles;

/// <summary>Guardar y aprobar el artículo (la parte de <see cref="ArticleForm"/> que habla con los casos de uso).</summary>
public partial class ArticleForm
{
    private ArticleApprovalPanel? _approval;

    // Se frenó una aprobación porque el artículo cambió: el aviso ofrece «Aprobar de todas formas», con lo que haya elegido entonces.
    private bool _approvalBlocked;
    private bool _closed;
    private bool _resync;

    // Lo que el servidor puede devolver cambiado, tal como estaba al enviarlo: si la persona lo cambia mientras tanto, manda lo suyo.
    private (string Status, string Scheduled, ArticleCover Cover, List<string> Documents)? _sent;

    // Documentos que dejan de estar adjuntos porque se quitó su bloque: se dice al guardar.
    private List<string> _droppedDocuments = [];

    private const string AlreadyReviewed = "Otra persona ya revisó este artículo.";

    private Task SaveClickedAsync() => SaveFormAsync();

    private Task OverwriteClickedAsync() => _approvalBlocked && _approval is not null ? ApproveAsync(_approval.Current, overwrite: true) : SaveOverAsync();

    private async Task SaveOverAsync()
    {
        if (await AdoptServerStateAsync()) await OverwriteAsync();
    }

    private Task ApproveClickedAsync(ArticleApprovalPanel.Approval approval) => ApproveAsync(approval, overwrite: false);

    protected override async Task<bool> SaveFormAsync()
    {
        _approvalBlocked = false;
        var created = Id is null;
        var saved = await SaveContentAsync<ArticleResponseDto>(
            async blocks =>
            {
                if (string.IsNullOrWhiteSpace(_authorId))
                    return Error.Validation("Elige quién firma el artículo.", "AuthorId");

                var dto = ToDto(blocks);
                return Id is null
                    ? await CreateArticle.HandleAsync(new CreateArticleCommand(dto))
                    : await UpdateArticle.HandleAsync(new UpdateArticleCommand(Id, dto, ExpectedUpdatedAt: ExpectedVersion));
            },
            created ? "Artículo guardado." : "Artículo actualizado.",
            article => article.UpdatedAt,
            Saved,
            created ? article => DraftKeyAsync("articulo", article.Id) : null);
        if (!saved) return false;

        Message = SavedMessage(_article!, created ? "guardado" : "actualizado") + DroppedNote();
        if (created) Navigation.NavigateTo($"/admin/articulos/editar/{_article!.Id}?creada=true", forceLoad: true);
        else _resync = true;
        return true;
    }

    private ArticleDto ToDto(List<ContentBlockDto> blocks)
    {
        _sent = (_status, _scheduled, _cover, _documentIds);
        // Un documento que solo estaba en el cuerpo se va con su bloque: si no, quedaría como adjunto público sin que nadie lo pida.
        // Los adjuntados a mano se quedan.
        var inBody = DocumentsIn(blocks);
        var kept = _documentIds.Where(id => _handDocumentIds.Contains(id) || !_bodyDocumentIds.Contains(id) || inBody.Contains(id)).ToList();
        _droppedDocuments = [.. _documentIds.Except(kept)];
        return new()
        {
            Title = _title,
            Slug = _slug,
            Summary = _summary,
            Blocks = blocks,
            Author = _options.Authors.FirstOrDefault(a => a.Id == _authorId)?.Name ?? string.Empty,
            AuthorId = _authorId,
            CategoryId = _categoryId,
            SubcategoryId = _subcategoryId,
            Tags = [.. _tags],
            CoverImageId = _cover.ImageId,
            CoverImageUrl = _cover.Url,
            DocumentIds = kept,
            Status = _status,
            ScheduledAt = ScheduledUtc(),
            Experience = _experience
        };
    }

    private string DroppedNote()
    {
        if (_droppedDocuments.Count == 0) return string.Empty;
        var names = _droppedDocuments.Select(id => $"«{_documentsField?.NameOf(id) ?? "Documento"}»").ToList();
        var list = names.Count == 1 ? names[0] : $"{string.Join(", ", names[..^1])} y {names[^1]}";
        return names.Count == 1
            ? $" {list} ya no está en el cuerpo y deja de estar adjunto: si lo quieres al final del artículo, márcalo en «Elegir documentos»."
            : $" {list} ya no están en el cuerpo y dejan de estar adjuntos: si los quieres al final del artículo, márcalos en «Elegir documentos».";
    }

    private DateTime? ScheduledUtc()
    {
        if (_status != nameof(ArticleStatus.Programado)) return null;

        // Sin tocar la fecha, se manda la guardada tal cual: el campo no guarda segundos.
        return _scheduledStored is { } stored && PortalTime.ToInput(stored) == _scheduled ? stored : PortalTime.FromInput(_scheduled);
    }

    /// <summary>El servidor guardó: el formulario refleja el estado nuevo y la marca de versión nueva.</summary>
    private void Saved(ArticleResponseDto saved)
    {
        var (status, scheduled, cover, documents) = (_status, _scheduled, _cover, _documentIds);
        Remember(saved);
        _status = saved.Status;
        if (_sent is not { } sent) return;

        // Lo cambiado mientras se guardaba se queda en pantalla, sin guardar.
        _sent = null;
        if (status != sent.Status) _status = status;
        if (scheduled != sent.Scheduled) _scheduled = scheduled;
        if (cover != sent.Cover) _cover = cover;
        if (!ReferenceEquals(documents, sent.Documents)) _documentIds = documents;
    }

    /// <summary>
    /// Antes de guardar encima de lo que hizo otra persona: el estado, las etiquetas y lo que el formulario no edita son los de
    /// ahora, no los de cuando se abrió. Así, guardar encima cambia el texto sin despublicar ni devolver a revisión. Si la persona
    /// eligió otro estado a propósito, se respeta, salvo que el artículo haya pasado a revisión.
    /// </summary>
    private async Task<bool> AdoptServerStateAsync(bool approving = false)
    {
        Stale = false;
        var forbidden = false;
        var adopted = await PerformAsync(async () =>
        {
            var result = await GetArticle.HandleAsync(new GetArticleForEditQuery(Id!));
            if (result.IsFailure)
            {
                // Al aprobar, que ya no se pueda abrir quiere decir que otra persona lo revisó: un revisor solo edita lo que está en revisión.
                forbidden = result.Error.Type == ErrorType.Forbidden;
                return approving && forbidden ? Error.Conflict($"{AlreadyReviewed} Ya no puedes editarlo.") : result.Error;
            }

            var now = result.Value.Article;
            var (choseStatus, choseDate) = (_status != _savedStatus, _scheduled != PortalTime.ToInput(_scheduledStored));
            // Una dirección que seguía al título no se cambia en algo que otra persona acaba de publicar: ya es pública.
            if (_publishedAt is null && now.PublishedAt is not null && _slug == SlugGenerator.Slugify(_title)) _slug = now.Slug;
            (_article, _review) = (now, result.Value.Review);
            (_savedStatus, _savedSlug, _publishedAt) = (now.Status, now.Slug, now.PublishedAt);
            (_featured, _tags, _scheduledStored) = (now.Featured, [.. now.Tags], now.ScheduledAt);
            if (!choseStatus || InReview) _status = now.Status;
            if (!choseDate) _scheduled = PortalTime.ToInput(now.ScheduledAt);
            return null;
        });
        if (!adopted && approving && forbidden)
        {
            _closed = true;
            SetDirty(false);
        }
        if (!adopted) FocusAfterRender(MessageId);
        return adopted;
    }

    private async Task ApproveAsync(ArticleApprovalPanel.Approval approval, bool overwrite)
    {
        if (Busy || Id is null) return;
        _approvalBlocked = false;
        Stale = false;

        var scheduled = approval.Decision == ApprovalDecision.Schedule ? PortalTime.FromInput(approval.ScheduledAt) : null;
        if (InvalidApproval(approval, scheduled) is { } invalid)
        {
            await SaveAsync<ArticleResponseDto>(() => Task.FromResult<Result<ArticleResponseDto>>(invalid), string.Empty);
            return;
        }

        // Se aprueba lo que se ve en esta pantalla. Lo que falte por guardar se guarda primero, y si eso falla no se aprueba. Cuando
        // otra persona cambió el artículo, se guarda siempre: si no, se publicaría un texto que quien aprueba no ha visto.
        if (overwrite)
        {
            if (!await AdoptServerStateAsync(approving: true)) return;
            if (!InReview)
            {
                await PerformAsync(() => Task.FromResult<Error?>(Error.Conflict(
                    $"{AlreadyReviewed} Mira cómo ha quedado en otra pestaña y, si hace falta, guarda tu versión.")));
                FocusAfterRender(MessageId);
                return;
            }
            if (!await OverwriteAsync()) return;
        }
        else if (Dirty && !await SaveFormAsync())
        {
            return;
        }

        _sent = (_status, _scheduled, _cover, _documentIds);
        var approved = await SaveAsync(
            () => ApproveArticle.HandleAsync(new ApproveArticleCommand(Id, approval.Decision, scheduled, Version)),
            "Artículo aprobado.",
            Saved);
        if (!approved)
        {
            Stale = ErrorFor(SaveStaleField) is not null;
            if (Stale)
            {
                _approvalBlocked = true;
                FocusAfterRender(ConcurrentEditNotice.ElementId);
            }
            return;
        }

        Advance(_article!.UpdatedAt);
        Message = ApprovedMessage(approval.Decision!.Value, _article);

        // Quien aprueba puede dejar de poder editar el artículo (un revisor ya no abre un borrador): se cierra el formulario.
        var actor = await Actors.GetAsync();
        _closed = !ArticleAccess.CanEdit(actor, _article.Status, _article.CreatedById, _article.PublishedAt);
        _resync = !_closed;
        if (_closed) SetDirty(false);
        else FocusAfterRender("saveTop"); // el panel de aprobación desaparece con el foco dentro
    }

    private static Error? InvalidApproval(ArticleApprovalPanel.Approval approval, DateTime? scheduled) => approval.Decision switch
    {
        null => Error.Validation("Elige qué hacer con el artículo: publicarlo, programarlo o dejarlo como borrador.", ApproveArticleCommand.DecisionField),
        ApprovalDecision.Schedule when scheduled is null => Error.Validation("Indica la fecha y hora de publicación.", "ScheduledAt"),
        _ => null
    };

    private static string SavedMessage(ArticleResponseDto article, string verb) => article.Status switch
    {
        nameof(ArticleStatus.Publicado) => $"Artículo {verb} y publicado.",
        nameof(ArticleStatus.Programado) when article.ScheduledAt is { } at => $"Artículo {verb} y programado para el {PortalTime.Display(at)}.",
        nameof(ArticleStatus.EnRevision) => $"Artículo {verb}. Queda en revisión: se publicará cuando alguien lo apruebe.",
        _ => $"Artículo {verb} como borrador."
    };

    private static string ApprovedMessage(ApprovalDecision decision, ArticleResponseDto article) => decision switch
    {
        ApprovalDecision.Publish => "Artículo aprobado y publicado.",
        ApprovalDecision.Schedule when article.ScheduledAt is { } at => $"Artículo aprobado y programado para el {PortalTime.Display(at)}.",
        _ => "Artículo aprobado. Queda como borrador revisado."
    };

    protected override async Task<bool> FocusFirstErrorAsync()
    {
        if (ErrorFor("Title") is not null) await _titleInput.FocusAsync();
        else if (ErrorFor("Slug") is not null && _slugField is not null) await _slugField.FocusAsync();
        else if (ErrorFor("Summary") is not null) await _summaryInput.FocusAsync();
        else if (BodyError is not null) return await base.FocusFirstErrorAsync();
        else if (ErrorFor("AuthorId") is not null) await _authorInput.FocusAsync();
        else if (_statusField is not null && (ErrorFor("Status") is not null || ErrorFor("ScheduledAt") is not null))
            await _statusField.FocusAsync(scheduled: ErrorFor("ScheduledAt") is not null);
        else if (ErrorFor("Experience") is not null) return await Editor!.FocusFieldAsync("experienceSituation");
        else if (ErrorFor("DocumentIds") is not null && _documentsField is not null) await _documentsField.FocusAsync();
        else return false;
        return true;
    }

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        await base.OnAfterRenderAsync(firstRender);
        if (!_resync) return;

        // Con el estado nuevo ya pintado (el desplegable de estado, la fecha), eso es lo guardado: no es un cambio.
        _resync = false;
        try
        {
            var dirty = await Editor!.SettleAsync(VersionStamp);
            if (dirty == Dirty) return;
            SetDirty(dirty);
            StateHasChanged();
        }
        catch (InvalidOperationException)
        {
            // El editor se desmontó mientras tanto: no queda nada que dar por guardado.
        }
    }
}
