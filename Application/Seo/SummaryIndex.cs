using Application.Services;
using Domain.Entities;

namespace Application.Seo;

public enum SummaryRepetitionReason { Identical, Phrase, Start }

/// <summary>Lo que un resumen repite de otros artículos publicados.</summary>
/// <param name="Text">Las palabras repetidas, sin tildes ni signos.</param>
/// <param name="Articles">En cuántos artículos sale, contando este.</param>
public sealed record SummaryRepetition(SummaryRepetitionReason Reason, string Text, int Articles);

/// <summary>
/// Resúmenes de los artículos publicados, para saber si uno se parece demasiado a los demás. Compara palabras sin
/// tildes, mayúsculas ni signos.
/// </summary>
public sealed class SummaryIndex
{
    private const int StartWords = 3;
    private const int PhraseWords = 6;
    private const int PhraseArticles = 5;
    private const int MinStarts = 4;

    private readonly Dictionary<string, HashSet<string>> _full = new(StringComparer.Ordinal);
    private readonly Dictionary<string, HashSet<string>> _phrases = new(StringComparer.Ordinal);
    private readonly Dictionary<string, HashSet<string>> _starts = new(StringComparer.Ordinal);
    private readonly int _maxStarts;

    public SummaryIndex(IReadOnlyCollection<Article> published)
    {
        _maxStarts = Math.Max(MinStarts, published.Count / 25);
        foreach (var article in published)
        {
            var words = WordsOf(article.Summary);
            if (words.Length == 0) continue;

            Add(_full, string.Join(' ', words), article.Id);
            foreach (var phrase in PhrasesOf(words)) Add(_phrases, phrase, article.Id);
            if (StartOf(words) is { } start) Add(_starts, start, article.Id);
        }
    }

    /// <summary>El motivo más concreto, o <c>null</c>. Un artículo no se compara consigo mismo.</summary>
    /// <param name="articleId"><c>null</c> en un artículo nuevo.</param>
    public SummaryRepetition? Find(string? articleId, string? summary)
    {
        var words = WordsOf(summary);
        if (words.Length == 0) return null;

        var full = string.Join(' ', words);
        if (Count(_full, full, articleId) is > 1 and var same)
            return new(SummaryRepetitionReason.Identical, full, same);

        var phrase = PhrasesOf(words)
            .Select(p => (Text: p, Articles: Count(_phrases, p, articleId)))
            .Where(p => p.Articles >= PhraseArticles)
            .OrderByDescending(p => p.Articles)
            .FirstOrDefault();
        if (phrase.Text is not null) return new(SummaryRepetitionReason.Phrase, phrase.Text, phrase.Articles);

        return StartOf(words) is { } start && Count(_starts, start, articleId) is var starts && starts > _maxStarts
            ? new(SummaryRepetitionReason.Start, start, starts)
            : null;
    }

    private static string[] WordsOf(string? text) =>
        SlugGenerator.Slugify(text).Split('-', StringSplitOptions.RemoveEmptyEntries);

    private static IEnumerable<string> PhrasesOf(string[] words) =>
        Enumerable.Range(0, Math.Max(0, words.Length - PhraseWords + 1))
            .Select(i => string.Join(' ', words, i, PhraseWords));

    private static string? StartOf(string[] words) =>
        words.Length < StartWords ? null : string.Join(' ', words, 0, StartWords);

    private static void Add(Dictionary<string, HashSet<string>> index, string key, string articleId)
    {
        if (!index.TryGetValue(key, out var ids)) index[key] = ids = [];
        ids.Add(articleId);
    }

    /// <summary>Los demás publicados que lo tienen, más este.</summary>
    private static int Count(Dictionary<string, HashSet<string>> index, string key, string? articleId) =>
        1 + (index.TryGetValue(key, out var ids) ? ids.Count(id => id != articleId) : 0);
}
