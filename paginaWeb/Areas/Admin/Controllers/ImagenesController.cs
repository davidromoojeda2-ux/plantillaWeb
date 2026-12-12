using Application.Common;
using Application.DTOs;
using Application.Exceptions;
using Application.Interfaces;
using Application.Mappers;
using Application.Security;
using Domain.Exceptions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using paginaWeb.Security;

namespace paginaWeb.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize]
[Route("admin/imagenes")]
public class ImagenesController(IImageService imageService, ILogger<ImagenesController> logger) : Controller
{
    /// <summary>Subida desde la biblioteca de imágenes y el selector. Devuelve JSON; el borrado, el nombre y el texto alternativo van por casos de uso.</summary>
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
        return await imageService.ProcessAndStoreDtoAsync(file.FileName, stream, alt ?? string.Empty, articleId, fileName);
    }

    private string ResolveImageErrorMessage(Exception ex) => ex switch
    {
        ConflictException => ex.Message,
        DomainValidationException => ex.Message,
        NotFoundException => ex.Message,
        ArgumentException argument => "Error en el archivo de imagen: " + argument.PlainMessage(),
        UnsupportedImageFormatException =>
            "El archivo proporcionado no es un formato de imagen soportado (JPEG, PNG, WEBP, GIF, BMP, TIFF, AVIF o HEIC).",
        InvalidImageContentException =>
            "El archivo de imagen está dañado o su contenido no es válido.",
        _ => Unexpected(ex)
    };

    // El detalle de un fallo inesperado (MongoDB, almacén) no sale en la respuesta: va al registro.
    private string Unexpected(Exception ex)
    {
        logger.LogError(ex, "Error inesperado al procesar una imagen subida.");
        return "Error inesperado al procesar la imagen. Inténtalo de nuevo.";
    }
}
