using System.Net;
using System.Text.RegularExpressions;
using Application.DTOs;
using Application.DTOs.ContentBlocks;
using Domain.Content;
using Domain.Entities;
using Domain.ValueObjects;

namespace Application.Services;

/// <summary>
/// Valida la información editorial de un artículo del panel (campos obligatorios,
/// estructura de bloques y enlaces presentes en el contenido). Cada hallazgo incluye
/// el campo o los bloques a los que apunta para que el editor pueda navegar hasta él.
/// </summary>
public static class ArticleFormValidator
{
    // Sin vuelta atrás: el HTML llega de quien escribe, de la IA o de un agente, y con vuelta atrás un texto preparado ocupa el servidor minutos.
    private static readonly Regex HrefRegex = new(
        "<a\\b[^>]*\\bhref\\s*=\\s*(?:\"([^\"]*)\"|'([^']*)'|([^\\s>]+))",
        RegexOptions.IgnoreCase | RegexOptions.NonBacktracking);

    private static readonly Regex AnchorRegex = new(
        "<a\\b[^>]*\\bhref\\s*=\\s*(?:\"([^\"]*)\"|'([^']*)'|([^\\s>]+))[^>]*>(.*?)</a\\s*>",
        RegexOptions.IgnoreCase | RegexOptions.Singleline | RegexOptions.NonBacktracking);

    private static readonly Regex HrefValueRegex = new(
        "(<a\\b[^>]*\\bhref\\s*=\\s*)(?:\"([^\"]*)\"|'([^']*)'|([^\\s>]+))",
        RegexOptions.IgnoreCase | RegexOptions.NonBacktracking);

    public static ArticleFormValidationResult Validate(
        string? title,
        string? summary,
        string? slug,
        string? author,
        string? categoryId,
        string? coverImageUrl,
        string? status,
        IReadOnlyList<ContentBlockDto> blocks,
        ParagraphStyleProfile? paragraphStyle = null)
    {
        var issues = new List<ArticleValidationIssue>();
        var styleFindings = Array.Empty<ParagraphFinding>();

        ValidateRequiredText(title, ContentLimits.ArticleTitleMin, ContentLimits.ArticleTitleMax, "El título", "titleInput", issues);
        ValidateRequiredText(summary, ContentLimits.ArticleSummaryMin, ContentLimits.ArticleSummaryMax, "El resumen", "Summary", issues);
        ValidateRequiredText(author, 1, 100, "El autor", "AuthorId", issues);
        ValidateSlug(slug, issues);
        ValidateTaxonomy(categoryId, coverImageUrl, status, issues);
        ValidateBlocks(blocks, issues);

        if (paragraphStyle is not null && blocks.Count > 0)
        {
            styleFindings = ParagraphStyle.Analyze(blocks, paragraphStyle).ToArray();
            foreach (var styleIssue in ParagraphStyle.SummarizeWithTargets(styleFindings, paragraphStyle))
            {
                issues.Add(new ArticleValidationIssue(
                    ArticleIssueSeverity.Warning,
                    styleIssue.Code,
                    styleIssue.Message,
                    BlockIndexes: styleIssue.BlockIndexes));
            }
        }

        var (errors, warnings) = SplitBySeverity(issues);

        return new ArticleFormValidationResult(
            errors,
            warnings,
            ExtractLinks(blocks),
            issues,
            BuildBlockIssues(issues, blocks, styleFindings));
    }

    /// <summary>
    /// Construye la lista de observaciones exactas de cada bloque. El resumen global
    /// (<see cref="ArticleFormValidationResult.Issues"/>) puede agrupar varios bloques
    /// en un solo mensaje; aquí cada entrada se separa y, cuando aplica, se sustituye
    /// por el detalle concreto del bloque.
    /// </summary>
    private static IReadOnlyList<ArticleValidationIssue> BuildBlockIssues(
        IReadOnlyList<ArticleValidationIssue> issues,
        IReadOnlyList<ContentBlockDto> blocks,
        IReadOnlyList<ParagraphFinding> styleFindings)
    {
        var blockIssues = new List<ArticleValidationIssue>();

        foreach (var issue in issues)
        {
            // Los avisos de estilo se sustituyen por los hallazgos individuales de
            // cada párrafo, que ya incluyen el número de párrafo y el detalle exacto.
            if (issue.Code.StartsWith("style-", StringComparison.Ordinal)) continue;
            if (issue.BlockIndexes is not { Count: > 0 }) continue;

            foreach (var index in issue.BlockIndexes.Distinct())
            {
                if (index < 0 || index >= blocks.Count) continue;

                blockIssues.Add(issue with
                {
                    Message = BlockIssueMessage(issue, blocks[index]),
                    BlockIndexes = [index]
                });
            }
        }

        foreach (var finding in styleFindings)
        {
            if (finding.BlockIndex < 0 || finding.BlockIndex >= blocks.Count) continue;

            blockIssues.Add(new ArticleValidationIssue(
                ArticleIssueSeverity.Warning,
                $"style-{finding.Code}",
                finding.Message,
                BlockIndexes: [finding.BlockIndex]));
        }

        return blockIssues
            .OrderBy(issue => issue.BlockIndexes![0])
            .ThenBy(issue => issue.Code, StringComparer.Ordinal)
            .ToList();
    }

