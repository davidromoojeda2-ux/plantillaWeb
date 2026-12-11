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
    private readonly ISiteSettingsService _siteSettingsService;
    private readonly IQueryHandler<GetMediaUsesQuery, IReadOnlyDictionary<string, IReadOnlyList<MediaUse>>> _uses;
    private readonly IQueryHandler<SearchImagesQuery, IReadOnlyList<ImageLibraryItem>> _search;
    private readonly ICommandHandler<DeleteMediaCommand, IReadOnlyList<MediaDeleteResult>> _delete;

    public ImagenesController(
        IImageService imageService,
        ISiteSettingsService siteSettingsService,
        IQueryHandler<GetMediaUsesQuery, IReadOnlyDictionary<string, IReadOnlyList<MediaUse>>> uses,
        IQueryHandler<SearchImagesQuery, IReadOnlyList<ImageLibraryItem>> search,
        ICommandHandler<DeleteMediaCommand, IReadOnlyList<MediaDeleteResult>> delete)
    {
        _imageService = imageService;
        _siteSettingsService = siteSettingsService;
        _uses = uses;
        _search = search;
        _delete = delete;
    }

    [HttpGet("")]
    [HasPermission(Permission.MediaManage)]
    public async Task<IActionResult> Index(
        int page = 1,
        string? search = null,
        string? storage = null,
        string? articleId = null)
    {
        const int pageSize = 24;
        var (images, totalCount) = await _imageService.GetPagedAsync(page, pageSize, search, storage, articleId);
        var uses = await _uses.HandleAsync(new GetMediaUsesQuery(MediaKind.Image, [.. images.Select(i => i.Id)]), HttpContext.RequestAborted);
        ImageCatalogHelper.ApplyUsage(images, uses.IsSuccess ? uses.Value : new Dictionary<string, IReadOnlyList<MediaUse>>());

        var storageStatus = await _imageService.GetStorageStatusAsync();
        var imageQuality = await _siteSettingsService.GetImageQualityAsync();

        var viewModel = new ImageLibraryViewModel
        {
            Images = images,
            StorageStatus = storageStatus,
            ImageQuality = imageQuality,
            CurrentPage = page,
            PageSize = pageSize,
            TotalCount = totalCount,
            Search = search,
            StorageFilter = storage,
            ArticleFilter = articleId
        };

        return View(viewModel);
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

    [HttpGet("verificar-nombre")]
    public async Task<IActionResult> CheckName(string fileName)
    {
        if (string.IsNullOrWhiteSpace(fileName))
        {
            return Json(new { exists = false, available = true });
        }

        var exists = await _imageService.ExistsByNameAsync(fileName);
        return Json(new
        {
            exists = exists,
            available = !exists,
            fileName = fileName.Trim()
        });
    }

    [HttpPost("subir")]
    [HasPermission(Permission.MediaUpload)]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Upload(
        IFormFile file,
        string? customName,
        string? alt,
        string? articleId)
    {
        if (file is null || file.Length == 0)
        {
            TempData["Error"] = "Selecciona un archivo de imagen válido.";
            return RedirectToAction(nameof(Index));
        }

        try
        {
            var metadata = await ProcessUploadAsync(file, customName, alt, articleId);

            var storageProviderName = metadata.Storage.Equals("r2", StringComparison.OrdinalIgnoreCase) ||
                                      metadata.Storage.Equals("s3", StringComparison.OrdinalIgnoreCase)
                ? "S3 / Cloudflare R2 (Prioritario)"
                : "Almacenamiento Local (Fallback)";

            TempData["Success"] = $"Imagen '{metadata.OriginalFileName}' optimizada con variantes WebP y guardada en {storageProviderName}." +
                                  (!string.IsNullOrEmpty(articleId) ? " Vinculada al artículo." : "");
        }
        catch (ConflictException ex)
        {
            TempData["Error"] = ex.Message;
        }
        catch (DomainValidationException ex)
        {
            TempData["Error"] = ex.Message;
        }
        catch (NotFoundException ex)
        {
            TempData["Error"] = ex.Message;
        }
        catch (ArgumentException ex)
        {
            TempData["Error"] = "Error en el archivo de imagen: " + ex.Message;
        }
        catch (UnsupportedImageFormatException)
        {
            TempData["Error"] = "El archivo proporcionado no es un formato de imagen soportado (JPEG, PNG, WEBP, GIF, BMP, TIFF, AVIF o HEIC).";
        }
        catch (InvalidImageContentException)
        {
            TempData["Error"] = "El archivo de imagen está dañado o su contenido no es válido.";
        }
        catch (Exception ex)
        {
            TempData["Error"] = "Error inesperado al procesar la imagen: " + ex.Message;
        }

        return RedirectToAction(nameof(Index));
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

    [HttpPost("actualizar-alt")]
    [HasPermission(Permission.MediaUpload)]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdateAlt(string id, string alt)
    {
        await _imageService.UpdateAltAsync(id, alt ?? "");
        TempData["Success"] = "Texto alternativo actualizado.";
        return RedirectToAction(nameof(Index));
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

    [HttpPost("eliminar/{id}")]
    [HasPermission(Permission.MediaManage)]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(string id)
    {
        var (status, message) = await DeleteCoreAsync(id);
        if (status == MediaDeleteStatus.Deleted)
            TempData["Success"] = "La imagen y todas sus variantes WebP han sido eliminadas correctamente del almacenamiento y del catálogo.";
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

    private static string ResolveImageErrorMessage(Exception ex) => ex switch
    {
        ConflictException => ex.Message,
        DomainValidationException => ex.Message,
        NotFoundException => ex.Message,
        ArgumentException => "Error en el archivo de imagen: " + ex.Message,
        UnsupportedImageFormatException =>
            "El archivo proporcionado no es un formato de imagen soportado (JPEG, PNG, WEBP, GIF, BMP, TIFF, AVIF o HEIC).",
        InvalidImageContentException =>
            "El archivo de imagen está dañado o su contenido no es válido.",
        _ => "Error inesperado al procesar la imagen: " + ex.Message
    };
}
