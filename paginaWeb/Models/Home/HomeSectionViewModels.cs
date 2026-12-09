using Application.DTOs;

namespace paginaWeb.Models.Home;

// ─── Secciones de la Home ─────────────────────────────────────────────────────
// Son exclusivos de la capa de vista: no alteran DTOs, servicios ni la API.

/// <summary>Encabezado h2 de sección con enlace opcional con flecha.</summary>
public sealed record SectionHeaderViewModel(
    string HeadingId,
    string Title,
    string? Subtitle = null,
    string? LinkText = null,
    string? LinkHref = null);

/// <summary>Datos del hero (h1, subtítulo y portadas que se alternan de fondo).</summary>
public sealed record HeroViewModel(
    string Title,
    string Subtitle,
    IReadOnlyList<CardImage> Images);

/// <summary>Tarjeta temática del mosaico Bento para la sección de categorías.</summary>
public sealed record CategoryBentoCardViewModel(
    string Name,
    string Slug,
    string? Description,
    bool IsMainCategory,
    string? ParentName,
    string? ParentSlug,
    IReadOnlyList<CategoryResponseDto> Subcategories,
    string? ImageUrl = null,
    string? ImageSrcSet = null);

/// <summary>Sección 'Encuentra el tema de tu interés' estructurada en formato Bento de 2 columnas.</summary>
public sealed record CategorySectionViewModel(
    string Title,
    string Subtitle,
    CategoryBentoCardViewModel? MainCard,
    CategoryBentoCardViewModel? SubCardLeft,
    CategoryBentoCardViewModel? SubCardRightTop,
    CategoryBentoCardViewModel? SubCardRightBottom,
    IReadOnlyList<CategoryResponseDto> AllCategories);

/// <summary>
/// Sección editorial persuasiva con métricas en tiempo real del catálogo (artículos y categorías).
/// </summary>
public sealed record textPersuasivSectionViewModel(
    string Title,
    string HighlightText,
    long TotalArticles,
    int TotalCategories,
    int TotalSubcategories
);