    /// <summary>
    /// Ajusta el mensaje de una observación para que se refiera al bloque concreto
    /// cuando el texto original describía el conjunto. Los enlaces y demás hallazgos
    /// que ya son específicos conservan su mensaje.
    /// </summary>
    private static string BlockIssueMessage(
        ArticleValidationIssue issue, ContentBlockDto block)
    {
        if (issue.Code == "empty")
        {
            return block switch
            {
                ContentParagraphBlockDto =>
                    "Este párrafo está vacío. Complétalo o elimina el bloque.",
                ContentHeadingBlockDto =>
                    "Este encabezado está vacío. Complétalo o elimina el bloque.",
                ContentQuoteBlockDto =>
                    "Esta cita está vacía. Complétala o elimina el bloque.",
                ContentCalloutBlockDto =>
                    "Este callout está vacío. Complétalo o elimina el bloque.",
                ContentBulletListBlockDto or ContentOrderedListBlockDto =>
                    "Esta lista tiene menos de 2 elementos. Añade otro elemento o elimina el bloque.",
                ContentTableBlockDto =>
                    "Esta tabla necesita al menos 2 filas de datos. Complétala o elimina el bloque.",
                ContentCodeBlockDto =>
                    "Este bloque de código está vacío. Complétalo o elimina el bloque.",
                ContentFaqBlockDto =>
                    "Hay una pregunta o una respuesta sin texto. Complétala o quítala.",
                ContentCtaBlockDto =>
                    "El botón necesita texto y enlace. Complétalos o elimina el bloque.",
                ContentVideoBlockDto =>
                    "El vídeo necesita dirección y título. Complétalos o elimina el bloque.",
                _ => "Este bloque está vacío o incompleto. Complétalo o elimina el bloque."
            };
        }

        return issue.Message;
    }

    /// <summary>Separa los mensajes por severidad, conservando el orden original.</summary>
    public static (IReadOnlyList<string> Errors, IReadOnlyList<string> Warnings) SplitBySeverity(
        IEnumerable<ArticleValidationIssue> issues)
    {
        var list = issues as IReadOnlyCollection<ArticleValidationIssue> ?? issues.ToList();

        return (
            list.Where(issue => issue.Severity == ArticleIssueSeverity.Error)
                .Select(issue => issue.Message)
                .ToList(),
            list.Where(issue => issue.Severity == ArticleIssueSeverity.Warning)
                .Select(issue => issue.Message)
                .ToList());
    }

    /// <summary>Extrae los enlaces (href) del contenido evitando duplicados.</summary>
    public static IReadOnlyList<string> ExtractLinks(IReadOnlyList<ContentBlockDto> blocks)
    {
        var links = new List<string>();

        foreach (var html in EnumerateHtml(blocks))
        {
            foreach (var url in ExtractHrefs(html))
            {
                if (links.Contains(url, StringComparer.Ordinal)) continue;
                links.Add(url);
            }
        }

        return links;
    }

    /// <summary>Cada enlace de un bloque, en orden y con los repetidos.</summary>
    internal static IEnumerable<string> LinksOf(ContentBlockDto block) => EnumerateHtml([block]).SelectMany(ExtractHrefs);

