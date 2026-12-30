using Application.DTOs.Automation;
using Application.DTOs.ContentBlocks;
using Application.Mappers;
using Application.Seo;
using Domain.Content;

namespace Application.Services;

/// <summary>
/// Lo que debe cumplir cualquier texto escrito por la IA, al generar, reescribir o corregir: título y resumen con las medidas del
/// panel SEO, sin anunciar el tono, sin repetir la frase clave y sin experiencia inventada. Cada error sirve de indicación para el reintento.
/// </summary>
internal static class GeneratedTextRules
{
    private const int MinPhraseWords = 3;
    private const int MinRepetitions = 4;
    private const int WordsPerRepetition = 300;
    private const int MinCaseWords = 3;

    private static readonly HashSet<string> Fillers =
        ["para", "como", "cuando", "cuanto", "cuanta", "cuantos", "desde", "hasta", "entre", "sobre", "segun", "donde", "cual", "cuales", "este", "esta", "todo", "todos"];

    /// <param name="keyword">Palabra clave principal; sin ella se mira el título.</param>
    /// <param name="hasExperience">Hay un caso real aportado: no se busca experiencia inventada.</param>
    /// <param name="original">El artículo del que parte una corrección: la experiencia que ya contaba no la ha escrito la IA.</param>
    public static IEnumerable<string> Check(
        GeneratedArticle article, string? keyword, bool hasExperience, GeneratedArticle? original = null)
    {
        if (CheckTitle(article.Title.Trim()) is { } title) yield return title;
        if (CheckSummary(article.Summary.Trim()) is { } summary) yield return summary;

        var blocks = article.Blocks ?? [];
        foreach (var leak in ToneLeakDetector.Find(article.Title, article.Summary, blocks).Where(IsEditable))
            yield return $"En {leak.Place} se anuncia el tono en vez de usarlo: «{leak.Quote}». Quita esa fórmula.";

        if (CheckRepetition(article, string.IsNullOrWhiteSpace(keyword) ? article.Title : keyword) is { } repetition)
            yield return repetition;

        if (hasExperience) yield break;
        var written = original is null
            ? []
            : FabricatedExperienceDetector.Find(original.Title, original.Summary, original.Blocks).Select(c => c.Quote).ToHashSet();
        foreach (var claim in FabricatedExperienceDetector.Find(article.Title, article.Summary, blocks).Where(c => IsEditable(c) && !written.Contains(c.Quote)))
            yield return $"En {claim.Place} se cuenta como real una experiencia que nadie ha aportado: «{claim.Quote}». Quítala o preséntala como un ejemplo hipotético.";

        // Al corregir, hay bloques que la IA no reescribe: no sirve de nada pedírselo.
        bool IsEditable(TextFinding finding) =>
            original is null || finding.BlockIndex is not { } index || !CorrectionScope.IsPreserved(blocks[index]);
    }

    /// <summary>Una sola marca de experiencia pendiente si hace falta un caso real; ninguna si no.</summary>
    /// <param name="single">Al reescribir, el original puede traer varias y todas valen.</param>
    public static string? CheckExperienceGap(GeneratedArticle article, bool required, bool single = true)
    {
        var gaps = GeneratedArticleText.Of(article).Sum(field => PendingMarkers.ExperienceIn(field.Text).Count);
        return (required, gaps) switch
        {
            (true, 0) => "Falta una sección con la marca [EXPERIENCIA PENDIENTE: …] que diga qué caso real haría falta.",
            (true, > 1) when single => $"Hay {gaps} marcas [EXPERIENCIA PENDIENTE: …]: deja una sola.",
            (false, > 0) => "Quita la marca [EXPERIENCIA PENDIENTE: …]: este artículo no lleva ninguna.",
            _ => null
        };
    }

    /// <summary>Marcas de experiencia que siguen en el texto aunque hay un caso con el que redactarlas.</summary>
    public static IEnumerable<string> CheckUnresolvedGaps(IEnumerable<ContentBlockDto> blocks) =>
        blocks.Where(block => !CorrectionScope.IsPreserved(block))
            .SelectMany(GeneratedArticleText.MarkersOf)
            .Where(PendingMarkers.IsExperience)
            .Distinct()
            .Select(gap => $"Sigue la marca {gap}: sustitúyela por una sección con el caso real aportado.");

    /// <summary>
    /// El texto cuenta el caso: usa al menos <see cref="MinCaseWords"/> palabras suyas que el original no tenía. Es una señal, no una prueba,
    /// pero basta para notar que la IA ha borrado la marca sin escribir nada en su lugar.
    /// </summary>
    public static bool TellsCase(GeneratedArticle article, GeneratedArticle original, ExperienceMaterial material)
    {
        var known = WordsOf(GeneratedArticleText.Of(original).Select(f => f.Text)).ToHashSet();
        var own = WordsOf([ExperienceMapper.Story(material), material.Attribution]).Where(word => !known.Contains(word)).ToHashSet();
        return WordsOf(GeneratedArticleText.Of(article).Select(f => f.Text)).Distinct().Count(own.Contains) >= Math.Min(MinCaseWords, own.Count);
    }

