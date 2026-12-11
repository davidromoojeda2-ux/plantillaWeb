using Application.PublicSite;

namespace paginaWeb.Models.Home;

// ─── Secciones de la Home ─────────────────────────────────────────────────────
// Son exclusivos de la capa de vista: no alteran DTOs, servicios ni la API.

/// <summary>Encabezado h2 de sección con enlace opcional con flecha o selector de orden.</summary>
public sealed record SectionHeaderViewModel(
    string HeadingId,
    string Title,
    string? Subtitle = null,
    string? LinkText = null,
    string? LinkHref = null,
    SortViewModel? Sort = null);

/// <summary>
/// Selector «Ordenar» de un listado. <paramref name="Action"/> es la dirección sin parámetros y
/// <paramref name="Category"/>, el filtro que hay que conservar.
/// </summary>
public sealed record SortViewModel(string Action, ArticleListOrder Current, string? Category = null);

/// <summary>Barra de filtros bajo el hero de un listado, con el selector de orden opcional.</summary>
public sealed record FilterBarViewModel(string Label, IReadOnlyList<FilterChip> Chips, SortViewModel? Sort = null);

public sealed record FilterChip(string Text, string? Href, bool IsCurrent);

/// <summary>Datos del hero (h1, subtítulo y portadas que se alternan de fondo).</summary>
public sealed record HeroViewModel(
    string Title,
    string Subtitle,
    IReadOnlyList<CardImage> Images);

/// <summary>Tarjeta de «Explora por temas»: categoría principal y sus artículos publicados.</summary>
public sealed record TopicViewModel(string Name, string Slug, long ArticleCount);

/// <summary>Panel amarillo numerado de artículos más leídos.</summary>
public sealed record MostReadViewModel(string HeadingId, string Title, IReadOnlyList<PostCardViewModel> Items);
