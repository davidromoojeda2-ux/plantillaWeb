using System.Text.Json;
using Application.DTOs;

namespace paginaWeb.Models;

/// <summary>
/// Decide cuándo añadir a una página legal la información obligatoria de Google AdSense
/// (proveedores externos, cookies publicitarias y enlaces de exclusión).
/// </summary>
/// <remarks>
/// Los textos legales viven en la base de datos y el seed no sobrescribe páginas ya
/// publicadas. Esta sección garantiza que la información exigida por AdSense aparezca
/// en producción, y se oculta sola en cuanto el texto guardado ya menciona AdSense,
/// para no duplicarla.
/// </remarks>
public static class GoogleAdsDisclosure
{
    private static readonly HashSet<string> Slugs = new(StringComparer.OrdinalIgnoreCase)
    {
        "politica-de-privacidad",
        "politica-de-cookies"
    };

    public static bool ShouldShow(PageResponseDto? page)
    {
        if (page is null || !Slugs.Contains(page.Slug)) return false;

        var content = JsonSerializer.Serialize(page.Blocks);
        return !content.Contains("AdSense", StringComparison.OrdinalIgnoreCase);
    }
}
