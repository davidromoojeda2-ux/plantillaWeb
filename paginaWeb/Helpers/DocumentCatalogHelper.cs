using Application.Common;
using Application.DTOs;
using Application.Mappers;
using Application.Media;
using paginaWeb.Areas.Admin.Models;

namespace paginaWeb.Helpers;

/// <summary>
/// Proyecta documentos y lo que los usa al contrato JSON que consumen la biblioteca administrativa y el modal
/// de selección del editor. El uso lo calcula <see cref="MediaUsageIndex"/>.
/// </summary>
public static class DocumentCatalogHelper
{
    public static async Task<List<DocumentCatalogItem>> BuildAsync(
        IQueryHandler<SearchDocumentsQuery, IReadOnlyList<DocumentLibraryItem>> search,
        string? currentArticleId,
        CancellationToken ct = default)
    {
        var result = await search.HandleAsync(new SearchDocumentsQuery(), ct);
        return result.IsSuccess ? [.. result.Value.Select(item => ToItem(item, currentArticleId))] : [];
    }

    private static DocumentCatalogItem ToItem(DocumentLibraryItem item, string? currentArticleId)
    {
        var document = item.Document;
        var article = item.Uses.FirstOrDefault(use => use.Owner == MediaOwner.Articulo);

        return new DocumentCatalogItem(
            document.Id,
            document.DisplayName,
            document.OriginalFileName,
            document.Description,
            document.Extension,
            document.ContentType,
            document.SizeBytes,
            DocumentMapper.FormatSize(document.SizeBytes),
            document.Storage,
            document.IsPublic,
            document.DownloadCount,
            document.UploadedAt.ToString("dd/MM/yyyy"),
            $"/admin/documentos/descargar/{document.Id}",
            item.Uses.Count > 0,
            article?.OwnerId,
            (article ?? item.Uses.FirstOrDefault())?.Title,
            !string.IsNullOrEmpty(currentArticleId)
                && item.Uses.Any(use => use.Owner == MediaOwner.Articulo && use.OwnerId == currentArticleId));
    }

    /// <summary>Completa cada documento con el artículo que lo usa.</summary>
    public static void ApplyUsage(
        IReadOnlyList<DocumentResponseDto> documents, IReadOnlyDictionary<string, IReadOnlyList<MediaUse>> uses)
    {
        foreach (var document in documents)
        {
            var article = uses.GetValueOrDefault(document.Id)?.FirstOrDefault(use => use.Owner == MediaOwner.Articulo);
            document.ArticleId = article?.OwnerId;
            document.ArticleTitle = article?.Title;
        }
    }
}
