using Application.Common;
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
using paginaWeb.Helpers;
using paginaWeb.Security;

namespace paginaWeb.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize]
[Route("admin/documentos")]
public class DocumentosController : Controller
{
    private readonly IDocumentService _documentService;
    private readonly IQueryHandler<SearchDocumentsQuery, IReadOnlyList<DocumentLibraryItem>> _search;
    private readonly ICommandHandler<DeleteMediaCommand, IReadOnlyList<MediaDeleteResult>> _delete;

    public DocumentosController(
        IDocumentService documentService,
        IQueryHandler<SearchDocumentsQuery, IReadOnlyList<DocumentLibraryItem>> search,
        ICommandHandler<DeleteMediaCommand, IReadOnlyList<MediaDeleteResult>> delete)
    {
        _documentService = documentService;
        _search = search;
        _delete = delete;
    }

    [HttpGet("listado")]
    public async Task<IActionResult> List(string? currentArticleId = null)
    {
        var result = await DocumentCatalogHelper.BuildAsync(_search, currentArticleId, HttpContext.RequestAborted);

        return Json(result);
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