    /// <summary>Los correos y teléfonos a los que enlaza un bloque (<c>mailto:</c> y <c>tel:</c>), que <see cref="LinksOf"/> no incluye.</summary>
    internal static IEnumerable<string> ContactLinksOf(ContentBlockDto block) =>
        EnumerateHtml([block])
            .SelectMany(html => HrefRegex.Matches(html))
            .Select(match => WebUtility.HtmlDecode(ExtractHrefValue(match)).Trim())
            .Where(url => url.StartsWith("mailto:", StringComparison.OrdinalIgnoreCase) || url.StartsWith("tel:", StringComparison.OrdinalIgnoreCase))
            .Select(Uri.UnescapeDataString);

    /// <summary>El HTML sin los enlaces que cumplen la condición; <paramref name="keepText"/> conserva su texto visible.</summary>
    internal static string RemoveAnchors(string? html, Func<string, bool> remove, bool keepText) =>
        AnchorRegex.Replace(html ?? string.Empty, match =>
            !remove(WebUtility.HtmlDecode(ExtractHrefValue(match)).Trim()) ? match.Value : keepText ? match.Groups[4].Value : " ");

    /// <summary>Quita de un bloque los enlaces que cumplen la condición y conserva su texto.</summary>
    internal static void Unlink(ContentBlockDto block, Func<string, bool> remove) =>
        TransformHtmlFields([block], html => RemoveAnchors(html, remove, keepText: true));

    /// <summary>Bloques que contienen un enlace con la URL indicada.</summary>
    public static IReadOnlyList<int> FindBlocksWithLink(
        IReadOnlyList<ContentBlockDto> blocks, string? url, Uri? baseUri = null)
    {
        if (string.IsNullOrWhiteSpace(url)) return [];

        var indexes = new List<int>();
        for (var i = 0; i < blocks.Count; i++)
        {
            if (BlockContainsLink(blocks[i], url, baseUri)) indexes.Add(i);
        }

        return indexes;
    }

    /// <summary>
    /// Elimina los enlaces a las URL indicadas conservando el texto visible. Se usa
    /// solo después de que el usuario confirme quitar enlaces caídos.
    /// </summary>
    public static void RemoveLinks(
        IReadOnlyList<ContentBlockDto> blocks,
        IReadOnlyCollection<string> brokenUrls,
        Uri? baseUri = null)
    {
        if (brokenUrls.Count == 0) return;

        var broken = brokenUrls
            .Select(url => CanonicalLink(url, baseUri))
            .Where(url => url is not null)
            .Select(url => url!)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        if (broken.Count == 0) return;

        TransformHtmlFields(blocks, html => RemoveBrokenAnchors(html, broken, baseUri));
    }

    /// <summary>
    /// Sustituye el href de los enlaces indicados conservando el resto de la etiqueta
    /// y el texto visible. Devuelve cuántos enlaces se actualizaron.
    /// </summary>
    public static int ReplaceLinks(
        IReadOnlyList<ContentBlockDto> blocks,
        IReadOnlyDictionary<string, string> replacements,
        Uri? baseUri = null)
    {
        if (replacements.Count == 0) return 0;

        var map = replacements
            .Select(pair => (From: CanonicalLink(pair.Key, baseUri), To: pair.Value))
            .Where(pair => pair.From is not null && !string.IsNullOrWhiteSpace(pair.To))
            .GroupBy(pair => pair.From!, StringComparer.OrdinalIgnoreCase)
            .ToDictionary(group => group.Key, group => group.First().To, StringComparer.OrdinalIgnoreCase);

        if (map.Count == 0) return 0;

        var count = 0;

        string Replace(string? html)
        {
            if (string.IsNullOrWhiteSpace(html)) return html ?? string.Empty;

            return AnchorRegex.Replace(html, match =>
            {
                var raw = ExtractHrefValue(match);
                var canonical = CanonicalLink(WebUtility.HtmlDecode(raw).Trim(), baseUri);
                if (canonical is null || !map.TryGetValue(canonical, out var replacement))
                    return match.Value;

                count++;
                return SetAnchorHref(match.Value, replacement);
            });
        }

        TransformHtmlFields(blocks, Replace);

        return count;
    }

