namespace paginaWeb.Helpers;

/// <summary>Variantes de ilustración para los estados vacíos.</summary>
public enum EmptyStateArt
{
    /// <summary>Panel solar con lupa: búsquedas o filtros sin resultados.</summary>
    Search,

    /// <summary>Batería descargada: listados todavía sin contenido.</summary>
    Empty,
}

/// <summary>
/// Ilustraciones SVG propias para los estados vacíos, compartidas por
/// <c>Partials/_EmptyState.cshtml</c> y el componente <c>EmptyState.razor</c>.
/// Son decorativas (aria-hidden): el título del estado vacío da el contexto.
/// </summary>
public static class EnergyIllustrations
{
    private const string Search = """
        <svg class="empty-state__art" viewBox="0 0 160 120" fill="none" aria-hidden="true" focusable="false">
          <ellipse cx="80" cy="108" rx="58" ry="6" fill="#E6EEF8" />
          <circle cx="126" cy="24" r="9" fill="var(--color-accent)" />
          <path d="M126 8v4m0 24v4m-16-16h4m24 0h4m-27.3-11.3l2.8 2.8m17 17l2.8 2.8m0-22.6l-2.8 2.8m-17 17l-2.8 2.8" stroke="var(--color-accent)" stroke-width="2.5" stroke-linecap="round" />
          <path d="M34 44h70l-12 44H22l12-44z" fill="var(--color-brand-900)" />
          <path d="M28 66h70M57.3 44l-12 44M80.7 44l-12 44" stroke="#4A7FC1" stroke-width="1.6" />
          <path d="M57 88v16m-11 0h22" stroke="#546578" stroke-width="3" stroke-linecap="round" />
          <circle cx="110" cy="74" r="15" fill="#FFFFFF" stroke="var(--color-brand-500)" stroke-width="5" />
          <path d="M121 85l11 11" stroke="var(--color-brand-500)" stroke-width="7" stroke-linecap="round" />
        </svg>
        """;

    private const string Empty = """
        <svg class="empty-state__art" viewBox="0 0 160 120" fill="none" aria-hidden="true" focusable="false">
          <ellipse cx="80" cy="108" rx="58" ry="6" fill="#E6EEF8" />
          <rect x="28" y="44" width="92" height="50" rx="11" fill="#FFFFFF" stroke="var(--color-brand-900)" stroke-width="5" />
          <rect x="122" y="59" width="9" height="20" rx="3" fill="var(--color-brand-900)" />
          <rect x="39" y="55" width="14" height="28" rx="3" fill="#F2A900" />
          <rect x="58" y="55" width="14" height="28" rx="3" stroke="#C9D3E0" stroke-width="2" stroke-dasharray="4 3" />
          <rect x="77" y="55" width="14" height="28" rx="3" stroke="#C9D3E0" stroke-width="2" stroke-dasharray="4 3" />
          <rect x="96" y="55" width="14" height="28" rx="3" stroke="#C9D3E0" stroke-width="2" stroke-dasharray="4 3" />
          <path d="M88 6L74 26h10l-4 14 16-21H86l2-13z" fill="var(--color-accent)" stroke="var(--color-brand-900)" stroke-width="2" stroke-linejoin="round" />
        </svg>
        """;

    /// <summary>Marcado SVG completo de la ilustración.</summary>
    public static string Markup(EmptyStateArt art) => art == EmptyStateArt.Search ? Search : Empty;
}
