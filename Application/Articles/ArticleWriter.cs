using Application.Common;
using Application.Configuration;
using Application.Content;
using Application.DTOs;
using Application.DTOs.ContentBlocks;
using Application.Interfaces;
using Application.Services;
using Domain.Common;
using Domain.ContentBlocks;
using Domain.Entities;
using Domain.Exceptions;
using Microsoft.Extensions.Options;

namespace Application.Articles;

/// <summary>
/// Reglas compartidas por los casos de uso que escriben artículos: saneado del cuerpo, coherencia de
/// categoría y subcategoría, límite de documentos, campos derivados y elegibilidad para el Hero.
/// </summary>
public sealed class ArticleWriter(
    IArticleRepository articles,
    ICategoryRepository categories,
    ContentBodySanitizer sanitizer,
    IOptions<DocumentsOptions>? documentsOptions = null)
{
    private readonly DocumentsOptions _documents = documentsOptions?.Value ?? new DocumentsOptions();

    public const string HeroWithoutImageMessage =
        "No se puede designar en el Hero: El artículo debe contar con una imagen asignada.";

    public static string HeroLimitMessage =>
        $"Límite alcanzado: El Hero principal solo permite un máximo de {ArticleDisplayLimits.HeroFeaturedLimit} artículos destacados. Debes desmarcar uno antes de designar otro.";

    /// <summary>Sanea los bloques y aplica las reglas previas a construir o actualizar la entidad.</summary>
    public async Task<IReadOnlyList<ContentBlock>> PrepareAsync(ArticleDto dto)
    {
        await EnforceCategoryIntegrityAsync(dto);
        var blocks = sanitizer.Sanitize(dto.Blocks);
        EnforceDocumentLimit(dto.DocumentIds, blocks);
        return blocks;
    }

    public static void ApplyDerivedFields(Article article)
    {
        article.SearchText = article.BuildSearchText();
        article.ReadingTimeMinutes = Article.EstimateReadingTime(article.SearchText);
    }

    /// <summary>Error de validación en el campo <c>Featured</c> si el artículo no puede ir al Hero.</summary>
    public async Task<Error?> CheckHeroEligibilityAsync(
        string? coverImageId, string? coverImageUrl, IEnumerable<ContentBlockDto>? blocks, string? excludeArticleId)
    {
        var hasImage = !string.IsNullOrEmpty(coverImageId)
                       || !string.IsNullOrWhiteSpace(coverImageUrl)
                       || ContentImageResolver.HasImage(blocks);
        if (!hasImage)
            return Error.Validation(HeroWithoutImageMessage, nameof(ArticleDto.Featured));

        var recent = await articles.GetAllAsync(0, 100);
        var featured = recent.Count(a => a.Featured && (excludeArticleId is null || a.Id != excludeArticleId));
        return featured >= ArticleDisplayLimits.HeroFeaturedLimit
            ? Error.Validation(HeroLimitMessage, nameof(ArticleDto.Featured))
            : null;
    }

    public async Task EnsureUniqueSlugAsync(string slug, string? excludeId = null)
    {
        if (await articles.SlugExistsAsync(slug, excludeId))
            throw new Application.Exceptions.DuplicateSlugException(slug);
    }

    private void EnforceDocumentLimit(IEnumerable<string>? documentIds, IEnumerable<ContentBlock>? blocks)
    {
        var normalizedIds = (documentIds ?? [])
            .Concat(blocks?.OfType<ContentDocumentBlock>().Select(block => block.DocumentId) ?? [])
            .Where(id => !string.IsNullOrWhiteSpace(id))
            .Select(id => id!.Trim())
            .Distinct()
            .ToList();

        if (normalizedIds.Count > _documents.MaxPerArticle)
        {
            throw new DomainValidationException(
                $"El artículo no puede tener más de {_documents.MaxPerArticle} documentos adjuntos.",
                nameof(ArticleDto.DocumentIds));
        }

        if (normalizedIds.Any(id => !EntityId.IsValid(id)))
        {
            throw new DomainValidationException(
                "El identificador de documento adjunto no es válido.",
                nameof(ArticleDto.DocumentIds));
        }
    }

    /// <summary>Una subcategoría siempre se guarda con su categoría padre, elija lo que elija el formulario.</summary>
    private async Task EnforceCategoryIntegrityAsync(ArticleDto dto)
    {
        var selectedId = !string.IsNullOrWhiteSpace(dto.SubcategoryId) ? dto.SubcategoryId
            : !string.IsNullOrWhiteSpace(dto.CategoryId) ? dto.CategoryId
            : null;
        if (selectedId is null) return;

        var selected = await categories.GetByIdAsync(selectedId.Trim());
        if (selected is null) return;

        if (!string.IsNullOrWhiteSpace(selected.ParentId))
        {
            dto.CategoryId = selected.ParentId;
            dto.SubcategoryId = selected.Id;
        }
        else
        {
            dto.CategoryId = selected.Id;
            dto.SubcategoryId = null;
        }
    }
}