    /// <summary>
    /// Restaura el href original de los enlaces cuyo texto visible se conservó. Se
    /// aplica antes de mostrar la corrección: la IA no debe cambiar enlaces por su
    /// cuenta, solo proponer cambios que el usuario confirmará.
    /// </summary>
    public static int RestoreLinkHrefs(
        IReadOnlyList<ContentBlockDto> corrected,
        IReadOnlyList<ContentBlockDto> original)
    {
        var originals = new List<(string Text, string Href)>();

        foreach (var html in EnumerateHtml(original))
        {
            foreach (Match match in AnchorRegex.Matches(html))
            {
                var href = WebUtility.HtmlDecode(ExtractHrefValue(match)).Trim();
                var text = ParagraphText.Normalize(
                    ParagraphText.StripTags(match.Groups[4].Value));

                if (text.Length > 0 && href.Length > 0)
                    originals.Add((text, href));
            }
        }

        if (originals.Count == 0) return 0;

        var byText = originals
            .GroupBy(item => item.Text, StringComparer.OrdinalIgnoreCase)
            .ToDictionary(
                group => group.Key,
                group => group.First().Href,
                StringComparer.OrdinalIgnoreCase);

        var count = 0;

        string Restore(string? html)
        {
            if (string.IsNullOrWhiteSpace(html)) return html ?? string.Empty;

            return AnchorRegex.Replace(html, match =>
            {
                var text = ParagraphText.Normalize(
                    ParagraphText.StripTags(match.Groups[4].Value));

                if (!byText.TryGetValue(text, out var href)) return match.Value;

                var current = WebUtility.HtmlDecode(ExtractHrefValue(match)).Trim();
                if (string.Equals(current, href, StringComparison.Ordinal)) return match.Value;

                count++;
                return SetAnchorHref(match.Value, href);
            });
        }

        TransformHtmlFields(corrected, Restore);

        return count;
    }

    private static string ExtractHrefValue(Match match) =>
        match.Groups[1].Success
            ? match.Groups[1].Value
            : match.Groups[2].Success
                ? match.Groups[2].Value
                : match.Groups[3].Value;

    private static void ValidateRequiredText(
        string? value, int minLength, int maxLength,
        string label, string field, List<ArticleValidationIssue> issues)
    {
        var text = value?.Trim() ?? string.Empty;

        if (text.Length == 0)
        {
            AddError(issues, "required", $"{label} es obligatorio.", field);
        }
        else if (text.Length < minLength)
        {
            AddError(issues, "length", $"{label} debe tener al menos {minLength} caracteres.", field);
        }
        else if (text.Length > maxLength)
        {
            AddError(issues, "length", $"{label} no puede superar los {maxLength} caracteres.", field);
        }
    }

    private static void ValidateSlug(string? slug, List<ArticleValidationIssue> issues)
    {
        var slugValue = slug?.Trim() ?? string.Empty;

        if (slugValue.Length == 0)
        {
            AddError(issues, "slug", "El slug es obligatorio.", "slugInput");
        }
        else if (slugValue.Length > ContentLimits.SlugMax)
        {
            AddError(issues, "slug", $"El slug no puede superar los {ContentLimits.SlugMax} caracteres.", "slugInput");
        }
        else if (!SlugGenerator.IsValid(slugValue))
        {
            AddError(issues, "slug",
                "El slug solo admite minúsculas, números y guiones simples (sin espacios, mayúsculas ni acentos).",
                "slugInput");
        }
    }

    private static void ValidateTaxonomy(
        string? categoryId, string? coverImageUrl, string? status,
        List<ArticleValidationIssue> issues)
    {
        if (string.IsNullOrWhiteSpace(categoryId))
            AddWarning(issues, "category", "Sin categoría principal asignada.", "categorySelect");

        if (string.IsNullOrWhiteSpace(coverImageUrl))
            AddWarning(issues, "cover", "Sin imagen de portada asignada.", "coverImageUrlInput");

        if (!string.IsNullOrWhiteSpace(status) &&
            !Enum.GetNames<ArticleStatus>().Contains(status, StringComparer.OrdinalIgnoreCase))
        {
            AddWarning(issues, "status",
                $"El estado «{status}» no es un estado editorial reconocido.", "Status");
        }
    }

