using Application.Common;
using Application.Configuration;
using Application.DTOs;
using Application.Exceptions;
using Application.Interfaces;
using Application.Mappers;
using Application.Media;
using Application.Security;
using Application.Services;
using Domain.Exceptions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using paginaWeb.Areas.Admin.Models;
using paginaWeb.Helpers;
using paginaWeb.Security;

namespace paginaWeb.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize]
[Route("admin/documentos")]
public class DocumentosController : Controller
{
    private readonly IDocumentService _documentService;
    private readonly IArticleService _articleService;
    private readonly DocumentsOptions _options;
    private readonly IQueryHandler<GetMediaUsesQuery, IReadOnlyDictionary<string, IReadOnlyList<MediaUse>>> _uses;
    private readonly IQueryHandler<SearchDocumentsQuery, IReadOnlyList<DocumentLibraryItem>> _search;
    private readonly ICommandHandler<UpdateDocumentDetailsCommand, DocumentResponseDto> _update;
    private readonly ICommandHandler<DeleteMediaCommand, IReadOnlyList<MediaDeleteResult>> _delete;

    public DocumentosController(
        IDocumentService documentService,
        IArticleService articleService,
        IOptions<DocumentsOptions> options,
        IQueryHandler<GetMediaUsesQuery, IReadOnlyDictionary<string, IReadOnlyList<MediaUse>>> uses,
        IQueryHandler<SearchDocumentsQuery, IReadOnlyList<DocumentLibraryItem>> search,
        ICommandHandler<UpdateDocumentDetailsCommand, DocumentResponseDto> update,
        ICommandHandler<DeleteMediaCommand, IReadOnlyList<MediaDeleteResult>> delete)
    {
        _documentService = documentService;
        _articleService = articleService;
        _options = options.Value;
        _uses = uses;
        _search = search;
        _update = update;
        _delete = delete;
    }

    [HttpGet("")]
    [HasPermission(Permission.MediaManage)]
    public async Task<IActionResult> Index(
        int page = 1,
        string? search = null,
        string? storage = null,
        string? extension = null,
        string? articleId = null)
    {
        const int pageSize = 20;
        var (documents, total) = await _documentService.GetPagedAsync(
            page, pageSize, search, storage, extension, articleId);

        var articles = await _articleService.GetAllAdminAsync(1, 200);
        var uses = await _uses.HandleAsync(new GetMediaUsesQuery(MediaKind.Document, [.. documents.Select(d => d.Id)]), HttpContext.RequestAborted);
        DocumentCatalogHelper.ApplyUsage(documents, uses.IsSuccess ? uses.Value : new Dictionary<string, IReadOnlyList<MediaUse>>());

        var model = new DocumentLibraryViewModel
        {
            Documents = documents,
            Articles = articles,
            AllowedExtensions = _options.NormalizedExtensions().OrderBy(item => item).ToList(),
            CurrentPage = page,
            PageSize = pageSize,
            TotalCount = total,
            Search = search,
            StorageFilter = storage,
            ExtensionFilter = extension,
            ArticleFilter = articleId
        };

        return View(model);
    }

    [HttpGet("listado")]
    public async Task<IActionResult> List(string? currentArticleId = null)
    {
        var result = await DocumentCatalogHelper.BuildAsync(_search, currentArticleId, HttpContext.RequestAborted);

        return Json(result);
    }

    [HttpPost("subir")]
    [HasPermission(Permission.MediaUpload)]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Upload(
        IFormFile file,
        string? displayName,
        string? description,
        bool isPublic = false)
    {
        if (file is null || file.Length == 0)
        {
            TempData["Error"] = "Selecciona un documento válido.";
            return RedirectToAction(nameof(Index));
        }

        try
        {
            var document = await UploadCoreAsync(file, displayName, description, isPublic);
            TempData["Success"] = $"Documento '{document.DisplayName}' guardado correctamente.";
        }
        catch (Exception ex)
        {
            TempData["Error"] = ResolveError(ex);
        }

        return RedirectToAction(nameof(Index));
    }

    [HttpPost("subir-ajax")]
    [HasPermission(Permission.MediaUpload)]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> UploadAjax(
        IFormFile file,
        string? displayName,
        string? description,
        bool isPublic = false)
    {
        if (file is null || file.Length == 0)
            return BadRequest(new { success = false, message = "Selecciona un documento válido." });

        try
        {
            var document = await UploadCoreAsync(file, displayName, description, isPublic);
            return Json(new
            {
                success = true,
                document = new
                {
                    id = document.Id,
                    displayName = document.DisplayName,
                    originalFileName = document.OriginalFileName,
                    description = document.Description,
                    extension = document.Extension,
                    contentType = document.ContentType,
                    sizeBytes = document.SizeBytes,
                    sizeLabel = DocumentMapper.FormatSize(document.SizeBytes),
                    storage = document.Storage,
                    isPublic = document.IsPublic,
                    downloadUrl = $"/admin/documentos/descargar/{document.Id}"
                }
            });
        }
        catch (Exception ex)
        {
            return BadRequest(new { success = false, message = ResolveError(ex) });
        }
    }

