using System.Text.RegularExpressions;
using Application.DTOs.ContentBlocks;

namespace Application.Services;

/// <summary>Frases que anuncian el tono del texto («con un tono cercano») y resúmenes que empiezan por una fórmula («Descubre…»).</summary>
public static class ToneLeakDetector
{
    private const RegexOptions Options = RegexOptions.IgnoreCase | RegexOptions.CultureInvariant | RegexOptions.Compiled;
    private const string Styles = "(?:cercan|amigable(?! con\\b)|didáctic|amen|coloquial|conversacional|divulgativ|desenfadad)[oa]?";

    private static readonly Regex Leaks = new(
        $@"\b(?:(?:(?:con|en|de) un (?:tono|estilo|lenguaje|enfoque)|con tono) (?:muy )?(?:\w+ y )?{Styles}"
        + $@"|de (?:forma|manera) (?:\w+ y )?{Styles}"
        + $@"|guía (?:\w+ y )?{Styles})\b", Options);

    private static readonly Regex Opener = new(@"^[\s¿¡«""]*(?<word>descubre|analizamos|aprende|te explicamos)\b", Options);

    public static IReadOnlyList<TextFinding> Find(string? title, string? summary, IReadOnlyList<ContentBlockDto> blocks) =>
        GeneratedArticleText.Sentences(title, summary, blocks, (sentence, _) => Leaks.IsMatch(sentence));

    /// <summary>La fórmula con la que empieza el resumen, o <c>null</c>.</summary>
    public static string? OpenerOf(string? summary) =>
        Opener.Match(summary ?? string.Empty) is { Success: true } match ? match.Groups["word"].Value : null;
}
