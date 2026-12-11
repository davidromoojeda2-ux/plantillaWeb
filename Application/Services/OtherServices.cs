using Domain.Exceptions;
using Domain.Content;
using System.Security.Cryptography;
using System.Text;
using Application.DTOs;
using Application.Exceptions;
using Application.History;
using Application.Interfaces;
using Application.Mappers;
using Application.Redirects;
using Application.Realtime;
using Domain.Entities;

namespace Application.Services;

// ─── Comment Service ──────────────────────────────────────────────────────────

public interface ICommentService
{
    Task<List<CommentResponseDto>> GetApprovedByArticleAsync(string articleId);
    Task<List<CommentResponseDto>> GetPendingAsync();
    Task<List<CommentResponseDto>> GetAllAsync();
    Task<List<CommentResponseDto>> GetByStatusAsync(string? status);
    Task SubmitAsync(CommentSubmissionDto dto, string visitorIp);
    Task ApproveAsync(string id);
    Task RejectAsync(string id);
    Task DeleteAsync(string id);
}

public class CommentService : ICommentService
{
    private readonly ICommentRepository _commentRepo;
    private readonly IVisitorRepository _visitorRepo;
    private readonly ICmsChangePublisher? _changes;

    public CommentService(
        ICommentRepository commentRepo,
        IVisitorRepository visitorRepo,
        ICmsChangePublisher? changes = null)
    {
        _commentRepo = commentRepo;
        _visitorRepo = visitorRepo;
        _changes = changes;
    }

    public async Task<List<CommentResponseDto>> GetApprovedByArticleAsync(string articleId) =>
        CommentMapper.ToDtoList(await _commentRepo.GetByArticleAsync(articleId, CommentStatus.Aprobado));

    public async Task<List<CommentResponseDto>> GetPendingAsync() =>
        CommentMapper.ToDtoList(await _commentRepo.GetPendingAsync());

    public async Task<List<CommentResponseDto>> GetAllAsync() =>
        CommentMapper.ToDtoList(await _commentRepo.GetAllAsync());

    public async Task<List<CommentResponseDto>> GetByStatusAsync(string? status)
    {
        List<Comment> comments;
        if (string.Equals(status, "aprobado", StringComparison.OrdinalIgnoreCase))
            comments = await _commentRepo.GetByStatusAsync(CommentStatus.Aprobado);
        else if (string.Equals(status, "rechazado", StringComparison.OrdinalIgnoreCase))
            comments = await _commentRepo.GetByStatusAsync(CommentStatus.Rechazado);
        else if (string.Equals(status, "todos", StringComparison.OrdinalIgnoreCase))
            comments = await _commentRepo.GetAllAsync();
        else
            comments = await _commentRepo.GetPendingAsync();

        return CommentMapper.ToDtoList(comments);
    }

    public async Task SubmitAsync(CommentSubmissionDto dto, string visitorIp)
    {
        if (!string.IsNullOrWhiteSpace(dto.Trap)) return;

        var ipHash = HashIp(visitorIp);
        var visitor = await _visitorRepo.GetByEmailAsync(dto.Email);
        if (visitor is null)
        {
            visitor = new Visitor { Name = dto.Name, Email = dto.Email, IpHash = ipHash };
            await _visitorRepo.InsertAsync(visitor);
        }

        var comment = CommentMapper.ToEntity(dto, visitor.Id);
        await _commentRepo.InsertAsync(comment);
        _changes?.Publish(CmsModule.Comments, comment.Id, CmsChangeOperation.Created);
    }

    public async Task ApproveAsync(string id)
    {
        await _commentRepo.UpdateStatusAsync(id, CommentStatus.Aprobado);
        _changes?.Publish(CmsModule.Comments, id, CmsChangeOperation.Updated);
    }

    public async Task RejectAsync(string id)
    {
        await _commentRepo.UpdateStatusAsync(id, CommentStatus.Rechazado);
        _changes?.Publish(CmsModule.Comments, id, CmsChangeOperation.Updated);
    }

    public async Task DeleteAsync(string id)
    {
        await _commentRepo.DeleteAsync(id);
        _changes?.Publish(CmsModule.Comments, id, CmsChangeOperation.Deleted);
    }

    private static string HashIp(string ip) =>
        Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(ip)));
}

// ─── Page Service ─────────────────────────────────────────────────────────────

