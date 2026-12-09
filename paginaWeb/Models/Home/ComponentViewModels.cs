using Application.DTOs;

namespace paginaWeb.Models.Home;

/// <summary>
/// Enlaces de navegación entre las páginas institucionales.
/// Se usa tanto en el panel de escritorio como en el desplegable móvil.
/// </summary>
public sealed record InstitutionalNavViewModel(
    IReadOnlyList<PageResponseDto> Pages,
    string CurrentSlug,
    bool IsMobile);

/// <summary>Encabezado reutilizable de los menús laterales plegables.</summary>
public sealed record CollapsibleMenuHeaderViewModel(string Title);

/// <summary>
/// Contenido compartido de las tarjetas de "Últimas publicaciones" y "Top Más Leídos":
/// categoría, título, fecha y, opcionalmente, el contador de lecturas y la flecha.
/// </summary>
public sealed record EntryCardContentViewModel(
    PostCardViewModel Entry,
    string FallbackMeta,
    bool ShowViews);

/// <summary>Estado vacío ilustrado (listados sin resultados o sin contenido).</summary>
public sealed record EmptyStateViewModel(
    string Title,
    string? Text = null,
    string? ActionText = null,
    string? ActionHref = null,
    paginaWeb.Helpers.EmptyStateArt Art = paginaWeb.Helpers.EmptyStateArt.Empty);

/// <summary>
/// Una tarjeta del mosaico Bento de categorías de la home con su presentación:
/// tamaño, etiqueta superior, texto del enlace y, si procede, lista de subcategorías.
/// </summary>
public sealed record CategoryBentoSlotViewModel(
    CategoryBentoCardViewModel Card,
    string Badge,
    bool IsLarge,
    bool IsPrimary = false,
    string LinkText = "Explorar",
    string? TagsLabel = null);

/// <summary>
/// Rejilla de publicaciones de los listados. Con <paramref name="PrioritizeFirst"/> la primera
/// imagen se carga con prioridad (cuando no hay otra imagen principal por encima).
/// </summary>
public sealed record PostGridViewModel(
    IReadOnlyList<paginaWeb.Models.Category.ArticleCardViewModel> Items,
    bool PrioritizeFirst = true);