    private static void ValidateBlocks(
        IReadOnlyList<ContentBlockDto> blocks, List<ArticleValidationIssue> issues)
    {
        if (blocks.Count == 0)
        {
            AddError(issues, "blocks", "El artículo no contiene bloques de contenido.",
                "contentBlocksEditor");
            return;
        }

        if (blocks[0] is ContentHeadingBlockDto)
        {
            AddError(issues, "hierarchy",
                "El artículo no debe empezar con un encabezado; comienza con un párrafo introductorio.",
                blockIndexes: [0]);
        }

        var levelOne = IndexesOf(blocks, block => block is ContentHeadingBlockDto { Level: 1 });
        if (levelOne.Count > 0)
        {
            AddError(issues, "hierarchy",
                "No uses encabezados de nivel 1; las secciones deben usar nivel 2 o 3.",
                blockIndexes: levelOne);
        }

        var empty = IndexesOf(blocks, ContentBlockRules.IsEmpty);
        if (empty.Count > 0)
        {
            AddError(issues, "empty",
                "Hay bloques vacíos o listas con menos de 2 elementos; completa o elimina esos bloques.",
                blockIndexes: empty);
        }

        for (var i = 1; i < blocks.Count; i++)
        {
            if (blocks[i - 1] is ContentHeadingBlockDto previous &&
                blocks[i] is ContentHeadingBlockDto current &&
                previous.Level == current.Level)
            {
                AddWarning(issues, "heading-run",
                    "Hay dos encabezados del mismo nivel consecutivos; añade contenido entre ellos.",
                    blockIndexes: [i]);
                break;
            }
        }

        if (blocks.Count < 3)
        {
            AddWarning(issues, "blocks",
                "El artículo tiene menos de 3 bloques; considera ampliar el contenido.");
        }

        var tooDeep = IndexesOf(blocks, block => block is ContentHeadingBlockDto { Level: > 3 });
        if (tooDeep.Count > 0)
        {
            AddWarning(issues, "hierarchy",
                "Hay encabezados de nivel 4 o superior; usa nivel 2 o 3 para las secciones.",
                blockIndexes: tooDeep);
        }
    }

    private static void AddError(
        List<ArticleValidationIssue> issues, string code, string message,
        string? field = null, IReadOnlyList<int>? blockIndexes = null) =>
        issues.Add(new ArticleValidationIssue(
            ArticleIssueSeverity.Error, code, message, field, blockIndexes));

    private static void AddWarning(
        List<ArticleValidationIssue> issues, string code, string message,
        string? field = null, IReadOnlyList<int>? blockIndexes = null) =>
        issues.Add(new ArticleValidationIssue(
            ArticleIssueSeverity.Warning, code, message, field, blockIndexes));

    private static List<int> IndexesOf(
        IReadOnlyList<ContentBlockDto> blocks, Func<ContentBlockDto, bool> predicate)
    {
        var indexes = new List<int>();
        for (var i = 0; i < blocks.Count; i++)
        {
            if (predicate(blocks[i])) indexes.Add(i);
        }
        return indexes;
    }

