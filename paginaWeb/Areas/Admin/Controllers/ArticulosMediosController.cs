using Application.Common;
using Application.Exceptions;
using Application.Interfaces;
using Application.Mappers;
using Application.Media;
using Application.Security;
using Domain.Exceptions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using paginaWeb.Helpers;
using paginaWeb.Security;

namespace paginaWeb.Areas.Admin.Controllers;

/// <summary>Subida de imágenes y catálogo de imágenes para el editor de artículos.</summary>
[Area("Admin")]
[Authorize]
[Route("admin/articulos")]
public class ArticulosMediosController : Controller
{
    private readonly IImageService _imageService;
    private readonly IQueryHandler<SearchImagesQuery, IReadOnlyList<ImageLibraryItem>> _search;

    public ArticulosMediosController(
        IImageService imageService,
        IQueryHandler<SearchImagesQuery, IReadOnlyList<ImageLibraryItem>> search)
    {
        _imageService = imageService;
        _search = search;
    }

    /// <summary>Sube una imagen desde el bloque del editor. El texto alternativo lo escribe la persona: se devuelve vacío.</summary>
    [HttpPost("upload-inline")]
    [HasPermission(Permission.MediaUpload)]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> UploadInline(IFormFile file, string? articleId = null)
    {
        if (file is null || file.Length == 0)
            return BadRequest(new { error = "No se ha proporcionado ningún archivo." });

        try
        {
            using var stream = file.OpenReadStream();
            var metadata = await _imageService.ProcessAndStoreDtoAsync(file.FileName, stream, string.Empty, articleId);

            var url = ImageMapper.GetBestUrl(metadata) ?? metadata.Variants.FirstOrDefault()?.PublicUrl;

            return Json(new { id = metadata.Id, url, alt = metadata.Alt });
        }
        catch (ConflictException ex)
        {
            return BadRequest(new { error = ex.Message });
        }
        catch (DomainValidationException ex)
        {
            return BadRequest(new { error = ex.Message });
        }
        catch (UnsupportedImageFormatException ex)
        {
            return BadRequest(new { error = ex.Message });
        }
        catch (InvalidImageContentException ex)
        {
            return BadRequest(new { error = ex.Message });
        }
    }

    [HttpGet("imagenes-disponibles")]
    public async Task<IActionResult> GetAvailableImages(string? currentArticleId = null)
    {
        var result = await ImageCatalogHelper.BuildAsync(_search, currentArticleId, HttpContext.RequestAborted);

        return Json(result);
    }
}
