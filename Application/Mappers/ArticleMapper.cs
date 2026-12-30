using Application.DTOs;
using Domain.Content;
using Domain.ContentBlocks;
using Domain.Entities;

namespace Application.Mappers;

/// <summary>
/// Convierte entre Article (entidad Domain) y los DTOs de articulo.
/// </summary>
public static class ArticleMapper
{
    /// <summary>
    /// Crea la entidad con el contenido del DTO. El estado queda en borrador: el caso de uso aplica
    /// después la transición pedida (publicar, programar o enviar a revisión).
    /// </summary>
    public static Article ToEntity(ArticleDto dto, IReadOnlyList<ContentBlock> blocks)
    {
        return new Article
        {
            Title = dto.Title.Trim(),
            Slug = dto.Slug.Trim().ToLowerInvariant(),
            Summary = dto.Summary.Trim(),
            Blocks = [.. blocks],
            SchemaVersion = ContentLimits.CurrentSchemaVersion,
            Author = dto.Author.Trim(),
            AuthorId = NullIfEmpty(dto.AuthorId),
            CategoryId = NullIfEmpty(dto.CategoryId),
            SubcategoryId = NullIfEmpty(dto.SubcategoryId),
            Tags = dto.Tags.Select(t => t.Trim()).Where(t => t.Length > 0).ToList(),
            CoverImageId = NullIfEmpty(dto.CoverImageId),
            CoverImageUrl = NullIfEmpty(dto.CoverImageUrl),
            ImageIds = DeriveImageIds(dto.CoverImageId, blocks),
            DocumentIds = MergeDocumentIds(dto.DocumentIds, blocks),
            Featured = dto.Featured ?? false,
            Experience = ExperienceMapper.ToEntity(dto.Experience)
        };
    }

    /// <summary>Copia el contenido editable del DTO. El estado lo cambia el caso de uso con las transiciones.</summary>
    public static Article ApplyUpdate(Article existing, ArticleDto dto, IReadOnlyList<ContentBlock> blocks)
    {
        existing.Title = dto.Title.Trim();
        existing.Slug = dto.Slug.Trim().ToLowerInvariant();
        existing.Summary = dto.Summary.Trim();
        existing.Blocks = [.. blocks];
        existing.SchemaVersion = ContentLimits.CurrentSchemaVersion;
        existing.Author = dto.Author.Trim();
        existing.AuthorId = NullIfEmpty(dto.AuthorId);
        existing.CategoryId = NullIfEmpty(dto.CategoryId);
        existing.SubcategoryId = NullIfEmpty(dto.SubcategoryId);
        existing.Tags = dto.Tags.Select(t => t.Trim()).Where(t => t.Length > 0).ToList();
        existing.CoverImageId = NullIfEmpty(dto.CoverImageId);
        existing.CoverImageUrl = NullIfEmpty(dto.CoverImageUrl);
        existing.ImageIds = DeriveImageIds(dto.CoverImageId, blocks);
        existing.DocumentIds = MergeDocumentIds(dto.DocumentIds, blocks);
        existing.Featured = dto.Featured ?? existing.Featured;
        existing.Experience = ExperienceMapper.ToEntity(dto.Experience, existing.Experience);
        existing.UpdatedAt = DateTime.UtcNow;

        return existing;
    }

    public static ArticleResponseDto ToDto(Article article) => new()
    {
        Id = article.Id,
        Title = article.Title,
        Slug = article.Slug,
        Summary = article.Summary,
        Blocks = ContentBlockMapper.ToDtoList(article.Blocks),
        Author = article.Author,
        AuthorId = article.AuthorId,
        CategoryId = article.CategoryId,
        SubcategoryId = article.SubcategoryId,
        Tags = [.. article.Tags],
        CoverImageId = article.CoverImageId,
        CoverImageUrl = article.CoverImageUrl,
        ImageIds = [.. article.ImageIds],
        DocumentIds = [.. article.DocumentIds],
        Featured = article.Featured,
        Status = article.Status.ToString(),
        PublishedAt = article.PublishedAt,
        ScheduledAt = article.ScheduledAt,
        Origin = article.Origin.ToString(),
        ReviewedBy = article.ReviewedBy,
        ReviewedAt = article.ReviewedAt,
        ProposedPublishAt = article.ProposedPublishAt,
        PublishOnApproval = article.PublishOnApproval,
        RequiresReview = article.RequiresReview,
        CreatedById = article.CreatedById,
        CreatedAt = article.CreatedAt,
        UpdatedAt = article.UpdatedAt,
        ViewCount = article.ViewCount,
        ReadingTimeMinutes = article.ReadingTimeMinutes
    };

    public static List<ArticleResponseDto> ToDtoList(IEnumerable<Article> articles) =>
        articles.Select(ToDto).ToList();

    /// <summary>
    /// Imágenes de la biblioteca que usa el artículo: las del cuerpo, en su orden, y la portada. Se calcula en
    /// cada guardado; el DTO no las aporta, así que quitar una imagen del cuerpo la saca de la lista.
    /// </summary>
    private static List<string> DeriveImageIds(string? coverImageId, IEnumerable<ContentBlock> blocks) =>
        blocks.OfType<ContentImageBlock>().Select(block => block.ImageId)
            .Append(coverImageId)
            .Where(id => !string.IsNullOrWhiteSpace(id))
            .Select(id => id!)
            .Distinct()
            .ToList();

    private static List<string> MergeDocumentIds(
        IEnumerable<string>? documentIds,
        IEnumerable<ContentBlock>? blocks) =>
        (documentIds ?? [])
            .Concat(blocks?.OfType<ContentDocumentBlock>().Select(block => block.DocumentId) ?? [])
            .Where(id => !string.IsNullOrWhiteSpace(id))
            .Select(id => id!.Trim())
            .Distinct()
            .ToList();

    /// <summary>El artículo tal como está, listo para cambiar algo y volver a guardarlo.</summary>
    public static ArticleDto ToEditDto(Article article)
    {
        var dto = ToEditDto(ToDto(article));
        dto.Experience = ExperienceMapper.ToDto(article.Experience);
        return dto;
    }

    // Sin el material de experiencia, que ese DTO no lleva: guardarlo así lo borraría.
    private static ArticleDto ToEditDto(ArticleResponseDto article) => new()
    {
        Title = article.Title,
        Slug = article.Slug,
        Summary = article.Summary,
        Blocks = [.. article.Blocks],
        Author = article.Author,
        AuthorId = article.AuthorId,
        CategoryId = article.CategoryId,
        SubcategoryId = article.SubcategoryId,
        Tags = [.. article.Tags],
        CoverImageId = article.CoverImageId,
        CoverImageUrl = article.CoverImageUrl,
        ImageIds = [.. article.ImageIds],
        DocumentIds = [.. article.DocumentIds],
        Featured = article.Featured,
        Status = article.Status,
        ScheduledAt = article.ScheduledAt
    };

    public static ArticleStatus ParseStatus(string? status) =>
        Enum.TryParse<ArticleStatus>(status, ignoreCase: true, out var parsed) && Enum.IsDefined(parsed)
            ? parsed
            : ArticleStatus.Borrador;

    private static string? NullIfEmpty(string? s) =>
        string.IsNullOrWhiteSpace(s) ? null : s;
}
