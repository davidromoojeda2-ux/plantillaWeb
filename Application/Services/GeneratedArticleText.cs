using System.Net;
using System.Text.RegularExpressions;
using Application.DTOs.Automation;
using Application.DTOs.ContentBlocks;

namespace Application.Services;

/// <summary>El texto visible de un artículo generado, sin HTML y con el sitio donde está. Sin los bloques de código.</summary>
internal static class GeneratedArticleText
{
    private static readonly Regex LineBreak = new(@"<\s*br\b[^>]*>", RegexOptions.IgnoreCase | RegexOptions.Compiled);
    private static readonly Regex Tag = new(@"</?[a-zA-Z][^>]*>", RegexOptions.Compiled);

    public static IEnumerable<(string Place, string Text)> Of(GeneratedArticle article)
    {
        yield return ("el título", Plain(article.Title));
        yield return ("el resumen", Plain(article.Summary));
        yield return ("la meta descripción", Plain(article.MetaDescription));

        var blocks = article.Blocks ?? [];
        for (var i = 0; i < blocks.Count; i++)
            foreach (var text in TextsOf(blocks[i]))
                if (!string.IsNullOrWhiteSpace(text))
                    yield return ($"el bloque {i + 1}", Plain(text));
    }

    public static string Plain(string? html) => string.IsNullOrEmpty(html)
        ? string.Empty
        : WebUtility.HtmlDecode(Tag.Replace(LineBreak.Replace(html, " "), string.Empty));

    private static IEnumerable<string?> TextsOf(ContentBlockDto block) => block switch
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
