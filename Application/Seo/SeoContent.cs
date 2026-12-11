using System.Net;
using System.Text.RegularExpressions;
using Application.DTOs;
using Application.DTOs.ContentBlocks;
using Application.Services;
using Domain.Content;
using Domain.ContentBlocks;
using Domain.Entities;

namespace Application.Seo;

/// <summary>Enlaces internos de un artículo, ya resueltos contra los publicados y las redirecciones.</summary>
/// <param name="Outgoing">Slugs de los artículos publicados que enlaza, sin repetir y sin él mismo.</param>
/// <param name="Broken">Enlaces tal como están escritos que no llevan a ningún artículo publicado.</param>
/// <param name="Incoming">Artículos publicados que lo enlazan; <c>null</c> si no se puede saber.</param>
public sealed record InternalLinks(IReadOnlyList<string> Outgoing, IReadOnlyList<string> Broken, int? Incoming);

/// <summary>
/// Lo que se va a publicar de un artículo, venga de la entidad o del formulario. Las reglas de
/// <see cref="SeoRules"/> solo miran esto.
/// </summary>
/// <param name="ImagesMissingAlt">Imágenes del cuerpo cuyo texto publicado no lo escribió una persona.</param>
/// <param name="CoverMissingAlt">La portada es de la biblioteca y nadie ha escrito su texto alternativo.</param>
/// <param name="UpdatedAt"><c>null</c> en un artículo nuevo.</param>
public sealed record SeoContent(
    string Title,
    string Summary,
    bool HasCover,
    bool CoverMissingAlt,
    int ImageCount,
    int ImagesMissingAlt,
    bool HasCategory,
    bool HasHeadings,
    int WordCount,
    DateTime? UpdatedAt,
    InternalLinks Links)
{
    /// <param name="library">Imágenes de la biblioteca por id.</param>
    public static SeoContent From(Article article, InternalLinks links, IReadOnlyDictionary<string, ImageMetadataResponseDto> library)
    {
        var images = article.Blocks.OfType<ContentImageBlock>().ToList();
        return new SeoContent(
            article.Title,
            article.Summary,
            article.CoverImageId is not null || article.CoverImageUrl is not null,
            CoverMissesAlt(article.CoverImageId, library),
            images.Count,
            images.Count(i => MissesAlt(i.Alt.Value, i.ImageId, library)),
            article.CategoryId is not null,
            article.Blocks.OfType<ContentHeadingBlock>().Any(),
            article.SearchText.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries).Length,
            article.UpdatedAt,
            links);
    }

    public static SeoContent From(
        ArticleSeoDraft draft, IReadOnlyList<ContentBlockDto> blocks, DateTime? updatedAt,
        InternalLinks links, IReadOnlyDictionary<string, ImageMetadataResponseDto> library)
    {
        var images = blocks.OfType<ContentImageBlockDto>().ToList();
        return new SeoContent(
            draft.Title?.Trim() ?? string.Empty,
            draft.Summary?.Trim() ?? string.Empty,
            !string.IsNullOrWhiteSpace(draft.CoverImageId) || !string.IsNullOrWhiteSpace(draft.CoverImageUrl),
            CoverMissesAlt(draft.CoverImageId, library),
            images.Count,
            images.Count(i => MissesAlt(i.Alt, i.ImageId, library)),
            !string.IsNullOrWhiteSpace(draft.CategoryId),
            blocks.OfType<ContentHeadingBlockDto>().Any(),
            CountWords(blocks),
            updatedAt,
            links);
    }

    /// <summary>Mide el texto que se publica, con la misma regla que la página: <see cref="ImageAlt"/>.</summary>
    internal static bool MissesAlt(
        string? blockAlt, string? imageId, IReadOnlyDictionary<string, ImageMetadataResponseDto> library)
    {
        var image = imageId is null ? null : library.GetValueOrDefault(imageId);
        return ImageAlt.IsAutomatic(ImageAlt.Resolve(blockAlt, image?.Alt, image?.OriginalFileName), image?.OriginalFileName);
    }

    private static bool CoverMissesAlt(string? coverImageId, IReadOnlyDictionary<string, ImageMetadataResponseDto> library) =>
        coverImageId is not null && library.TryGetValue(coverImageId, out var image)
        && ImageAlt.IsAutomatic(image.Alt, image.OriginalFileName);

    // Cuenta lo mismo que Article.BuildSearchText, que es lo que se mide en los artículos guardados.
    private static int CountWords(IReadOnlyList<ContentBlockDto> blocks)
    {
        var parts = new List<string?>();
        foreach (var block in blocks)
        {
            switch (block)
            {
                case ContentParagraphBlockDto p: parts.Add(p.Text); break;
                case ContentHeadingBlockDto h: parts.Add(h.Text); break;
                case ContentOrderedListBlockDto l: parts.AddRange(l.Items); break;
                case ContentBulletListBlockDto l: parts.AddRange(l.Items); break;
                case ContentQuoteBlockDto q: parts.AddRange([q.Text, q.Attribution]); break;
                case ContentCalloutBlockDto c: parts.AddRange([c.Title, c.Text]); break;
                case ContentImageBlockDto i: parts.AddRange([i.Alt, i.Caption, i.Credit]); break;
                case ContentDocumentBlockDto d: parts.AddRange([d.Title, d.Description]); break;
                case ContentTableBlockDto t:
                    parts.AddRange(t.Headers);
                    parts.Add(t.Caption);
                    parts.AddRange(t.Rows.SelectMany(r => r));
                    break;
                case ContentCodeBlockDto c: parts.Add(c.Code); break;
                case ContentFaqBlockDto f: parts.AddRange(f.Questions.SelectMany(q => new[] { q.Question, q.Answer })); break;
                case ContentCtaBlockDto c: parts.AddRange([c.Title, c.Text]); break;
                case ContentVideoBlockDto v: parts.Add(v.Title); break;
            }
        }

        return parts.Sum(WordsIn);
    }

    // Lo mismo que GanssHtmlSanitizer.ToPlainText, que es lo que acaba en Article.SearchText: solo las etiquetas de
    // bloque y los saltos de línea separan palabras; una negrita o un enlace seguidos de una coma no.
    private static int WordsIn(string? html)
    {
        if (string.IsNullOrEmpty(html)) return 0;

        var text = WebUtility.HtmlDecode(InlineTag.Replace(BlockTag.Replace(html, " "), string.Empty));
        return text.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries).Length;
    }

    private static readonly Regex BlockTag = new(
        @"<\s*/?\s*(br|p|div|li|h[1-6]|blockquote|tr|td|th|table|ul|ol|pre)\b[^>]*>", RegexOptions.IgnoreCase | RegexOptions.Compiled);

    private static readonly Regex InlineTag = new(@"</?[a-zA-Z][^>]*>", RegexOptions.Compiled);
}
