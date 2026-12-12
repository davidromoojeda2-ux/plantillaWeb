using System.Globalization;
using System.Text;
using Domain.Entities;

namespace Application.Seo;

/// <summary>Un artículo publicado que merece un enlace, con el motivo en lenguaje llano.</summary>
public sealed record InternalLinkSuggestion(string ArticleId, string Title, string Slug, string Reason);

/// <summary>El artículo para el que se buscan enlaces. <c>ArticleId</c> y <c>Slug</c> son <c>null</c> en uno nuevo.</summary>
public sealed record LinkSuggestionTarget(
    string Title, IReadOnlyList<string> Tags, string? CategoryId, string? ArticleId = null, string? Slug = null);

/// <summary>
/// Sugiere enlaces internos entre los artículos publicados: palabras compartidas del título y las etiquetas,
/// y misma categoría. Sin coincidencias no devuelve nada: rellenar con los más recientes no serían sugerencias.
/// </summary>
public static class InternalLinkSuggestions
{
    private const int MinWordLength = 3;
    private const int MaxWordsInReason = 3;

    private static readonly HashSet<string> StopWords = new(StringComparer.Ordinal)
    {
        "a", "al", "algo", "algun", "alguna", "algunas", "alguno", "algunos", "ante", "antes", "aqui", "asi", "aun", "cada",
        "como", "con", "contra", "cual", "cuales", "cuando", "cuanto", "de", "del", "desde", "donde", "durante", "el", "ella",
        "ellas", "ellos", "en", "entre", "era", "eran", "es", "esa", "esas", "ese", "eso", "esos", "esta", "estan", "estar",
        "estas", "este", "esto", "estos", "fue", "guia", "ha", "han", "hasta", "hay", "la", "las", "le", "les", "lo", "los",
        "mas", "me", "mi", "mis", "mucho", "muy", "ni", "no", "nos", "nuestra", "nuestro", "otra", "otras", "otro", "otros",
        "para", "pero", "por", "porque", "que", "quien", "quienes", "se", "sea", "ser", "si", "sin", "sobre", "son", "su",
        "sus", "tambien", "tan", "tanto", "te", "tiene", "todo", "todos", "tu", "tus", "un", "una", "unas", "uno", "unos",
        "usar", "uso", "va", "vez", "y", "ya", "yo"
    };

    public static IReadOnlyList<InternalLinkSuggestion> For(
        LinkSuggestionTarget target,
        IEnumerable<Article> published,
        IReadOnlyCollection<string> alreadyLinkedSlugs,
        int take = 5)
    {
        var targetWords = WordsOf(target.Title, target.Tags);
        var linked = alreadyLinkedSlugs.ToHashSet(StringComparer.OrdinalIgnoreCase);

        return published
            .Where(a => a.Status == ArticleStatus.Publicado
                && a.Id != target.ArticleId
                && !string.Equals(a.Slug, target.Slug, StringComparison.OrdinalIgnoreCase)
                && !linked.Contains(a.Slug))
            .Select(a => Score(a, target, targetWords))
            .Where(s => s.Points > 0)
            .OrderByDescending(s => s.Points)
            .ThenByDescending(s => s.Article.PublishedAt)
            .ThenBy(s => s.Article.Title, StringComparer.CurrentCulture)
            .Take(take)
            .Select(s => new InternalLinkSuggestion(s.Article.Id, s.Article.Title, s.Article.Slug, s.Reason))
            .ToList();
    }

    private static (Article Article, int Points, string Reason) Score(
        Article candidate, LinkSuggestionTarget target, IReadOnlyList<Word> targetWords)
    {
        var candidateWords = WordsOf(candidate.Title, candidate.Tags);
        var shared = targetWords
            .Where(t => candidateWords.Any(c => t.Forms.Overlaps(c.Forms)))
            .Select(t => t.Text)
            .Distinct()
            .ToList();
        var sameCategory = target.CategoryId is not null && candidate.CategoryId == target.CategoryId;

        var reasons = new List<string>();
        if (shared.Count > 0) reasons.Add(Shared(shared));
        if (sameCategory) reasons.Add("Misma categoría");

        return (candidate, shared.Count * 2 + (sameCategory ? 1 : 0), string.Join(". ", reasons));
    }

    private static string Shared(List<string> words)
    {
        var quoted = words.Take(MaxWordsInReason).Select(w => $"«{w}»").ToList();
        var list = quoted.Count == 1 ? quoted[0] : string.Join(", ", quoted[..^1]) + " y " + quoted[^1];
        return (quoted.Count == 1 ? "Comparte la palabra " : "Comparte las palabras ") + list;
    }

    /// <summary>Una palabra como se escribió y las formas con las que se compara (singular y plural sencillos).</summary>
    private sealed record Word(string Text, HashSet<string> Forms);

    private static List<Word> WordsOf(string? title, IEnumerable<string> tags)
    {
        var words = new List<Word>();
        foreach (var token in Tokens(title).Concat(tags.SelectMany(Tokens)))
        {
            var plain = RemoveDiacritics(token);
            if (plain.Length < MinWordLength || StopWords.Contains(plain)) continue;

            var forms = new HashSet<string>(StringComparer.Ordinal) { plain };
            if (plain.Length > 3 && plain.EndsWith('s')) forms.Add(plain[..^1]);
            if (plain.Length > 4 && plain.EndsWith("es", StringComparison.Ordinal)) forms.Add(plain[..^2]);
            words.Add(new Word(token, forms));
        }

        return words;
    }

    private static IEnumerable<string> Tokens(string? text)
    {
        var current = new StringBuilder();
        foreach (var c in text ?? string.Empty)
        {
            if (char.IsLetterOrDigit(c)) current.Append(char.ToLowerInvariant(c));
            else if (current.Length > 0)
            {
                yield return current.ToString();
                current.Clear();
            }
        }

        if (current.Length > 0) yield return current.ToString();
    }

    private static string RemoveDiacritics(string text)
    {
        var decomposed = text.Normalize(NormalizationForm.FormD);
        var builder = new StringBuilder(decomposed.Length);
        foreach (var c in decomposed)
            if (CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark) builder.Append(c);

        return builder.ToString().Normalize(NormalizationForm.FormC);
    }
}
