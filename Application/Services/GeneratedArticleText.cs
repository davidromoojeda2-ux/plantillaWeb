using System.Net;
using System.Text.RegularExpressions;
using Application.DTOs.Automation;
using Application.DTOs.ContentBlocks;
using Domain.Content;

namespace Application.Services;

/// <summary>Una frase señalada, sin HTML, y dónde está («el título», «el bloque 4»).</summary>
/// <param name="BlockIndex">Bloque, empezando en 0; <c>null</c> en el título y el resumen.</param>
public sealed record TextFinding(string Place, string Quote, int? BlockIndex);

/// <summary>El texto visible de un artículo generado, sin HTML y con el sitio donde está. Sin los bloques de código.</summary>
internal static class GeneratedArticleText
{
    private static readonly Regex LineBreak = new(@"<\s*br\b[^>]*>", RegexOptions.IgnoreCase | RegexOptions.NonBacktracking);
    private static readonly Regex Tag = new(@"</?[a-zA-Z][^>]*>", RegexOptions.NonBacktracking);

    private const int MaxQuote = 200;

    public static IEnumerable<(string Place, string Text)> Of(GeneratedArticle article) =>
        Fields(article.Title, article.Summary, article.Blocks ?? []).Select(field => (field.Place, Plain(field.Html)));

    /// <summary>Las frases que cumplen la condición, que recibe la frase y el texto entero del que sale. No mira las marcas pendientes ni el texto de los enlaces: suele ser el título de otra página.</summary>
    public static IReadOnlyList<TextFinding> Sentences(
        string? title, string? summary, IReadOnlyList<ContentBlockDto> blocks, Func<string, string, bool> matches) =>
    [
        .. Fields(title, summary, blocks)
            .Select(field => (field.Place, field.BlockIndex, Text: PendingMarkers.Without(
                Plain(ArticleFormValidator.RemoveAnchors(field.Html, _ => true, keepText: false)))))
            .SelectMany(field => ParagraphText
                .SplitSentences(field.Text)
                .Where(sentence => matches(sentence, field.Text))
                .Select(sentence => new TextFinding(
                    field.Place, sentence.Length <= MaxQuote ? sentence : sentence[..MaxQuote] + "…", field.BlockIndex)))
            .Distinct()
    ];

    public static int CountWords(GeneratedArticle article) => Of(article).Sum(field => ParagraphText.CountWords(field.Text));

    private static IEnumerable<(string Place, int? BlockIndex, string Html)> Fields(
        string? title, string? summary, IReadOnlyList<ContentBlockDto> blocks)
    {
        yield return ("el título", null, title ?? string.Empty);
        yield return ("el resumen", null, summary ?? string.Empty);

        for (var i = 0; i < blocks.Count; i++)
            foreach (var text in TextsOf(blocks[i]))
                if (!string.IsNullOrWhiteSpace(text))
                    yield return ($"el bloque {i + 1}", i, text);
    }

    public static string Plain(string? html) => string.IsNullOrEmpty(html)
        ? string.Empty
        : WebUtility.HtmlDecode(Tag.Replace(LineBreak.Replace(html, " "), string.Empty));

    /// <summary>Marcas pendientes de un bloque, como las ve quien lee: sin su formato.</summary>
    public static IReadOnlyList<string> MarkersOf(ContentBlockDto block) =>
        [.. AllTextsOf(block).SelectMany(text => PendingMarkers.In(Plain(text)))];

    /// <summary>También los pies, los títulos de documentos y vídeos y el código: una marca pendiente cuenta esté donde esté.</summary>
    public static IEnumerable<string?> AllTextsOf(ContentBlockDto block) => block switch
    {
        ContentImageBlockDto i => new string?[] { i.Alt, i.Caption, i.Credit },
        ContentDocumentBlockDto d => new string?[] { d.Title, d.Description },
        ContentCodeBlockDto c => new string?[] { c.Code },
        ContentVideoBlockDto v => new string?[] { v.Title },
        _ => TextsOf(block)
    };

    /// <summary>La prosa del bloque, que es lo que miran las normas de redacción.</summary>
    public static IEnumerable<string?> TextsOf(ContentBlockDto block) => block switch
    {
        ContentParagraphBlockDto p => new string?[] { p.Text },
        ContentHeadingBlockDto h => new string?[] { h.Text },
        ContentBulletListBlockDto l => l.Items,
        ContentOrderedListBlockDto l => l.Items,
        ContentQuoteBlockDto q => new string?[] { q.Text, q.Attribution },
        ContentCalloutBlockDto c => new string?[] { c.Title, c.Text },
        ContentTableBlockDto t => t.Headers.Concat(t.Rows.SelectMany(r => r)).Prepend(t.Caption),
        ContentFaqBlockDto f => f.Questions.SelectMany(q => new[] { q.Question, q.Answer }),
        ContentCtaBlockDto c => new string?[] { c.Title, c.Text, c.ButtonText },
        _ => Array.Empty<string?>()
    };
}
