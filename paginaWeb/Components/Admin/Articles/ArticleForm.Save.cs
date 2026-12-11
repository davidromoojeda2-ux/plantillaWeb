using Application.Articles;
using Application.Common;
using Application.DTOs;
using Application.DTOs.ContentBlocks;
using Domain.Entities;
using Microsoft.AspNetCore.Components;
using paginaWeb.Helpers;

namespace paginaWeb.Components.Admin.Articles;

/// <summary>Guardar y aprobar el artículo (la parte de <see cref="ArticleForm"/> que habla con los casos de uso).</summary>
public partial class ArticleForm
{
    // Una aprobación frenada porque el artículo cambió: «Aprobar de todas formas» la repite sin comprobar la versión.
    private ArticleApprovalPanel.Approval? _blocked;
    private bool _closed;
    private bool _resync;

    private Task SaveClickedAsync() => SaveFormAsync();

    private Task OverwriteClickedAsync() => _blocked is { } approval ? ApproveAsync(approval, overwrite: true) : OverwriteAsync();

    private Task ApproveClickedAsync(ArticleApprovalPanel.Approval approval) => ApproveAsync(approval, overwrite: false);

    protected override async Task<bool> SaveFormAsync()
    {
        _blocked = null;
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
            Saved);
        if (!saved) return false;

        Message = SavedMessage(_article!, created ? "guardado" : "actualizado");
        if (created) Navigation.NavigateTo($"/admin/articulos/editar/{_article!.Id}?creada=true", forceLoad: true);
        else _resync = true;
        return true;
    }

    private ArticleDto ToDto(List<ContentBlockDto> blocks) => new()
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
        DocumentIds = [.. _documentIds],
        Featured = _featured,
        Status = _status,
        ScheduledAt = ScheduledUtc()
    };

    private DateTime? ScheduledUtc()
    {
        if (_status != nameof(ArticleStatus.Programado)) return null;

        // Sin tocar la fecha, se manda la guardada tal cual: el campo no guarda segundos.
        return _scheduledStored is { } stored && PortalTime.ToInput(stored) == _scheduled ? stored : PortalTime.FromInput(_scheduled);
    }

    /// <summary>El servidor guardó: el formulario refleja el estado nuevo y la marca de versión nueva.</summary>
    private void Saved(ArticleResponseDto saved)
    {
        Remember(saved);
        _status = saved.Status;
    }

    private async Task ApproveAsync(ArticleApprovalPanel.Approval approval, bool overwrite)
    {
        if (Busy || Id is null) return;
        _blocked = null;
        Stale = false;

        var scheduled = approval.Decision == ApprovalDecision.Schedule ? PortalTime.FromInput(approval.ScheduledAt) : null;
        if (InvalidApproval(approval, scheduled) is { } invalid)
        {
            await SaveAsync<ArticleResponseDto>(() => Task.FromResult<Result<ArticleResponseDto>>(invalid), string.Empty);
            return;
        }

        // Lo escrito sin guardar no entra en la aprobación: se guarda primero, y si eso falla no se aprueba.
        if (Dirty && !await (overwrite ? OverwriteAsync() : SaveFormAsync())) return;

        var approved = await SaveAsync(
            () => ApproveArticle.HandleAsync(new ApproveArticleCommand(Id, approval.Decision, scheduled, overwrite ? null : Version)),
            "Artículo aprobado.",
            Saved);
        if (!approved)
        {
            Stale = ErrorFor(SaveStaleField) is not null;
            if (Stale)
            {
                _blocked = approval;
                FocusAfterRender(ConcurrentEditNotice.ElementId);
            }
            return;
        }

        Version = _article!.UpdatedAt;
        SetDirty(false);
        Message = ApprovedMessage(approval.Decision!.Value, _article);
        await Editor!.MarkSavedAsync(VersionStamp);

        // Quien aprueba puede dejar de poder editar el artículo (un revisor ya no abre un borrador): se cierra el formulario.
        var actor = await Actors.GetAsync();
        _closed = !ArticleAccess.CanEdit(actor, _article.Status, _article.CreatedById, _article.PublishedAt);
        _resync = !_closed;
        if (!_closed) FocusAfterRender("saveTop"); // el panel de aprobación desaparece con el foco dentro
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
            await Editor!.MarkSavedAsync(VersionStamp);
        }
        catch (InvalidOperationException)
        {
            // El editor se desmontó mientras tanto: no queda nada que dar por guardado.
        }
    }
}
