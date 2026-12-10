using Application.DTOs;
using Application.DTOs.Automation;
using Application.Interfaces;
using Application.Services;
using Domain.Entities;

namespace Application.Security;

// Envoltorios de los servicios anteriores a ADR-002: comprueban el permiso de cada escritura, llaman al
// servicio y registran la acción. Las lecturas pasan sin más porque también las usa el sitio público.
// Al convertir un servicio en casos de uso, su envoltorio desaparece.

public sealed class GuardedCategoryService(CategoryService inner, AccessGuard guard) : ICategoryService
{
    public Task<List<CategoryResponseDto>> GetAllAsync() => inner.GetAllAsync();
    public Task<CategoryResponseDto?> GetByIdAsync(string id) => inner.GetByIdAsync(id);
    public Task<CategoryResponseDto?> GetBySlugAsync(string slug) => inner.GetBySlugAsync(slug);
    public Task<List<CategoryResponseDto>> GetFooterSectionsAsync(int take = 4) => inner.GetFooterSectionsAsync(take);
    public Task<Dictionary<string, long>> GetPublishedArticleCountsAsync() => inner.GetPublishedArticleCountsAsync();
    public Task<bool> SlugExistsAsync(string slug, string? excludeId = null) => inner.SlugExistsAsync(slug, excludeId);

    public async Task<CategoryResponseDto> CreateAsync(CategoryDto dto)
    {
        await guard.RequireAsync(Permission.CategoriesManage);
        var created = await inner.CreateAsync(dto);
        await guard.Audit.RecordAsync(AuditAction.CategoryCreated, created.Id, created.Name);
        return created;
    }

    public async Task<CategoryResponseDto> UpdateAsync(string id, CategoryDto dto)
    {
        await guard.RequireAsync(Permission.CategoriesManage);
        var updated = await inner.UpdateAsync(id, dto);
        await guard.Audit.RecordAsync(AuditAction.CategoryUpdated, updated.Id, updated.Name);
        return updated;
    }

    public async Task DeleteAsync(string id)
    {
        await guard.RequireAsync(Permission.CategoriesManage);
        var category = await inner.GetByIdAsync(id);
        await inner.DeleteAsync(id);
        await guard.Audit.RecordAsync(AuditAction.CategoryDeleted, id, category?.Name);
    }
}

public sealed class GuardedPageService(PageService inner, AccessGuard guard) : IPageService
{
    public Task<List<PageResponseDto>> GetAllAsync() => inner.GetAllAsync();
    public Task<List<PageResponseDto>> GetFooterPagesAsync() => inner.GetFooterPagesAsync();
    public Task<PageResponseDto?> GetBySlugAsync(string slug) => inner.GetBySlugAsync(slug);
    public Task<PageResponseDto?> GetByIdAsync(string id) => inner.GetByIdAsync(id);

    public async Task<PageResponseDto> CreateAsync(PageDto dto)
    {
        await guard.RequireAsync(Permission.PagesManage);
        var created = await inner.CreateAsync(dto);
        await guard.Audit.RecordAsync(AuditAction.PageCreated, created.Id, created.Title);
        return created;
    }

    public async Task<PageResponseDto> UpdateAsync(string id, PageDto dto, int? restoredFrom = null)
    {
        await guard.RequireAsync(Permission.PagesManage);
        var updated = await inner.UpdateAsync(id, dto, restoredFrom);
        await guard.Audit.RecordAsync(
            restoredFrom is null ? AuditAction.PageUpdated : AuditAction.VersionRestored, updated.Id, updated.Title);
        return updated;
    }

    public async Task DeleteAsync(string id)
    {
        await guard.RequireAsync(Permission.PagesManage);
        var page = await inner.GetByIdAsync(id);
        await inner.DeleteAsync(id);
        await guard.Audit.RecordAsync(AuditAction.PageDeleted, id, page?.Title);
    }
}

public sealed class GuardedCommentService(CommentService inner, AccessGuard guard) : ICommentService
{
    public Task<List<CommentResponseDto>> GetApprovedByArticleAsync(string articleId) => inner.GetApprovedByArticleAsync(articleId);
    public Task<List<CommentResponseDto>> GetPendingAsync() => inner.GetPendingAsync();
    public Task<List<CommentResponseDto>> GetAllAsync() => inner.GetAllAsync();
    public Task<List<CommentResponseDto>> GetByStatusAsync(string? status) => inner.GetByStatusAsync(status);
    public Task SubmitAsync(CommentSubmissionDto dto, string visitorIp) => inner.SubmitAsync(dto, visitorIp);

