using Application.DTOs.ContentBlocks;

namespace Application.DTOs;

/// <summary>DTO de respuesta / lectura de un articulo, incluye campos calculados.</summary>
public class ArticleResponseDto
{
    public string Id { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string Slug { get; set; } = string.Empty;
    public string Summary { get; set; } = string.Empty;
    public List<ContentBlockDto> Blocks { get; set; } = [];
    public string Author { get; set; } = string.Empty;
    public string? AuthorBio { get; set; }
    public string? AuthorAvatarUrl { get; set; }
    public string? AuthorRole { get; set; }
    public string? AuthorSocialUrl { get; set; }
    public string? CategoryId { get; set; }
    public string? SubcategoryId { get; set; }
    public List<string> Tags { get; set; } = [];
    public string? CoverImageId { get; set; }
    public string? CoverImageUrl { get; set; }
    public List<string> ImageIds { get; set; } = [];
    public List<string> DocumentIds { get; set; } = [];
    public bool Featured { get; set; }
    public string Status { get; set; } = string.Empty;
    public DateTime? PublishedAt { get; set; }
    public DateTime? ScheduledAt { get; set; }

    /// <summary>"Manual" o "Ia".</summary>
    public string Origin { get; set; } = "Manual";
    public string? ReviewedBy { get; set; }
    public DateTime? ReviewedAt { get; set; }
    /// <summary>Fecha de publicación propuesta por la automatización.</summary>
    public DateTime? ProposedPublishAt { get; set; }
    /// <summary>La automatización habría publicado el artículo de inmediato.</summary>
    public bool PublishOnApproval { get; set; }
    /// <summary>Generado con IA y todavía sin aprobar.</summary>
    public bool RequiresReview { get; set; }
    /// <summary>Cuenta que lo creó, si se conoce.</summary>
    public string? CreatedById { get; set; }

    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
    public long ViewCount { get; set; }
    public int ReadingTimeMinutes { get; set; }
}
