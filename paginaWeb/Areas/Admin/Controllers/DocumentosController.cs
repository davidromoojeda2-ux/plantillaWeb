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
    private readonly ILogger<DocumentosController> _logger;

    public DocumentosController(
        IDocumentService documentService,
        IQueryHandler<SearchDocumentsQuery, IReadOnlyList<DocumentLibraryItem>> search,
        ILogger<DocumentosController> logger)
    {
        _documentService = documentService;
        _search = search;
        _logger = logger;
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

    private string ResolveError(Exception ex) => ex switch
    {
        DomainValidationException => ex.Message,
        ConflictException => ex.Message,
        NotFoundException => ex.Message,
        InvalidOperationException => ex.Message,
        _ => Unexpected(ex)
    };

    // El detalle de un fallo inesperado (MongoDB, almacén) no sale en la respuesta: va al registro.
    private string Unexpected(Exception ex)
    {
        _logger.LogError(ex, "Error inesperado al procesar un documento subido.");
        return "No se pudo procesar el documento. Inténtalo de nuevo.";
    }
}