    private static bool BlockContainsLink(ContentBlockDto block, string url, Uri? baseUri)
    {
        var target = CanonicalLink(url, baseUri);

        foreach (var html in EnumerateHtml([block]))
        {
            foreach (var candidate in ExtractHrefs(html))
            {
                if (string.Equals(candidate, url, StringComparison.Ordinal)) return true;
                if (target is not null &&
                    string.Equals(CanonicalLink(candidate, baseUri), target, StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }
        }

        return false;
    }

    /// <summary>
    /// Recorre todos los campos de texto editables de los bloques y aplica una
    /// transformación. Centraliza el recorrido que comparten quitar, reemplazar y
    /// restaurar enlaces.
    /// </summary>
    private static void TransformHtmlFields(
        IReadOnlyList<ContentBlockDto> blocks, Func<string, string> transform)
    {
        foreach (var block in blocks)
        {
            switch (block)
            {
                case ContentParagraphBlockDto p:
                    p.Text = transform(p.Text);
                    break;
                case ContentHeadingBlockDto h:
                    h.Text = transform(h.Text);
                    break;
                case ContentQuoteBlockDto q:
                    q.Text = transform(q.Text);
                    if (q.Attribution is not null) q.Attribution = transform(q.Attribution);
                    if (q.SourceUrl is not null) q.SourceUrl = TransformUrl(q.SourceUrl, transform);
                    break;
                case ContentCalloutBlockDto c:
                    if (c.Title is not null) c.Title = transform(c.Title);
                    c.Text = transform(c.Text);
                    break;
                case ContentBulletListBlockDto l:
                    for (var i = 0; i < l.Items.Count; i++) l.Items[i] = transform(l.Items[i]);
                    break;
                case ContentOrderedListBlockDto l:
                    for (var i = 0; i < l.Items.Count; i++) l.Items[i] = transform(l.Items[i]);
                    break;
                case ContentTableBlockDto t:
                    for (var i = 0; i < t.Headers.Count; i++)
                        t.Headers[i] = transform(t.Headers[i]);
                    foreach (var row in t.Rows)
                        for (var i = 0; i < row.Count; i++)
                            row[i] = transform(row[i]);
                    break;
                case ContentFaqBlockDto f:
                    foreach (var item in f.Questions) item.Answer = transform(item.Answer);
                    break;
                case ContentCtaBlockDto c:
                    c.Url = TransformUrl(c.Url, transform) ?? string.Empty;
                    break;
            }
        }
    }

    /// <summary>Una dirección suelta, como el enlace que es. El texto es ella misma: los enlaces se restauran por su texto.</summary>
    private static string AsAnchor(string url)
    {
        var encoded = WebUtility.HtmlEncode(url);
        return $"<a href=\"{encoded}\">{encoded}</a>";
    }

    /// <summary>Aplica la transformación a una dirección suelta. <c>null</c> si quita el enlace.</summary>
    private static string? TransformUrl(string url, Func<string, string> transform) =>
        string.IsNullOrWhiteSpace(url) ? url : ExtractHrefs(transform(AsAnchor(url))).FirstOrDefault();

    private static string RemoveBrokenAnchors(
        string? html, HashSet<string> broken, Uri? baseUri)
    {
        if (string.IsNullOrWhiteSpace(html) || broken.Count == 0) return html ?? string.Empty;

        return AnchorRegex.Replace(html, match =>
        {
            var raw = ExtractHrefValue(match);
            var canonical = CanonicalLink(WebUtility.HtmlDecode(raw).Trim(), baseUri);
            return canonical is not null && broken.Contains(canonical)
                ? match.Groups[4].Value
                : match.Value;
        });
    }

    /// <summary>Cambia solo el valor del href conservando el resto de la etiqueta.</summary>
    private static string SetAnchorHref(string anchorHtml, string href) =>
        HrefValueRegex.Replace(
            anchorHtml,
            match => match.Groups[1].Value + "\"" + WebUtility.HtmlEncode(href) + "\"",
            1);

    /// <summary>Forma canónica de un enlace para comparar hrefs y URLs normalizadas.</summary>
    public static string? CanonicalizeLink(string? link, Uri? baseUri = null) =>
        CanonicalLink(link, baseUri);

    /// <summary>
    /// Indica si un enlace pertenece al propio sitio (ruta relativa, ancla o mismo
    /// dominio). La corrección con IA solo puede proponer cambios para los enlaces
    /// externos; los internos se conservan tal como están.
    /// </summary>
    public static bool IsInternalLink(string? link, Uri? baseUri = null)
    {
        if (string.IsNullOrWhiteSpace(link)) return false;

        var raw = WebUtility.HtmlDecode(link.Trim());
        if (raw.StartsWith('#')) return true;
        if (raw.StartsWith("mailto:", StringComparison.OrdinalIgnoreCase) ||
            raw.StartsWith("tel:", StringComparison.OrdinalIgnoreCase) ||
            raw.StartsWith("javascript:", StringComparison.OrdinalIgnoreCase) ||
            raw.StartsWith("data:", StringComparison.OrdinalIgnoreCase) ||
            raw.StartsWith("ftp:", StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        if (raw.StartsWith("~/", StringComparison.Ordinal)) raw = raw[1..];

        // «//otro.example» lleva a otra web, y para el navegador «\» es lo mismo que «/».
        if (raw is ['/' or '\\', '/' or '\\', ..])
        {
            if (baseUri is null) return false;
            raw = $"{baseUri.Scheme}://{raw[2..]}";
        }

        if (!WebUri.TryCreateAbsolute(raw, out var uri))
        {
            // Una ruta sin esquema es interna al sitio.
            return true;
        }

        if (uri.Scheme is not ("http" or "https")) return true;
        // Un servidor local nunca es una web externa: es un enlace propio escrito desde otro entorno.
        if (IsLocalHost(uri)) return true;
        if (baseUri is null) return false;

        return string.Equals(NormalizeHost(uri.Host), NormalizeHost(baseUri.Host),
                   StringComparison.OrdinalIgnoreCase)
               && (uri.Port == baseUri.Port || (uri.IsDefaultPort && baseUri.IsDefaultPort));
    }

    /// <summary>
    /// Servidor local: <c>localhost</c>, <c>*.localhost</c>, <c>127.0.0.0/8</c>, <c>0.0.0.0</c> o <c>::1</c>.
    /// Ningún visitante puede abrir un enlace así.
    /// </summary>
    public static bool IsLocalHost(Uri uri)
    {
        if (uri.HostNameType is UriHostNameType.IPv4 or UriHostNameType.IPv6)
        {
            return IPAddress.TryParse(uri.Host.Trim('[', ']'), out var ip)
                   && (IPAddress.IsLoopback(ip) || ip.Equals(IPAddress.Any));
        }

        var host = uri.Host;
        return string.Equals(host, "localhost", StringComparison.OrdinalIgnoreCase)
               || host.EndsWith(".localhost", StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>Enlace absoluto http o https a un servidor local (<see cref="IsLocalHost"/>).</summary>
    public static bool IsLocalLink(string? link) =>
        TryParseWebLink(link, out var uri) && IsLocalHost(uri);

    /// <summary>
    /// Enlace externo que lleva a la portada de un dominio (sin ruta ni consulta): como fuente no respalda ningún dato
    /// concreto.
    /// </summary>
    public static bool IsDomainRootLink(string? link, Uri? baseUri = null) =>
        TryParseWebLink(link, out var uri)
        && !IsInternalLink(link, baseUri)
        && uri.AbsolutePath == "/"
        && uri.Query.Length == 0;

    private static bool TryParseWebLink(string? link, out Uri uri)
    {
        uri = null!;
        if (string.IsNullOrWhiteSpace(link)) return false;
        return WebUri.TryCreateAbsolute(WebUtility.HtmlDecode(link.Trim()), out uri!)
               && uri.Scheme is "http" or "https";
    }

    /// <summary>
    /// Quita únicamente los enlaces internos NUEVOS que apuntan a un artículo
    /// inexistente. Los enlaces internos que ya estaban en el artículo se conservan
    /// aunque estén caídos, tal como exige el flujo de corrección.
    /// </summary>
    public static int RemoveUnknownInternalLinks(
        IReadOnlyList<ContentBlockDto> blocks,
        IReadOnlySet<string> knownSlugs,
        IReadOnlySet<string> preservedUrls,
        Uri? baseUri = null)
    {
        var removed = 0;

        string Transform(string? html)
        {
            if (string.IsNullOrWhiteSpace(html)) return html ?? string.Empty;

            return AnchorRegex.Replace(html, match =>
            {
                var raw = WebUtility.HtmlDecode(ExtractHrefValue(match)).Trim();
                if (!IsInternalLink(raw, baseUri)) return match.Value;

                var canonical = CanonicalLink(raw, baseUri);
                if (canonical is not null && preservedUrls.Contains(canonical))
                    return match.Value;

                var slug = ExtractArticleSlug(raw, baseUri);
                if (slug is null || knownSlugs.Contains(slug)) return match.Value;

                removed++;
                return match.Groups[4].Value;
            });
        }

        TransformHtmlFields(blocks, Transform);
        return removed;
    }

    /// <summary>Slug de un enlace con la forma /articulos/{slug}, o <c>null</c>. No mira de quién es el dominio.</summary>
    public static string? ExtractArticleSlug(string raw, Uri? baseUri) =>
        ExtractArticleSegments(raw, baseUri, baseUri) is [_, var slug, ..] ? slug : null;

    /// <summary>
    /// Los segmentos de la ruta de un enlace que va a /articulos/…, o <c>null</c> si va a otra parte. Un enlace relativo se
    /// resuelve como el navegador, desde <paramref name="pageUri"/> (la página donde está escrito).
    /// </summary>
    public static string[]? ExtractArticleSegments(string raw, Uri? baseUri, Uri? pageUri)
    {
        var value = WebUtility.HtmlDecode(raw.Trim());

        if (value.StartsWith("//", StringComparison.Ordinal) && baseUri is not null)
            value = $"{baseUri.Scheme}:{value}";
        else if (value.StartsWith("~/", StringComparison.Ordinal))
            value = value[1..];

        var origin = pageUri ?? baseUri;
        if (!WebUri.TryCreateAbsolute(value, out var uri) &&
            (origin is null || !Uri.TryCreate(origin, value, out uri)))
        {
            return null;
        }

        var segments = uri.AbsolutePath
            .Split('/', StringSplitOptions.RemoveEmptyEntries);

        return segments.Length >= 2 &&
               string.Equals(segments[0], "articulos", StringComparison.OrdinalIgnoreCase)
            ? segments
            : null;
    }

    private static string NormalizeHost(string host) =>
        host.StartsWith("www.", StringComparison.OrdinalIgnoreCase) ? host[4..] : host;

    /// <summary>
    /// Forma canónica de un enlace para comparar el href del contenido con la URL
    /// normalizada que devuelve el comprobador (sin fragmento ni barra final).
    /// </summary>
    private static string? CanonicalLink(string? link, Uri? baseUri)
    {
        if (string.IsNullOrWhiteSpace(link)) return null;

        var raw = WebUtility.HtmlDecode(link.Trim());
        if (raw.StartsWith('#')) return null;

        if (raw.StartsWith("//", StringComparison.Ordinal) && baseUri is not null)
            raw = $"{baseUri.Scheme}:{raw}";
        else if (raw.StartsWith("~/", StringComparison.Ordinal))
            raw = raw[1..];

        if (!WebUri.TryCreateAbsolute(raw, out var uri) &&
            (baseUri is null || !Uri.TryCreate(baseUri, raw, out uri)))
        {
            return raw.TrimEnd('/');
        }

        return $"{uri.Scheme.ToLowerInvariant()}://{uri.Host.ToLowerInvariant()}:{uri.Port}" +
               $"{uri.AbsolutePath.TrimEnd('/')}{uri.Query}";
    }

    private static IEnumerable<string> ExtractHrefs(string html)
    {
        foreach (Match match in HrefRegex.Matches(html))
        {
            var url = WebUtility.HtmlDecode(ExtractHrefValue(match)).Trim();
            if (IsCheckableLink(url)) yield return url;
        }
    }

    private static IEnumerable<string> EnumerateHtml(IReadOnlyList<ContentBlockDto> blocks)
    {
        foreach (var block in blocks)
        {
            switch (block)
            {
                case ContentParagraphBlockDto p:
                    yield return p.Text;
                    break;
                case ContentHeadingBlockDto h:
                    yield return h.Text;
                    break;
                case ContentQuoteBlockDto q:
                    if (!string.IsNullOrWhiteSpace(q.Text)) yield return q.Text;
                    if (!string.IsNullOrWhiteSpace(q.Attribution)) yield return q.Attribution;
                    if (!string.IsNullOrWhiteSpace(q.SourceUrl)) yield return AsAnchor(q.SourceUrl);
                    break;
                case ContentCalloutBlockDto c:
                    if (!string.IsNullOrWhiteSpace(c.Title)) yield return c.Title;
                    if (!string.IsNullOrWhiteSpace(c.Text)) yield return c.Text;
                    break;
                case ContentBulletListBlockDto l:
                    foreach (var item in l.Items)
                        if (!string.IsNullOrWhiteSpace(item)) yield return item;
                    break;
                case ContentOrderedListBlockDto l:
                    foreach (var item in l.Items)
                        if (!string.IsNullOrWhiteSpace(item)) yield return item;
                    break;
                case ContentTableBlockDto t:
                    foreach (var header in t.Headers)
                        if (!string.IsNullOrWhiteSpace(header)) yield return header;
                    foreach (var row in t.Rows)
                        foreach (var cell in row)
                            if (!string.IsNullOrWhiteSpace(cell)) yield return cell;
                    break;
                case ContentFaqBlockDto f:
                    foreach (var item in f.Questions)
                        if (!string.IsNullOrWhiteSpace(item.Answer)) yield return item.Answer;
                    break;
                case ContentCtaBlockDto c:
                    if (!string.IsNullOrWhiteSpace(c.Url)) yield return AsAnchor(c.Url);
                    break;
            }
        }
    }

    private static bool IsCheckableLink(string? url)
    {
        if (string.IsNullOrWhiteSpace(url)) return false;
        if (url.StartsWith('#')) return false;
        if (url.StartsWith("mailto:", StringComparison.OrdinalIgnoreCase) ||
            url.StartsWith("tel:", StringComparison.OrdinalIgnoreCase) ||
            url.StartsWith("javascript:", StringComparison.OrdinalIgnoreCase) ||
            url.StartsWith("data:", StringComparison.OrdinalIgnoreCase) ||
            url.StartsWith("ftp:", StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        if (WebUri.TryCreateAbsolute(url, out var absolute))
            return absolute.Scheme is "http" or "https";

        // Enlaces relativos del propio sitio: /ruta, ~/ruta o ruta/sin-esquema.
        return !url.Contains("://", StringComparison.Ordinal);
    }
}
