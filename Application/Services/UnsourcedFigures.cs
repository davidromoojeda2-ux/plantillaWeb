using System.Text.RegularExpressions;
using Application.DTOs.ContentBlocks;

namespace Application.Services;

/// <summary>
/// Bloques con importes, porcentajes o precios por kWh sin ningún enlace a su fuente. A una tabla le vale el enlace del bloque
/// anterior o del siguiente. Es un aviso: un ejemplo o un cálculo propio no necesitan fuente.
/// </summary>
public static class UnsourcedFigures
{
    private static readonly Regex Figure = new(
        @"\d\s*(?:(?:mil|mill[oó]n(?:es)?)\s+(?:de\s+)?)?(?:€|%|c€|(?:EUR|euros?|céntimos?|cts?|por ciento)\b)|€\s*\d", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant | RegexOptions.Compiled);

    public static IReadOnlyList<int> In(IReadOnlyList<ContentBlockDto> blocks) =>
    [
        .. Enumerable.Range(0, blocks.Count).Where(i =>
            HasFigure(blocks[i]) && !HasLink(blocks, i)
            && !(blocks[i] is ContentTableBlockDto && (HasLink(blocks, i - 1) || HasLink(blocks, i + 1))))
    ];

    /// <summary>El aviso, o <c>null</c> si no hay ninguna.</summary>
    public static string? Describe(IReadOnlyList<int> blocks) => blocks.Count switch
    {
        0 => null,
        1 => $"Cifras sin fuente en el bloque {blocks[0] + 1}. Enlaza de dónde salen.",
        _ => $"Cifras sin fuente en los bloques {string.Join(", ", blocks.Select(i => i + 1))}. Enlaza de dónde salen."
    };

    // Solo los bloques que pueden llevar el enlace a la fuente, o tenerlo al lado.
    private static bool HasFigure(ContentBlockDto block) =>
        block is ContentParagraphBlockDto or ContentBulletListBlockDto or ContentOrderedListBlockDto or ContentQuoteBlockDto
            or ContentCalloutBlockDto or ContentTableBlockDto or ContentFaqBlockDto
        && GeneratedArticleText.TextsOf(block).Any(text => Figure.IsMatch(GeneratedArticleText.Plain(text)));

    private static bool HasLink(IReadOnlyList<ContentBlockDto> blocks, int index) =>
        index >= 0 && index < blocks.Count && ArticleFormValidator.LinksOf(blocks[index]).Any();
}
