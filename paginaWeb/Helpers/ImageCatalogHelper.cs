using Application.Common;
using Application.DTOs;
using Application.Mappers;
using Application.Media;
using paginaWeb.Areas.Admin.Models;

namespace paginaWeb.Helpers;

/// <summary>
/// Catálogo de imágenes junto con lo que usa cada una. Lo comparten las ventanas de los formularios
/// y el selector de medios del editor de bloques. El uso lo calcula <see cref="MediaUsageIndex"/>.
/// </summary>
public static class ImageCatalogHelper
{
    /// <summary>Las imágenes más recientes proyectadas al contrato JSON del catálogo.</summary>
    public static async Task<List<ImageCatalogItem>> BuildAsync(
        IQueryHandler<SearchImagesQuery, IReadOnlyList<ImageLibraryItem>> search,
        string? currentArticleId,
        CancellationToken ct = default)
    {
        var result = await search.HandleAsync(new SearchImagesQuery(), ct);
        return result.IsSuccess ? [.. result.Value.Select(item => ToItem(item, currentArticleId))] : [];
    }

    private static ImageCatalogItem ToItem(ImageLibraryItem item, string? currentArticleId)
    {
        var image = item.Image;
        var url = ImageMapper.GetBestUrl(image) ?? image.Variants.FirstOrDefault()?.PublicUrl;
        var article = item.Uses.FirstOrDefault(use => use.Owner == MediaOwner.Articulo);

        return new ImageCatalogItem(
            image.Id,
            image.OriginalFileName,
            // Un texto que es el nombre del archivo no lo escribió nadie: el campo queda vacío y obliga a escribirlo.
            item.MissingAlt ? string.Empty : image.Alt,
            image.OriginalWidth,
            image.OriginalHeight,
            image.UploadedAt.ToString("dd/MM/yyyy"),
            url,
            ImageMapper.GetThumbnailUrl(image) ?? url,
            image.Storage,
            item.Uses.Count > 0,
            article?.OwnerId,
            (article ?? item.Uses.FirstOrDefault())?.Title,
            IsCurrent(item.Uses, image.ArticleId, currentArticleId));
    }

    // Con usos, es del artículo abierto si este la usa; sin usos, si se subió desde él.
    private static bool IsCurrent(IReadOnlyList<MediaUse> uses, string? uploadedFrom, string? currentArticleId) =>
        !string.IsNullOrEmpty(currentArticleId)
        && (uses.Count > 0
            ? uses.Any(use => use.Owner == MediaOwner.Articulo && use.OwnerId == currentArticleId)
            : uploadedFrom == currentArticleId);

    /// <summary>Completa cada imagen con el artículo que la usa. Sin uso, el artículo desde el que se subió no cuenta.</summary>
    public static void ApplyUsage(
        IReadOnlyList<ImageMetadataResponseDto> images, IReadOnlyDictionary<string, IReadOnlyList<MediaUse>> uses)
    {
        foreach (var image in images)
        {
            var article = uses.GetValueOrDefault(image.Id)?.FirstOrDefault(use => use.Owner == MediaOwner.Articulo);
            image.ArticleId = article?.OwnerId;
            image.ArticleTitle = article?.Title;
        }
    }
}