public interface IPageService
{
    Task<List<PageResponseDto>> GetAllAsync();
    Task<List<PageResponseDto>> GetFooterPagesAsync();
    Task<PageResponseDto?> GetBySlugAsync(string slug);
    Task<PageResponseDto?> GetByIdAsync(string id);
    Task<PageResponseDto> CreateAsync(PageDto dto);
    /// <param name="restoredFrom">Versión del historial de la que sale el contenido, si se está restaurando.</param>
    Task<PageResponseDto> UpdateAsync(string id, PageDto dto, int? restoredFrom = null);
    Task DeleteAsync(string id);
}

public class PageService : IPageService
{
    private readonly IInformativePageRepository _repo;
    private readonly ContentBodySanitizer _contentSanitizer;

    private readonly IRedirectRegistrar? _redirects;
    private readonly ContentHistory _history;
    private readonly ICmsChangePublisher? _changes;

    public PageService(
        IInformativePageRepository repo, ContentBodySanitizer contentSanitizer, ContentHistory history,
        IRedirectRegistrar? redirects = null, ICmsChangePublisher? changes = null)
    {
        _changes = changes;
        _history = history;
        _redirects = redirects;
        _repo = repo;
        _contentSanitizer = contentSanitizer;
    }

    public async Task<List<PageResponseDto>> GetAllAsync() =>
        PageMapper.ToDtoList(await _repo.GetAllAsync());

    public async Task<List<PageResponseDto>> GetFooterPagesAsync() =>
        PageMapper.ToDtoList(await _repo.GetFooterPagesAsync());

    public async Task<PageResponseDto?> GetBySlugAsync(string slug)
    {
        var page = await _repo.GetBySlugAsync(slug);
        return page is not null ? PageMapper.ToDto(page) : null;
    }

    public async Task<PageResponseDto?> GetByIdAsync(string id)
    {
        var page = await _repo.GetByIdAsync(id);
        return page is not null ? PageMapper.ToDto(page) : null;
    }

    public async Task<PageResponseDto> CreateAsync(PageDto dto)
    {
        var blocks = _contentSanitizer.Sanitize(dto.Blocks);
        var page = PageMapper.ToEntity(dto, blocks);
        page.ValidarInvariantes();

        if (await _repo.SlugExistsAsync(page.Slug))
            throw new DuplicateSlugException(page.Slug);

        await _repo.InsertAsync(page);
        await _history.RecordAsync(ContentState.Of(page), VersionChange.Creacion);
        _changes?.Publish(CmsModule.Pages, page.Id, CmsChangeOperation.Created);
        return PageMapper.ToDto(page);
    }

    public async Task<PageResponseDto> UpdateAsync(string id, PageDto dto, int? restoredFrom = null)
    {
        var page = await _repo.GetByIdAsync(id)
            ?? throw new NotFoundException("Sección", id);

        var previousSlug = page.Slug;
        var before = ContentState.Of(page);
        var blocks = _contentSanitizer.Sanitize(dto.Blocks);
        PageMapper.ApplyUpdate(page, dto, blocks);

        if (FixedPages.HasFixedAddress(previousSlug) && page.Slug != previousSlug)
            throw new DomainValidationException(
                "La dirección de esta página es fija: el sitio la enlaza siempre.", nameof(InformativePage.Slug));

        page.ValidarInvariantes();

        if (await _repo.SlugExistsAsync(page.Slug, id))
            throw new DuplicateSlugException(page.Slug);

        await _history.KeepAsync(before);
        if (page.Slug != previousSlug && _redirects is not null)
            await _redirects.SlugChangedAsync(PublicPaths.Page(previousSlug), PublicPaths.Page(page.Slug));

        await _repo.UpdateAsync(page);
        await _history.RecordAsync(
            ContentState.Of(page), restoredFrom is null ? VersionChange.Edicion : VersionChange.Restauracion, restoredFrom);
        _changes?.Publish(CmsModule.Pages, page.Id, CmsChangeOperation.Updated);
        return PageMapper.ToDto(page);
    }

    public async Task DeleteAsync(string id)
    {
        var page = await _repo.GetByIdAsync(id)
            ?? throw new NotFoundException("Sección", id);

        if (FixedPages.HasFixedAddress(page.Slug))
            throw new DomainValidationException(
                $"«{page.Title}» no se puede eliminar: el sitio la enlaza siempre. Puedes editar su contenido.");

        await _repo.DeleteAsync(id);
        await _history.DeleteAsync(VersionedContent.Pagina, id);
        _changes?.Publish(CmsModule.Pages, id, CmsChangeOperation.Deleted);
    }
}

