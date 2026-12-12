using Application.DTOs.ContentBlocks;
using Domain.Entities;
using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace paginaWeb.Helpers;

/// <summary>
/// Helpers de presentación para los bloques editoriales: ids deterministas de
/// encabezados y clases de callout.
/// </summary>
public static class ContentBlockViewHelpers
{
    private static readonly Regex ListLeadRegex = new(
        @"^(?<indent>\s*)(?<lead>[^<>:\r\n]{1,80}):",
        RegexOptions.Compiled);

    public static string HeadingId(string? text, int index)
    {
        var slug = Slugify(text);
        return string.IsNullOrEmpty(slug) ? $"seccion-{index}" : $"seccion-{slug}-{index}";
    }

    /// <summary>
    /// Bloque ante el que va el anuncio interior: la sección (h2) más cercana a la mitad del cuerpo,
    /// nunca la primera. <c>null</c> en artículos con menos de tres secciones.
    /// </summary>
    public static int? AdPosition(IReadOnlyList<ContentBlockDto> blocks)
    {
        var sections = Enumerable.Range(0, blocks.Count)
            .Where(i => blocks[i] is ContentHeadingBlockDto { Level: not 3 })
            .ToList();

        return sections.Count < 3
            ? null
            : sections.Skip(1).MinBy(i => Math.Abs(i - blocks.Count / 2.0));
    }

    private const int MaxAdBlocks = 3;

    /// <summary>
    /// Anuncios del cuerpo. Los bloques «Anuncio» mandan si hay unidades para ellos; si no, valen las
    /// unidades del cuerpo en su posición automática.
    /// </summary>
    public static IReadOnlyDictionary<int, IReadOnlyList<AdUnit>> BodyAds(
        IReadOnlyList<ContentBlockDto> blocks, IReadOnlyList<AdUnit> bodyUnits, IReadOnlyList<AdUnit> blockUnits)
    {
        if (blockUnits.Count > 0 && AdBlocks(blocks) is { Count: > 0 } marked)
            return marked.ToDictionary(i => i, _ => blockUnits);

        return BodyAds(blocks, bodyUnits);
    }

    /// <summary>Bloques «Anuncio» que se pintan: ni al principio, ni al final, ni dos sin contenido entre ellos.</summary>
    private static List<int> AdBlocks(IReadOnlyList<ContentBlockDto> blocks)
    {
        var result = new List<int>();
        var pending = -1;
        var hasContent = false;
        for (var i = 0; i < blocks.Count && result.Count < MaxAdBlocks; i++)
        {
            if (blocks[i] is ContentAdBlockDto)
            {
                if (!hasContent) continue;
                (pending, hasContent) = (i, false);
                continue;
            }

            hasContent = true;
            if (pending >= 0) result.Add(pending);
            pending = -1;
        }

        return result;
    }

    /// <summary>
    /// Unidades del cuerpo según el bloque que las sigue. Sin unidades queda la posición por defecto, vacía,
    /// que solo se ve en desarrollo. Un anuncio nunca cierra el artículo.
    /// </summary>
    public static IReadOnlyDictionary<int, IReadOnlyList<AdUnit>> BodyAds(
        IReadOnlyList<ContentBlockDto> blocks, IReadOnlyList<AdUnit> units)
    {
        var middle = AdPosition(blocks);
        if (units.Count == 0)
            return middle is { } empty ? new Dictionary<int, IReadOnlyList<AdUnit>> { [empty] = [] } : new Dictionary<int, IReadOnlyList<AdUnit>>();

        var paragraphs = Enumerable.Range(0, blocks.Count).Where(i => blocks[i] is ContentParagraphBlockDto).ToList();
        var result = new SortedDictionary<int, IReadOnlyList<AdUnit>>();
        foreach (var unit in units)
        {
            var position = unit.AfterParagraph is { } n
                ? n <= paragraphs.Count && paragraphs[n - 1] + 1 < blocks.Count ? paragraphs[n - 1] + 1 : null
                : middle;
            if (position is not { } at) continue;

            // Un párrafo fijo puede coincidir con la mitad: gana la primera y no se juntan dos anuncios.
            var there = result.GetValueOrDefault(at, []);
            if (!there.Any(unit.SharesDeviceWith)) result[at] = [.. there, unit];
        }

        return result;
    }

    /// <summary>
    /// Destaca el término inicial de un elemento de lista cuando tiene la forma
    /// «Etiqueta: descripción». Se aplica después de sanitizar el HTML, por lo que
    /// la etiqueta generada es segura y el contenido almacenado no se modifica.
    /// </summary>
    public static string HighlightListLead(string? sanitizedHtml)
    {
        if (string.IsNullOrWhiteSpace(sanitizedHtml)) return sanitizedHtml ?? string.Empty;

        var match = ListLeadRegex.Match(sanitizedHtml);
        if (!match.Success) return sanitizedHtml;

        var lead = match.Groups["lead"].Value;
        if (string.IsNullOrWhiteSpace(lead)) return sanitizedHtml;
        if (!lead.Any(char.IsLetter)) return sanitizedHtml;
        if (lead.Contains("http", StringComparison.OrdinalIgnoreCase) ||
            lead.Contains("www.", StringComparison.OrdinalIgnoreCase))
        {
            return sanitizedHtml;
        }

        var indent = match.Groups["indent"].Value;
        var rest = sanitizedHtml[(match.Index + match.Length)..];
        return $"{indent}<span class=\"list-item-lead\">{lead}:</span>{rest}";
    }

    private static string Slugify(string? text)
    {
        if (string.IsNullOrWhiteSpace(text)) return string.Empty;

        var normalized = text.Trim().ToLowerInvariant().Normalize(NormalizationForm.FormD);
        var builder = new StringBuilder(normalized.Length);
        foreach (var rune in normalized)
        {
            if (CharUnicodeInfo.GetUnicodeCategory(rune) != UnicodeCategory.NonSpacingMark)
                builder.Append(rune);
        }

        var value = Regex.Replace(builder.ToString(), @"[^a-z0-9]+", "-");
        return value.Trim('-');
    }

    public static string CalloutClass(string? variant) => variant?.ToLowerInvariant() switch
    {
        "tip" => "callout callout-tip",
        "warning" => "callout callout-warning",
        "success" => "callout callout-success",
        _ => "callout callout-info"
    };
}