    public Task ApproveAsync(string id) => ModerateAsync(id, AuditAction.CommentApproved, inner.ApproveAsync);
    public Task RejectAsync(string id) => ModerateAsync(id, AuditAction.CommentRejected, inner.RejectAsync);
    public Task DeleteAsync(string id) => ModerateAsync(id, AuditAction.CommentDeleted, inner.DeleteAsync);

    private async Task ModerateAsync(string id, AuditAction action, Func<string, Task> moderate)
    {
        await guard.RequireAsync(Permission.CommentsModerate);
        await moderate(id);
        // Sin nombre ni texto: son datos de quien comenta.
        await guard.Audit.RecordAsync(action, id, null);
    }
}

public sealed class GuardedSiteSettingsService(SiteSettingsService inner, AccessGuard guard) : ISiteSettingsService
{
    public Task<SiteSettingsDto> GetAsync() => inner.GetAsync();
    public Task<ImageQualitySettingsDto> GetImageQualityAsync() => inner.GetImageQualityAsync();

    public Task SaveWhatsAppGroupsAsync(IEnumerable<WhatsAppGroupDto>? groups) =>
        SaveAsync("Grupos de WhatsApp", () => inner.SaveWhatsAppGroupsAsync(groups));

    public Task SaveSocialProfilesAsync(IEnumerable<SocialProfileDto>? profiles) =>
        SaveAsync("Perfiles sociales", () => inner.SaveSocialProfilesAsync(profiles));

    public Task SaveShareNetworksAsync(IEnumerable<string>? networks) =>
        SaveAsync("Botones de compartir", () => inner.SaveShareNetworksAsync(networks));

    public Task SaveImageQualityAsync(ImageQualitySettingsDto? settings) =>
        SaveAsync("Calidad de las imágenes", () => inner.SaveImageQualityAsync(settings));

    private async Task SaveAsync(string setting, Func<Task> save)
    {
        await guard.RequireAsync(Permission.SettingsManage);
        await save();
        await guard.Audit.RecordAsync(AuditAction.SettingsChanged, null, setting);
    }
}

public sealed class GuardedAutomationService(ArticleAutomationService inner, AccessGuard guard) : IAutomationService
{
    public Task<AutomationStatusDto> GetStatusAsync(CancellationToken ct = default) => inner.GetStatusAsync(ct);
    public Task<List<AutomationRun>> GetRunsAsync(int skip = 0, int take = 20, CancellationToken ct = default) => inner.GetRunsAsync(skip, take, ct);
    public Task<AutomationRun?> GetRunAsync(string id, CancellationToken ct = default) => inner.GetRunAsync(id, ct);
    public Task<AutomationSettings> GetSettingsAsync(CancellationToken ct = default) => inner.GetSettingsAsync(ct);
    public Task<List<PendingDecisionDto>> GetPendingDecisionsAsync(CancellationToken ct = default) => inner.GetPendingDecisionsAsync(ct);

    public async Task<AutomationRun?> RunOnceAsync(AutomationTrigger trigger, CancellationToken ct = default)
    {
        await guard.RequireAsync(Permission.AutomationRun, ct);
        return await inner.RunOnceAsync(trigger, ct);
    }

    public async Task SaveSettingsAsync(AutomationSettings settings, CancellationToken ct = default)
    {
        await guard.RequireAsync(Permission.AutomationConfigure, ct);
        await inner.SaveSettingsAsync(settings, ct);
        await guard.Audit.RecordAsync(AuditAction.AutomationConfigured, null, null, ct);
    }

    public async Task ResolveDecisionAsync(
        string runId, string decisionId, bool continueCreating, DateTime? scheduledAt = null, CancellationToken ct = default)
    {
        await guard.RequireAsync(Permission.AutomationRun, ct);
        await inner.ResolveDecisionAsync(runId, decisionId, continueCreating, scheduledAt, ct);
        await guard.Audit.RecordAsync(AuditAction.AutomationDecided, runId, continueCreating ? "Continuar" : "Descartar", ct);
    }
}

public sealed class GuardedImageService(IImageService inner, AccessGuard guard) : IImageService
{
    public Task<StorageStatusDto> GetStorageStatusAsync(CancellationToken ct = default) => inner.GetStorageStatusAsync(ct);
    public Task<bool> ExistsByNameAsync(string fileName, CancellationToken ct = default) => inner.ExistsByNameAsync(fileName, ct);
    public Task<(List<ImageMetadataResponseDto> Items, long TotalCount)> GetPagedAsync(
        int page, int pageSize, string? search = null, string? storage = null, string? articleId = null, CancellationToken ct = default) =>
        inner.GetPagedAsync(page, pageSize, search, storage, articleId, ct);
    public Task<List<ImageMetadataResponseDto>> GetAllAsync(int skip = 0, int take = 50) => inner.GetAllAsync(skip, take);
    public Task<ImageMetadataResponseDto?> GetByIdAsync(string id) => inner.GetByIdAsync(id);
    public Task<Dictionary<string, ImageMetadataResponseDto>> GetVariantsDictAsync(IEnumerable<string> ids) => inner.GetVariantsDictAsync(ids);
    public Task<List<ImageMetadataResponseDto>> GetByArticleIdAsync(string articleId) => inner.GetByArticleIdAsync(articleId);

