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

/// <summary>Tarjeta de «Explora por temas»: categoría principal y sus artículos publicados.</summary>
public sealed record TopicViewModel(string Name, string Slug, long ArticleCount);

/// <summary>Panel amarillo numerado de artículos más leídos.</summary>
public sealed record MostReadViewModel(string HeadingId, string Title, IReadOnlyList<PostCardViewModel> Items);
