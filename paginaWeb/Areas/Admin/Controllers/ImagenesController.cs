using Application.Common;
using Application.DTOs;
using Application.Exceptions;
using Application.Interfaces;
using Application.Mappers;
using Application.Media;
using Application.Security;
using Domain.Exceptions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using paginaWeb.Areas.Admin.Models;
using paginaWeb.Helpers;
using paginaWeb.Security;

namespace paginaWeb.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize]
[Route("admin/imagenes")]
public class ImagenesController : Controller
{
    private readonly IImageService _imageService;
    private readonly IQueryHandler<GetMediaUsesQuery, IReadOnlyDictionary<string, IReadOnlyList<MediaUse>>> _uses;
    private readonly IQueryHandler<SearchImagesQuery, IReadOnlyList<ImageLibraryItem>> _search;
    private readonly ICommandHandler<DeleteMediaCommand, IReadOnlyList<MediaDeleteResult>> _delete;
    private readonly ILogger<ImagenesController> _logger;

    public ImagenesController(
        IImageService imageService,
        IQueryHandler<GetMediaUsesQuery, IReadOnlyDictionary<string, IReadOnlyList<MediaUse>>> uses,
        IQueryHandler<SearchImagesQuery, IReadOnlyList<ImageLibraryItem>> search,
        ICommandHandler<DeleteMediaCommand, IReadOnlyList<MediaDeleteResult>> delete,
        ILogger<ImagenesController> logger)
    {
        _imageService = imageService;
        _uses = uses;
        _search = search;
        _delete = delete;
        _logger = logger;
    }

    /// <summary>
    /// Catálogo JSON consumido por el gestor de imágenes (modal reutilizable).
    /// </summary>
    [HttpGet("listado")]
    public async Task<IActionResult> List(string? currentArticleId = null)
    {
        var result = await ImageCatalogHelper.BuildAsync(_search, currentArticleId, HttpContext.RequestAborted);

        return Json(result);
    }

    /// <summary>
    /// Subida desde el modal gestor de imágenes. Devuelve JSON para refrescar la galería sin recargar la página.
    /// </summary>
    [HttpPost("subir-ajax")]
    [HasPermission(Permission.MediaUpload)]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> UploadAjax(
        IFormFile file,
        string? customName,
        string? alt,
        string? articleId)
    {
        if (file is null || file.Length == 0)
        {
            return BadRequest(new { success = false, message = "Selecciona un archivo de imagen válido." });
        }

        try
        {
            var metadata = await ProcessUploadAsync(file, customName, alt, articleId);
            var url = ImageMapper.GetBestUrl(metadata) ?? metadata.Variants.FirstOrDefault()?.PublicUrl;

            return Json(new
            {
                success = true,
                image = new
                {
                    id = metadata.Id,
                    fileName = metadata.OriginalFileName,
                    alt = metadata.Alt,
                    width = metadata.OriginalWidth,
                    height = metadata.OriginalHeight,
                    url,
                    thumbnailUrl = ImageMapper.GetThumbnailUrl(metadata) ?? url,
                    storage = metadata.Storage
                }
            });
        }
        catch (Exception ex)
        {
            return BadRequest(new { success = false, message = ResolveImageErrorMessage(ex) });
        }
    }

    [HttpPost("renombrar")]
    [HasPermission(Permission.MediaManage)]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Rename(string id, string fileName)
    {
        try
        {
            var updated = await _imageService.RenameAsync(id, fileName);
            return Json(new { success = true, fileName = updated.OriginalFileName });
        }
        catch (Exception ex)
        {
            return BadRequest(new { success = false, message = ex.Message });
        }
    }

    [HttpPost("actualizar-alt-ajax")]
    [HasPermission(Permission.MediaUpload)]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdateAltAjax(string id, string alt)
    {
        try
        {
            await _imageService.UpdateAltAsync(id, alt ?? "");
            return Json(new { success = true, alt = alt ?? string.Empty });
        }
        catch (Exception ex)
        {
            return BadRequest(new { success = false, message = ex.Message });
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
        var result = await _delete.HandleAsync(new DeleteMediaCommand(MediaKind.Image, [id]), HttpContext.RequestAborted);
        if (result.IsFailure) return (MediaDeleteStatus.NotFound, result.Error!.Message);

        var item = result.Value.Single();
        return item.Status switch
        {
            MediaDeleteStatus.Deleted => (item.Status, string.Empty),
            MediaDeleteStatus.InUse => (item.Status, $"No se puede borrar «{item.Name}»: se usa en {MediaUseText.Describe(item.Uses)}. Quítala de ahí primero."),
            _ => (item.Status, "La imagen no existe.")
        };
    }

    private async Task<ImageMetadataResponseDto> ProcessUploadAsync(
        IFormFile file,
        string? customName,
        string? alt,
        string? articleId)
    {
        var fileName = !string.IsNullOrWhiteSpace(customName) ? customName.Trim() : file.FileName.Trim();

        // Si el nombre personalizado no tiene extensión, conservar la del archivo subido.
        if (!Path.HasExtension(fileName) && Path.HasExtension(file.FileName))
        {
            fileName += Path.GetExtension(file.FileName);
        }

        using var stream = file.OpenReadStream();
        // Con un artículo abierto solo se anota desde dónde se subió: el artículo se guarda con su formulario.
        return await _imageService.ProcessAndStoreDtoAsync(file.FileName, stream, alt ?? string.Empty, articleId, fileName);
    }

    private string ResolveImageErrorMessage(Exception ex) => ex switch
    {
        ConflictException => ex.Message,
        DomainValidationException => ex.Message,
        NotFoundException => ex.Message,
        ArgumentException => "Error en el archivo de imagen: " + ex.Message,
        UnsupportedImageFormatException =>
            "El archivo proporcionado no es un formato de imagen soportado (JPEG, PNG, WEBP, GIF, BMP, TIFF, AVIF o HEIC).",
        InvalidImageContentException =>
            "El archivo de imagen está dañado o su contenido no es válido.",
        _ => Unexpected(ex)
    };

    // El detalle de un fallo inesperado (MongoDB, almacén) no sale en la respuesta: va al registro.
    private string Unexpected(Exception ex)
    {
        _logger.LogError(ex, "Error inesperado al procesar una imagen subida.");
        return "Error inesperado al procesar la imagen. Inténtalo de nuevo.";
    }
}
