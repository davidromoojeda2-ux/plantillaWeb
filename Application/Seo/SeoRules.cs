using Domain.ValueObjects;

namespace Application.Seo;

/// <summary>
/// Las comprobaciones de SEO de un artículo. Las usan el panel, el formulario y la herramienta MCP
/// <c>content_health</c>, así que dan los mismos avisos para el mismo artículo. No toca la base de datos.
/// </summary>
public static class SeoRules
{
    public const int MinTitle = 20;
    public const int MaxTitle = 65;
    public const int MinSummary = 70;
    public const int MaxSummary = 160;
    public const int MinWords = 300;
    public const int StaleMonths = 12;

    /// <summary>Lo que <c>_Head.cshtml</c> añade al título de cada página.</summary>
    public const string TitleSuffix = " - unautonomo";

    public const string PendingContent = "content-pending";
    public const string TitleShort = "title-short";
    public const string TitleLong = "title-long";
    public const string TitleSuffixCut = "title-suffix";
    public const string SummaryMissing = "summary-missing";
    public const string SummaryLength = "summary-length";
    public const string SummaryRepeated = "summary-repeated";
    public const string NoImages = "images-missing";
    public const string ImageAlt = "image-alt";
    public const string CoverAlt = "cover-alt";
    public const string NoCategory = "category-missing";
    public const string NoHeadings = "headings-missing";
    public const string ShortText = "text-short";
    public const string Stale = "stale";
    public const string BrokenLink = "link-broken";
    public const string LocalLink = "link-local";
    public const string SourceRoot = "link-source-root";
    public const string NoInternalLinks = "links-none";
    public const string LinkBlocks = "link-blocks";
    public const string RepeatedLink = "link-repeated";
    public const string NotLinked = "not-linked";

    /// <summary>Los tipos de aviso, en el orden en que salen.</summary>
    public static IReadOnlyList<SeoIssueType> Types { get; } =
    [
        new(PendingContent, "Contenido pendiente"),
        new(TitleShort, "Título corto"),
        new(TitleLong, "Título largo"),
        new(TitleSuffixCut, "Título con el nombre del sitio"),
        new(SummaryMissing, "Sin resumen"),
        new(SummaryLength, "Resumen fuera de medida"),
        new(SummaryRepeated, "Resumen repetido"),
        new(NoImages, "Sin imágenes"),
        new(ImageAlt, "Imágenes sin texto alternativo"),
        new(CoverAlt, "Portada sin texto alternativo"),
        new(NoCategory, "Sin categoría"),
        new(NoHeadings, "Sin subtítulos"),
        new(ShortText, "Texto corto"),
        new(Stale, "Desactualizado"),
        new(BrokenLink, "Enlace interno roto"),
        new(LocalLink, "Enlace a un servidor local"),
        new(SourceRoot, "Fuente sin página concreta"),
        new(NoInternalLinks, "Sin enlaces internos"),
        new(LinkBlocks, "Bloque de enlace mal colocado"),
        new(RepeatedLink, "Enlace interno repetido"),
        new(NotLinked, "Nadie lo enlaza")
    ];

    private const string Title = "titleInput";
    private const string Summary = "Summary";
    private const string Cover = "coverImageUrlInput";
    private const string Body = "contentBlocksEditor";

