using System.ComponentModel.DataAnnotations;
using Application.Authors;
using Application.DTOs;
using Application.DTOs.ContentBlocks;
using Application.Serialization;
using Domain.Content;
using paginaWeb.Helpers;

namespace paginaWeb.Areas.Admin.Models;

/// <summary>
/// Modelo de presentación (ViewModel) para la creación y edición de artículos en el panel administrativo.
/// Agrupa los datos del artículo, listas fuertemente tipadas de taxonomía e imágenes asociadas.
/// </summary>
public class ArticleFormViewModel
{
    public string? Id { get; set; }

    [Required(ErrorMessage = "El título es obligatorio.")]
    [StringLength(ContentLimits.ArticleTitleMax, MinimumLength = ContentLimits.ArticleTitleMin, ErrorMessage = "El título debe tener entre {2} y {1} caracteres.")]
    public string Title { get; set; } = string.Empty;

    [Required(ErrorMessage = "El slug es obligatorio.")]
    [StringLength(ContentLimits.SlugMax, ErrorMessage = "El slug no puede superar los {1} caracteres.")]
    public string Slug { get; set; } = string.Empty;

    [Required(ErrorMessage = "El resumen es obligatorio.")]
    [StringLength(ContentLimits.ArticleSummaryMax, MinimumLength = ContentLimits.ArticleSummaryMin, ErrorMessage = "El resumen debe tener entre {2} y {1} caracteres.")]
    public string Summary { get; set; } = string.Empty;

    /// <summary>JSON serializado del editor de bloques; se valida en el controlador.</summary>
    [Required(ErrorMessage = "El cuerpo del artículo es obligatorio.")]
    public string BlocksJson { get; set; } = "[]";

    [Required(ErrorMessage = "Elige quién firma el artículo.")]
    public string? AuthorId { get; set; }

    public string? CategoryId { get; set; }

    public string? SubcategoryId { get; set; }

    public List<string> Tags { get; set; } = [];

    public string? CoverImageId { get; set; }

    public string? CoverImageUrl { get; set; }

    /// <summary>Imagen que se enseña en la vista previa cuando no hay URL escrita. No se envía ni se guarda.</summary>
    public string? CoverPreviewUrl { get; set; }

    public List<string> ImageIds { get; set; } = [];

    public List<string> DocumentIds { get; set; } = [];

    public bool Featured { get; set; } = false;

    public string Status { get; set; } = "Publicado";

    /// <summary>Fecha de publicación programada en la hora del portal (campo <c>datetime-local</c>).</summary>
    public DateTime? ScheduledAtLocal { get; set; }

    // ─── Revisión humana del contenido generado con IA (solo lectura) ───────

    public bool RequiresReview { get; set; }

    public bool GeneratedByAi { get; set; }

    public DateTime? ProposedPublishAtLocal { get; set; }

    public bool PublishOnApproval { get; set; }

    public string? ReviewedBy { get; set; }

    public DateTime? ReviewedAtLocal { get; set; }

    // ─── Colecciones Fuertemente Tipadas para la Vista ───────────────────────

    public List<CategoryResponseDto> ParentCategories { get; set; } = [];

    public List<CategoryResponseDto> SubCategories { get; set; } = [];

    public IReadOnlyList<AuthorOption> Authors { get; set; } = [];

    public List<ImageMetadataResponseDto> LinkedImages { get; set; } = [];

    public List<ImageMetadataResponseDto> AvailableImages { get; set; } = [];

    public List<DocumentResponseDto> LinkedDocuments { get; set; } = [];

    public List<DocumentResponseDto> AvailableDocuments { get; set; } = [];

    public ArticleDto ToDto(IReadOnlyList<ContentBlockDto> blocks) => new()
    {
        Title = Title,
        Slug = Slug,
        Summary = Summary,
        Blocks = [.. blocks],
        AuthorId = AuthorId,
        CategoryId = CategoryId,
        SubcategoryId = SubcategoryId,
        Tags = Tags,
        CoverImageId = CoverImageId,
        CoverImageUrl = CoverImageUrl,
        ImageIds = ImageIds,
        DocumentIds = DocumentIds,
        Featured = Featured,
        Status = Status,
        ScheduledAt = ScheduledAtLocal is DateTime scheduled ? PortalTime.ToUtc(scheduled) : null
    };

    public static ArticleFormViewModel FromDto(ArticleResponseDto article, string? coverImageUrl = null) => new()
    {
        Id = article.Id,
        Title = article.Title,
        Slug = article.Slug,
        Summary = article.Summary,
        BlocksJson = ContentBlockJson.Serialize(article.Blocks),
        AuthorId = article.AuthorId,
        CategoryId = article.CategoryId,
        SubcategoryId = article.SubcategoryId,
        Tags = [.. article.Tags],
        CoverImageId = article.CoverImageId,
        CoverImageUrl = article.CoverImageUrl,
        CoverPreviewUrl = coverImageUrl,
        ImageIds = [.. article.ImageIds],
        DocumentIds = [.. article.DocumentIds],
        Featured = article.Featured,
        Status = article.Status,
        ScheduledAtLocal = article.ScheduledAt is DateTime scheduled ? PortalTime.ToPortal(scheduled) : null,
        RequiresReview = article.RequiresReview,
        GeneratedByAi = string.Equals(article.Origin, "Ia", StringComparison.OrdinalIgnoreCase),
        ProposedPublishAtLocal = article.ProposedPublishAt is DateTime proposed ? PortalTime.ToPortal(proposed) : null,
        PublishOnApproval = article.PublishOnApproval,
        ReviewedBy = article.ReviewedBy,
        ReviewedAtLocal = article.ReviewedAt is DateTime reviewed ? PortalTime.ToPortal(reviewed) : null
    };

    public static ArticleFormViewModel FromDto(
        ArticleResponseDto article,
        List<CategoryResponseDto> parentCategories,
        List<CategoryResponseDto> subCategories,
        string? coverImageUrl,
        List<ImageMetadataResponseDto> linkedImages,
        List<ImageMetadataResponseDto> availableImages)
    {
        var vm = FromDto(article, coverImageUrl);
        vm.ParentCategories = parentCategories;
        vm.SubCategories = subCategories;
        vm.LinkedImages = linkedImages;
        vm.AvailableImages = availableImages;
        return vm;
    }
}