    /// <summary>
    /// Devuelve las marcas que la IA ha quitado sin poder resolverlas: sin ellas, el artículo se podría publicar incompleto. Las de
    /// experiencia no vuelven si se ha escrito el caso (<paramref name="caseTold"/>) o si la IA solo las ha dicho con otras palabras.
    /// </summary>
    public static void RestoreMarkers(GeneratedArticle article, GeneratedArticle original, bool caseTold)
    {
        if (LosesMarker(article.Title, original.Title)) article.Title = original.Title;
        if (LosesMarker(article.Summary, original.Summary)) article.Summary = original.Summary;

        var kept = article.Blocks.SelectMany(GeneratedArticleText.MarkersOf).ToList();
        var lost = original.Blocks
            .SelectMany((block, index) => GeneratedArticleText.MarkersOf(block).Select(marker => (Marker: marker, Index: index)))
            .Where(item => !kept.Remove(item.Marker))
            .ToList();
        var reworded = kept.Count(PendingMarkers.IsExperience);

        // A la misma altura del texto: una reescritura puede tener muchos más bloques que el original.
        var count = article.Blocks.Count;
        var others = Math.Max(1, original.Blocks.Count - lost.Select(item => item.Index).Distinct().Count());
        var (inserted, skipped, last) = (0, 0, -1);
        foreach (var (marker, index) in lost)
        {
            var at = Math.Min(count, (index - skipped) * count / others) + inserted;
            if (index != last) (skipped, last) = (skipped + 1, index);
            if (PendingMarkers.IsExperience(marker) && (caseTold || reworded-- > 0)) continue;
            article.Blocks.Insert(at, new ContentParagraphBlockDto { Text = marker });
            inserted++;
        }
    }

    private static bool LosesMarker(string text, string original) =>
        PendingMarkers.In(original).Except(PendingMarkers.In(text)).Any();

    private static IEnumerable<string> WordsOf(IEnumerable<string> texts) =>
        texts.SelectMany(text => SlugGenerator.Slugify(PendingMarkers.Without(text)).Split('-'))
            .Where(word => (word.Length > 3 && !Fillers.Contains(word)) || (word.Length > 1 && word.All(char.IsAsciiDigit)));

    private static string? CheckTitle(string title) => title.Length switch
    {
        0 => "Falta el título del artículo.",
        < SeoRules.MinTitle => $"El título tiene {title.Length} caracteres y el mínimo es {SeoRules.MinTitle}. Hazlo más concreto.",
        > SeoRules.MaxTitle => $"El título tiene {title.Length} caracteres y el máximo es {SeoRules.MaxTitle}. Escribe uno más corto.",
        _ => SeoRules.SuffixCut(title) is { } cut ? $"{cut} Escribe uno más corto." : null
    };

    private static string? CheckSummary(string summary) => summary.Length switch
    {
        0 => "Falta el resumen (\"summary\").",
        < SeoRules.MinSummary or > SeoRules.MaxSummary =>
            $"El resumen tiene {summary.Length} caracteres y debe tener entre {SeoRules.MinSummary} y {SeoRules.MaxSummary}.",
        _ => ToneLeakDetector.OpenerOf(summary) is { } opener
            ? $"El resumen empieza por «{opener}». Empieza por la respuesta o el dato principal."
            : null
    };

    // Un tema de una o dos palabras («placas solares») sale muchas veces sin que el texto sea repetitivo: no se cuenta.
    private static string? CheckRepetition(GeneratedArticle article, string phrase)
    {
        var slug = SlugGenerator.Slugify(GeneratedArticleText.Plain(phrase));
        if (slug.Split('-').Count(word => word.Length > 3 && !Fillers.Contains(word)) < MinPhraseWords) return null;

        var times = GeneratedArticleText.Of(article).Sum(field => Count($"-{SlugGenerator.Slugify(field.Text)}-", $"-{slug}-"));
        var max = Math.Max(MinRepetitions, GeneratedArticleText.CountWords(article) / WordsPerRepetition);
        return times > max
            ? $"La frase «{phrase.Trim()}» sale {times} veces y el máximo es {max}. Usa variantes y sinónimos."
            : null;
    }

    private static int Count(string text, string phrase)
    {
        var count = 0;
        // El guion final de una aparición puede ser el inicial de la siguiente.
        for (var i = text.IndexOf(phrase, StringComparison.Ordinal); i >= 0; i = text.IndexOf(phrase, i + phrase.Length - 1, StringComparison.Ordinal))
            count++;
        return count;
    }
}