    public static IReadOnlyList<SeoIssue> Check(SeoContent content, DateTime now)
    {
        var issues = new List<SeoIssue>();
        var titleLength = content.Title.Length;

        if (content.PendingMarkers > 0)
            issues.Add(new(PendingContent, SeoSeverity.Error,
                $"Contenido pendiente: {content.PendingMarkers} {(content.PendingMarkers == 1 ? "marca" : "marcas")} entre corchetes por resolver. Así no se puede aprobar ni publicar.", Body));

        if (titleLength is > 0 and < MinTitle)
            issues.Add(new(TitleShort, SeoSeverity.Warning,
                $"Título de {titleLength} caracteres: muy corto (recomendado desde {MinTitle}).", Title));
        if (titleLength > MaxTitle)
            issues.Add(new(TitleLong, SeoSeverity.Warning,
                $"Título de {titleLength} caracteres: Google puede cortarlo (máximo recomendado {MaxTitle}).", Title));
        else if (SuffixCut(content.Title) is { } cut)
            issues.Add(new(TitleSuffixCut, SeoSeverity.Info, cut, Title));

        var summaryLength = content.Summary.Length;
        if (summaryLength is < MinSummary or > MaxSummary)
            issues.Add(new(summaryLength == 0 ? SummaryMissing : SummaryLength,
                summaryLength == 0 ? SeoSeverity.Error : SeoSeverity.Warning,
                $"Resumen de {summaryLength} caracteres (recomendado entre {MinSummary} y {MaxSummary}).", Summary));

        if (content.Repetition is { } repetition)
            issues.Add(new(SummaryRepeated, SeoSeverity.Warning, repetition.Reason switch
            {
                SummaryRepetitionReason.Identical => "Resumen idéntico al de otro artículo publicado: escribe uno propio.",
                SummaryRepetitionReason.Phrase =>
                    $"Resumen repetido: «{repetition.Text}» sale en {repetition.Articles} artículos. Dilo con otras palabras.",
                _ => $"Resumen repetido: {repetition.Articles} artículos empiezan con «{repetition.Text}». Empieza por la respuesta."
            }, Summary));

        if (!content.HasCover && content.ImageCount == 0)
            issues.Add(new(NoImages, SeoSeverity.Warning, "Sin imágenes.", Cover));
        if (content.ImagesMissingAlt > 0)
            issues.Add(new(ImageAlt, SeoSeverity.Warning, "Tiene imágenes sin texto alternativo.", Body));
        if (content.CoverMissingAlt)
            issues.Add(new(CoverAlt, SeoSeverity.Warning, "La portada no tiene texto alternativo.", Cover));
        if (!content.HasCategory)
            issues.Add(new(NoCategory, SeoSeverity.Warning, "Sin categoría.", "categorySelect"));
        if (!content.HasHeadings)
            issues.Add(new(NoHeadings, SeoSeverity.Warning, "Sin subtítulos.", Body));
        if (content.WordCount < MinWords)
            issues.Add(new(ShortText, SeoSeverity.Warning, $"Texto corto: {content.WordCount} palabras.", Body));
        if (content.UpdatedAt < now.AddMonths(-StaleMonths))
            issues.Add(new(Stale, SeoSeverity.Warning, $"Sin actualizar desde hace más de {StaleMonths} meses."));

        foreach (var link in content.Links.Broken)
            issues.Add(new(BrokenLink, SeoSeverity.Error,
                $"Enlace interno roto: «{link}» no lleva a ningún artículo publicado ni tiene redirección.", Body));
        if (content.Links.Local is [var local, ..] locals)
            issues.Add(new(LocalLink, SeoSeverity.Error,
                $"Enlace a un servidor local: «{local}» no lo puede abrir ningún visitante. Cámbialo por la ruta del artículo"
                + (locals.Count > 1 ? $" (hay {locals.Count} enlaces así)." : "."), Body));
        if (content.Links.SourceRoots is [var root, ..] roots)
            issues.Add(new(SourceRoot, SeoSeverity.Info,
                $"Fuente sin página concreta: «{root}» lleva a la portada de {HostOf(root)}. Enlaza la página del dato"
                + (roots.Count > 1 ? $" (hay {roots.Count} enlaces así)." : "."), Body));
        if (content.Links.Outgoing.Count == 0 && content.Links.Broken.Count == 0)
            issues.Add(new(NoInternalLinks, SeoSeverity.Warning, "Sin enlaces internos: enlaza algún artículo relacionado.", Body));
        var placement = content.LinkPlacement.ToLookup(p => p.IsLinkBlock);
        if (placement[true].ToList() is [var misplaced, ..] blocks)
            issues.Add(new(LinkBlocks, SeoSeverity.Warning,
                $"Bloque de enlace mal colocado: el bloque {misplaced.Block + 1} (a «{misplaced.Target}») sobra porque {misplaced.Reason}"
                + (blocks.Count > 1 ? $" (hay {blocks.Count} bloques así)." : "."), Body));
        if (placement[false].ToList() is [var repeated, ..] repeats)
            issues.Add(new(RepeatedLink, SeoSeverity.Info,
                $"Enlace interno repetido: el texto enlaza más de una vez a «{repeated.Target}». Deja el primero"
                + (repeats.Count > 1 ? $" (hay {repeats.Count} enlaces de más)." : "."), Body));
        if (content.Links.Incoming == 0)
            issues.Add(new(NotLinked, SeoSeverity.Info, "Ningún artículo publicado lo enlaza."));

        return issues;
    }

    /// <summary>
    /// El aviso si el título no cabe con el nombre del sitio, o <c>null</c>. Es la misma medida que la vista previa: el ancho en
    /// píxeles, no el número de caracteres.
    /// </summary>
    internal static string? SuffixCut(string title) => SearchSnippet.Title(title + TitleSuffix).Truncated
        ? $"Con «{TitleSuffix}» el título no cabe entero en Google: puede cortar el final."
        : null;

    private static string HostOf(string link) =>
        WebUri.TryCreateAbsolute(link.Trim(), out var uri) ? uri.Host : link;
}
