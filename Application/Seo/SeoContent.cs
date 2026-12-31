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
/// <param name="Local">Enlaces a un servidor local (<c>localhost</c>…), tal como están escritos: ningún visitante los abre.</param>
/// <param name="SourceRoots">Enlaces externos a la portada de un dominio, tal como están escritos.</param>
public sealed record InternalLinks(
    IReadOnlyList<string> Outgoing,
    IReadOnlyList<string> Broken,
    int? Incoming,
    IReadOnlyList<string>? Local = null,
    IReadOnlyList<string>? SourceRoots = null)
{
    public IReadOnlyList<string> Local { get; init; } = Local ?? [];
    public IReadOnlyList<string> SourceRoots { get; init; } = SourceRoots ?? [];
}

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
    /// <summary>Lo que el resumen repite de otros publicados; <c>null</c> si es propio.</summary>
    public SummaryRepetition? Repetition { get; init; }

    /// <summary>Marcas «[… PENDIENTE: …]» que quedan en el cuerpo.</summary>
    public int PendingMarkers { get; init; }

    /// <summary>Enlaces internos que incumplen el reparto.</summary>
    public IReadOnlyList<LinkPlacementIssue> LinkPlacement { get; init; } = [];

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
            WordsIn(article.SearchText),
            article.UpdatedAt,
            links) { PendingMarkers = article.GetPendingMarkers().Count };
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
            links)
        {
            PendingMarkers = blocks.Sum(block => GeneratedArticleText.MarkersOf(block).Count)
                + Domain.Content.PendingMarkers.In(draft.Title).Count + Domain.Content.PendingMarkers.In(draft.Summary).Count
        };
    }

    /// <summary>Mide el texto que se publica, con la misma regla que la página: <see cref="ImageAlt"/>.</summary>
    internal static bool MissesAlt(
        string? blockAlt, string? imageId, IReadOnlyDictionary<string, ImageMetadataResponseDto> library)
    {
        var image = imageId is null ? null : library.GetValueOrDefault(imageId);
        var names = NamesOf(image);
        return ImageAlt.IsAutomatic(ImageAlt.Resolve(blockAlt, image?.Alt, names), names);
    }

    private static bool CoverMissesAlt(string? coverImageId, IReadOnlyDictionary<string, ImageMetadataResponseDto> library) =>
        coverImageId is not null && library.TryGetValue(coverImageId, out var image)
        && ImageAlt.IsAutomatic(image.Alt, NamesOf(image));

    private static IReadOnlyList<string> NamesOf(ImageMetadataResponseDto? image) =>
        image is null ? [] : ImageAlt.Names(image.OriginalFileName, image.Variants.Select(v => v.Key));

    // Cuenta lo mismo que Article.BuildSearchText, que es lo que se mide en los artículos guardados.
    private static int CountWords(IReadOnlyList<ContentBlockDto> blocks)
    {
        var html = new List<string?>();
        // Estos campos se guardan y se publican tal cual (PlainText): «<br>» en un código es una palabra.
        var plain = new List<string?>();
        foreach (var block in blocks)
        {
            switch (block)
            {
                case ContentParagraphBlockDto p: html.Add(p.Text); break;
                case ContentHeadingBlockDto h: plain.Add(h.Text); break;
                case ContentOrderedListBlockDto l: html.AddRange(l.Items); break;
                case ContentBulletListBlockDto l: html.AddRange(l.Items); break;
                case ContentQuoteBlockDto q: html.Add(q.Text); plain.Add(q.Attribution); break;
                case ContentCalloutBlockDto c: plain.Add(c.Title); html.Add(c.Text); break;
                case ContentImageBlockDto i: plain.AddRange([i.Alt, i.Caption, i.Credit]); break;
                case ContentDocumentBlockDto d: plain.AddRange([d.Title, d.Description]); break;
                case ContentTableBlockDto t:
                    plain.AddRange(t.Headers);
                    plain.Add(t.Caption);
                    plain.AddRange(t.Rows.SelectMany(r => r));
                    break;
                case ContentCodeBlockDto c: plain.Add(c.Code); break;
                case ContentFaqBlockDto f:
                    plain.AddRange(f.Questions.Select(q => q.Question));
                    html.AddRange(f.Questions.Select(q => q.Answer));
                    break;
                case ContentCtaBlockDto c: plain.AddRange([c.Title, c.Text]); break;
                case ContentVideoBlockDto v: plain.Add(v.Title); break;
            }
        }

        return html.Select(TextOf).Concat(plain).Sum(WordsIn);
    }

    private static int WordsIn(string? text) =>
        text?.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries).Length ?? 0;

    // Lo mismo que GanssHtmlSanitizer.ToPlainText, que es lo que acaba en Article.SearchText: solo las etiquetas de
    // bloque y los saltos de línea separan palabras; una negrita o un enlace seguidos de una coma no.
    private static string TextOf(string? html) => string.IsNullOrEmpty(html)
        ? string.Empty
        : WebUtility.HtmlDecode(InlineTag.Replace(BlockTag.Replace(html, " "), string.Empty));

    private static readonly Regex BlockTag = new(
        @"<\s*/?\s*(br|p|div|li|h[1-6]|blockquote|tr|td|th|table|ul|ol|pre)\b[^>]*>", RegexOptions.IgnoreCase | RegexOptions.NonBacktracking);

    private static readonly Regex InlineTag = new(@"</?[a-zA-Z][^>]*>", RegexOptions.NonBacktracking);
}