    [HttpPost("renombrar")]
    [HasPermission(Permission.MediaManage)]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Rename(string id, string displayName, string? description, bool isPublic = false)
    {
        var result = await _update.HandleAsync(
            new UpdateDocumentDetailsCommand(id, displayName, description, isPublic), HttpContext.RequestAborted);
        if (result.IsFailure)
            return BadRequest(new { success = false, message = result.Error!.Message });

        var document = result.Value;
        return Json(new
        {
            success = true,
            document = new
            {
                id = document.Id,
                displayName = document.DisplayName,
                description = document.Description,
                isPublic = document.IsPublic
            }
        });
    }

    [HttpPost("eliminar/{id}")]
    [HasPermission(Permission.MediaManage)]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(string id)
    {
        var (status, message) = await DeleteCoreAsync(id);
        if (status == MediaDeleteStatus.Deleted)
            TempData["Success"] = "El documento y su archivo asociado han sido eliminados.";
        else
            TempData["Error"] = message;

        return RedirectToAction(nameof(Index));
    }

    [HttpPost("eliminar-ajax/{id}")]
    [HasPermission(Permission.MediaManage)]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteAjax(string id)
    {
        var (status, message) = await DeleteCoreAsync(id);
        return status switch
        {
            MediaDeleteStatus.Deleted => Json(new { success = true }),
            MediaDeleteStatus.InUse => Conflict(new { success = false, message }),
            _ => NotFound(new { success = false, message })
        };
    }

    /// <summary>Una sola regla de borrado: un medio en uso no se borra, desde ninguna pantalla.</summary>
    private async Task<(MediaDeleteStatus Status, string Message)> DeleteCoreAsync(string id)
    {
        var result = await _delete.HandleAsync(new DeleteMediaCommand(MediaKind.Document, [id]), HttpContext.RequestAborted);
        if (result.IsFailure) return (MediaDeleteStatus.NotFound, result.Error!.Message);

        var item = result.Value.Single();
        return item.Status switch
        {
            MediaDeleteStatus.Deleted => (item.Status, string.Empty),
            MediaDeleteStatus.InUse => (item.Status, $"No se puede borrar «{item.Name}»: se usa en {MediaUseText.Describe(item.Uses)}. Quítalo de ahí primero."),
            _ => (item.Status, "El documento no existe.")
        };
    }

    [HttpGet("descargar/{id}")]
    public async Task<IActionResult> Download(string id, CancellationToken ct)
    {
        var document = await _documentService.GetByIdAsync(id, ct);
        if (document is null) return NotFound();

        if (Request.Headers.IfNoneMatch.ToString().Contains(document.Sha256, StringComparison.OrdinalIgnoreCase))
            return StatusCode(StatusCodes.Status304NotModified);

        if (!DocumentDownloadWriter.TryParseRange(
                Request.Headers.Range, document.SizeBytes, out var offset, out var length, out var partial))
        {
            Response.Headers.ContentRange = $"bytes */{document.SizeBytes}";
            return StatusCode(StatusCodes.Status416RangeNotSatisfiable);
        }

        var result = await _documentService.OpenDownloadAsync(
            id,
            requirePublic: false,
            partial ? offset : null,
            partial ? length : null,
            ct);

        if (result is null) return NotFound();

        await DocumentDownloadWriter.WriteAsync(
            Response, result, partial ? offset : null, partial ? length : null, publicCache: false, ct);

        return new EmptyResult();
    }

    private async Task<DocumentResponseDto> UploadCoreAsync(
        IFormFile file,
        string? displayName,
        string? description,
        bool isPublic)
    {
        await using var stream = file.OpenReadStream();
        return await _documentService.UploadAsync(new DocumentUploadRequest
        {
            Content = stream,
            OriginalFileName = file.FileName,
            DisplayName = displayName,
            Description = description,
            IsPublic = isPublic
        });
    }

    private static string ResolveError(Exception ex) => ex switch
    {
        DomainValidationException => ex.Message,
        ConflictException => ex.Message,
        NotFoundException => ex.Message,
        InvalidOperationException => ex.Message,
        _ => "No se pudo procesar el documento: " + ex.Message
    };
}