    public async Task<ImageMetadata> ProcessAndStoreAsync(
        string originalFileName, Stream inputStream, string alt, string? articleId = null, string? customName = null, CancellationToken ct = default)
    {
        await guard.RequireAsync(Permission.MediaUpload, ct);
        return await inner.ProcessAndStoreAsync(originalFileName, inputStream, alt, articleId, customName, ct);
    }

    public async Task<ImageMetadataResponseDto> ProcessAndStoreDtoAsync(
        string originalFileName, Stream inputStream, string alt, string? articleId = null, string? customName = null, CancellationToken ct = default)
    {
        await guard.RequireAsync(Permission.MediaUpload, ct);
        return await inner.ProcessAndStoreDtoAsync(originalFileName, inputStream, alt, articleId, customName, ct);
    }

    public async Task UpdateAltAsync(string id, string alt)
    {
        await guard.RequireAsync(Permission.MediaUpload);
        await inner.UpdateAltAsync(id, alt);
    }

    public async Task<ImageMetadataResponseDto> RenameAsync(string id, string newName, CancellationToken ct = default)
    {
        await guard.RequireAsync(Permission.MediaManage, ct);
        return await inner.RenameAsync(id, newName, ct);
    }

    public async Task DeleteByIdAsync(string id, CancellationToken ct = default)
    {
        await guard.RequireAsync(Permission.MediaManage, ct);
        var image = await inner.GetByIdAsync(id);
        await inner.DeleteByIdAsync(id, ct);
        await guard.Audit.RecordAsync(AuditAction.ImageDeleted, id, image?.OriginalFileName, ct);
    }

    public async Task DeleteAsync(ImageMetadata metadata, CancellationToken ct = default)
    {
        await guard.RequireAsync(Permission.MediaManage, ct);
        await inner.DeleteAsync(metadata, ct);
        await guard.Audit.RecordAsync(AuditAction.ImageDeleted, metadata.Id, metadata.OriginalFileName, ct);
    }
}

public sealed class GuardedDocumentService(IDocumentService inner, AccessGuard guard) : IDocumentService
{
    public Task<(List<DocumentResponseDto> Items, long Total)> GetPagedAsync(
        int page, int pageSize, string? search = null, string? storage = null, string? extension = null,
        string? articleFilter = null, CancellationToken ct = default) =>
        inner.GetPagedAsync(page, pageSize, search, storage, extension, articleFilter, ct);
    public Task<List<DocumentResponseDto>> GetAllAsync(int skip = 0, int take = 100, CancellationToken ct = default) => inner.GetAllAsync(skip, take, ct);
    public Task<DocumentResponseDto?> GetByIdAsync(string id, CancellationToken ct = default) => inner.GetByIdAsync(id, ct);
    public Task<List<DocumentResponseDto>> GetByIdsAsync(IEnumerable<string> ids, CancellationToken ct = default) => inner.GetByIdsAsync(ids, ct);
    public Task<bool> CanDownloadPublicAsync(string id, CancellationToken ct = default) => inner.CanDownloadPublicAsync(id, ct);
    public Task<DocumentDownloadResult?> OpenDownloadAsync(
        string id, bool requirePublic, long? offset = null, long? length = null, CancellationToken ct = default) =>
        inner.OpenDownloadAsync(id, requirePublic, offset, length, ct);
    public Task IncrementDownloadCountAsync(string id, CancellationToken ct = default) => inner.IncrementDownloadCountAsync(id, ct);

    public async Task<DocumentResponseDto> UploadAsync(DocumentUploadRequest request, CancellationToken ct = default)
    {
        await guard.RequireAsync(Permission.MediaUpload, ct);
        return await inner.UploadAsync(request, ct);
    }

    public async Task<DocumentResponseDto> UpdateMetadataAsync(
        string id, string displayName, string? description, bool isPublic, CancellationToken ct = default)
    {
        await guard.RequireAsync(Permission.MediaManage, ct);
        return await inner.UpdateMetadataAsync(id, displayName, description, isPublic, ct);
    }

    public async Task DeleteAsync(string id, CancellationToken ct = default)
    {
        await guard.RequireAsync(Permission.MediaManage, ct);
        var document = await inner.GetByIdAsync(id, ct);
        await inner.DeleteAsync(id, ct);
        await guard.Audit.RecordAsync(AuditAction.DocumentDeleted, id, document?.DisplayName, ct);
    }
}
