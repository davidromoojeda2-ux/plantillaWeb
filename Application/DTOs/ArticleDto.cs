using System.ComponentModel.DataAnnotations;
using Application.DTOs.ContentBlocks;
using Domain.Content;

namespace Application.DTOs;

/// <summary>DTO de entrada para crear o editar un articulo editorial.</summary>
public class ArticleDto
{
    [Required(ErrorMessage = "El título es obligatorio.")]
    [StringLength(ContentLimits.ArticleTitleMax, MinimumLength = ContentLimits.ArticleTitleMin, ErrorMessage = "El título debe tener entre {2} y {1} caracteres.")]
    public string Title { get; set; } = string.Empty;

    [Required(ErrorMessage = "El slug es obligatorio.")]
    [StringLength(ContentLimits.SlugMax, ErrorMessage = "El slug no puede superar los {1} caracteres.")]
    public string Slug { get; set; } = string.Empty;

    [Required(ErrorMessage = "El resumen es obligatorio.")]
    [StringLength(ContentLimits.ArticleSummaryMax, MinimumLength = ContentLimits.ArticleSummaryMin, ErrorMessage = "El resumen debe tener entre {2} y {1} caracteres.")]
    public string Summary { get; set; } = string.Empty;

    /// <summary>Cuerpo estructurado; el servicio lo valida y sanitiza.</summary>
    public List<ContentBlockDto> Blocks { get; set; } = [];

    [Required(ErrorMessage = "El autor es obligatorio.")]
    public string Author { get; set; } = string.Empty;

    /// <summary>Autor que firma; al guardar, <see cref="Author"/> toma su nombre.</summary>
    public string? AuthorId { get; set; }

    public string? CategoryId { get; set; }
    public string? SubcategoryId { get; set; }
    public List<string> Tags { get; set; } = [];
    public string? CoverImageId { get; set; }
    public string? CoverImageUrl { get; set; }
    public List<string> ImageIds { get; set; } = [];
    public List<string> DocumentIds { get; set; } = [];
    /// <summary>Destacado en la portada del sitio. Sin valor, se conserva el que tenga el artículo; uno nuevo no va destacado.</summary>
    public bool? Featured { get; set; }

    /// <summary>"Borrador", "Programado" o "Publicado"</summary>
    public string Status { get; set; } = "Borrador";

    /// <summary>Fecha/hora de publicación cuando el estado es "Programado".</summary>
    public DateTime? ScheduledAt { get; set; }

    /// <summary>Caso real que aporta una persona. Privado. Sin valor, el artículo se queda sin material.</summary>
    public ExperienceMaterialDto? Experience { get; set; }
}
