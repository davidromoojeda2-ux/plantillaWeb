using System.Text.RegularExpressions;
using Domain.ContentBlocks;

namespace Domain.Content;

/// <summary>
/// Marcas de contenido pendiente: <c>[EXPERIENCIA PENDIENTE: …]</c>, <c>[DATO PENDIENTE: …]</c> y
/// <c>[FUENTE PENDIENTE: …]</c>, en mayúsculas y con dos puntos. Van en el propio texto, donde falta algo, y un
/// artículo con alguna no se aprueba, ni se publica, ni se programa. Una marca sin cerrar llega hasta el final del texto.
/// </summary>
public static partial class PendingMarkers
{
    [GeneratedRegex(@"\[\s*(?:EXPERIENCIA|DATO|FUENTE)\s+PENDIENTE\s*:[^\]]*\]?", RegexOptions.CultureInvariant)]
    private static partial Regex Any();

    [GeneratedRegex(@"\[\s*EXPERIENCIA\s+PENDIENTE\s*:[^\]]*\]?", RegexOptions.CultureInvariant)]
    private static partial Regex Experience();

    /// <summary>Marcas de un texto, en orden y tal como están escritas.</summary>
    public static IReadOnlyList<string> In(string? text) => Matches(Any(), text);

    public static IReadOnlyList<string> In(IEnumerable<ContentBlock> blocks) =>
        [.. blocks.SelectMany(ContentBlockText.AllOf).SelectMany(In)];

    /// <summary>El texto es solo una o varias marcas, sin nada más.</summary>
    public static bool IsOnly(string? text) => In(text).Count > 0 && string.IsNullOrWhiteSpace(Without(text!));

    /// <summary>El texto sin sus marcas.</summary>
    public static string Without(string text) => Any().Replace(text, string.Empty);

    /// <summary>Solo las marcas de experiencia pendiente.</summary>
    public static IReadOnlyList<string> ExperienceIn(string? text) => Matches(Experience(), text);

    public static bool IsExperience(string marker) => ExperienceIn(marker).Count > 0;

    private static string[] Matches(Regex pattern, string? text) =>
        string.IsNullOrEmpty(text) ? [] : [.. pattern.Matches(text).Select(m => m.Value)];
}
