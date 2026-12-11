using System.ComponentModel.DataAnnotations;
using Application.DTOs.ContentBlocks;
using Domain.Content;

namespace Application.DTOs;

/// <summary>DTO de entrada para crear o editar una pagina informativa institucional.</summary>
public class PageDto
{
    [Required(ErrorMessage = "El titulo es obligatorio.")]
    [StringLength(ContentLimits.PageTitleMax, MinimumLength = ContentLimits.PageTitleMin)]
    public string Title { get; set; } = string.Empty;

    [Required(ErrorMessage = "El slug es obligatorio.")]
    public string Slug { get; set; } = string.Empty;

    /// <summary>Cuerpo estructurado; el servicio lo valida y sanitiza.</summary>
    public List<ContentBlockDto> Blocks { get; set; } = [];

    /// <summary>Texto breve que aparece bajo el título en la cabecera de la página pública.</summary>
    [StringLength(ContentLimits.PageSubtitleMax)]
    public string Subtitle { get; set; } = string.Empty;

    public int Order { get; set; } = 0;
    public bool ShowInFooter { get; set; } = true;
}
