using Application.Common;
using Application.DTOs;
using Application.DTOs.ContentBlocks;

namespace Application.PublicSite;

/// <summary>Todo lo que pinta la página de un artículo publicado.</summary>
public sealed record ArticlePageData(
    ArticleResponseDto Article,
    AuthorDto Author,
    CategoryResponseDto? Category,
    CategoryResponseDto? Subcategory,
    ImageMetadataResponseDto? CoverImage,
    List<CommentResponseDto> Comments,
    List<ArticleResponseDto> Recommended,
    ArticleResponseDto? Previous,
    ArticleResponseDto? Next,
    /// <summary>Variantes de las imágenes de recomendados, adyacentes y cuerpo.</summary>
    Dictionary<string, ImageMetadataResponseDto> Images,
    /// <summary>Documentos adjuntos que no aparecen ya como bloque del cuerpo.</summary>
    List<DocumentResponseDto> Documents,
    /// <summary>Documentos del artículo y de sus bloques, por identificador.</summary>
    Dictionary<string, DocumentResponseDto> BodyDocuments,
    List<string> ShareNetworks);

/// <summary>Página de un artículo publicado. Visitarla suma una lectura después de leerlo.</summary>
public sealed record GetArticlePageQuery(string Slug) : IQuery<ArticlePageData>;

public sealed class GetArticlePageHandler(IPublicContentReader reader) : IQueryHandler<GetArticlePageQuery, ArticlePageData>
{
    public const int RecommendedCount = 3;

    public async Task<Result<ArticlePageData>> HandleAsync(GetArticlePageQuery query, CancellationToken ct = default)
    {
        var article = await reader.GetPublishedArticleAsync(query.Slug, ct);
        if (article is null)
            return Error.NotFound("El artículo no existe o no está publicado.");

        await reader.RegisterArticleViewAsync(article.Id, ct);

        var comments = await reader.GetApprovedCommentsAsync(article.Id, ct);
        var category = !string.IsNullOrEmpty(article.CategoryId)
            ? await reader.GetCategoryByIdAsync(article.CategoryId, ct)
            : null;
        var subcategory = !string.IsNullOrEmpty(article.SubcategoryId)
            ? await reader.GetCategoryByIdAsync(article.SubcategoryId, ct)
            : null;
        // Un artículo sin enlazar todavía con su autor muestra solo el nombre.
        var author = (!string.IsNullOrEmpty(article.AuthorId) ? await reader.GetAuthorAsync(article.AuthorId, ct) : null)
                     ?? new AuthorDto { Name = article.Author };
        var coverImage = !string.IsNullOrEmpty(article.CoverImageId)
            ? await reader.GetImageAsync(article.CoverImageId, ct)
            : null;

        var recommended = await reader.GetRecommendedArticlesAsync(article.Id, article.CategoryId, RecommendedCount, ct);
        var (previous, next) = await reader.GetAdjacentArticlesAsync(article.Id, article.PublishedAt, ct);

        var bodyImageIds = article.Blocks
            .OfType<ContentImageBlockDto>()
            .Select(b => b.ImageId)
            .Where(id => !string.IsNullOrEmpty(id));

        var imageIds = recommended
            .Select(a => a.CoverImageId)
            .Concat([previous?.CoverImageId, next?.CoverImageId])
            .Concat(bodyImageIds)
            .Where(id => !string.IsNullOrEmpty(id))
            .Distinct()
            .ToList();

        var images = imageIds.Count > 0
            ? await reader.GetImagesAsync(imageIds!, ct)
            : new Dictionary<string, ImageMetadataResponseDto>();

        var blockDocumentIds = article.Blocks
            .OfType<ContentDocumentBlockDto>()
            .Select(block => block.DocumentId)
            .Where(id => !string.IsNullOrWhiteSpace(id))
            .Select(id => id!)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();

        var documentIds = article.DocumentIds
            .Concat(blockDocumentIds)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();

        var articleDocuments = documentIds.Count > 0
            ? await reader.GetDocumentsAsync(documentIds, ct)
            : [];
        var documentsById = articleDocuments.ToDictionary(document => document.Id, StringComparer.OrdinalIgnoreCase);
        var blockDocumentIdSet = blockDocumentIds.ToHashSet(StringComparer.OrdinalIgnoreCase);

        var attachedDocuments = article.DocumentIds
            .Where(documentId => !blockDocumentIdSet.Contains(documentId))
            .Select(documentId => documentsById.TryGetValue(documentId, out var document) ? document : null)
            .Where(document => document is not null)
            .Select(document => document!)
            .ToList();

        var chrome = await reader.GetSiteChromeAsync(ct);

        return new ArticlePageData(
            article, author, category, subcategory, coverImage, comments, recommended, previous, next,
            images, attachedDocuments, documentsById, chrome.ShareNetworks);
    }
}
