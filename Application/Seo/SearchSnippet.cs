using System.Text;

namespace Application.Seo;

/// <summary>Un texto de la vista previa de Google, tal como se vería, y si Google lo recortaría.</summary>
public sealed record SnippetText(string Text, bool Truncated);

/// <summary>
/// Cómo recorta Google el título y la descripción. El título se mide en píxeles con los anchos de Arial a 20 px,
/// una estimación: Google no publica la regla. La descripción se recorta por caracteres.
/// </summary>
public static class SearchSnippet
{
    public const int TitleMaxWidth = 600;

    private const int FontSize = 20;
    private const int EllipsisUnits = 1000;
    private const string Ellipsis = "…";

    public static int TitleWidth(string text) => text.Sum(Units) * FontSize / 1000;

    public static SnippetText Title(string text)
    {
        if (TitleWidth(text) <= TitleMaxWidth) return new(text, false);

        var used = EllipsisUnits;
        var length = 0;
        foreach (var c in text)
        {
            used += Units(c);
            if (used * FontSize / 1000 > TitleMaxWidth) break;
            length++;
        }
        return new(Shorten(text, length), true);
    }

    public static SnippetText Description(string text) =>
        text.Length <= SeoRules.MaxSummary ? new(text, false) : new(Shorten(text, SeoRules.MaxSummary - 1), true);

    /// <summary>Corta en la última palabra entera que cabe en <paramref name="length"/> caracteres.</summary>
    private static string Shorten(string text, int length)
    {
        var cut = text[..length];
        var space = cut.LastIndexOf(' ');
        if (space > 0 && length < text.Length && text[length] != ' ') cut = cut[..space];
        return cut.TrimEnd(' ', ',', ';', ':', '-', '.') + Ellipsis;
    }

    /// <summary>Ancho de un carácter en milésimas de em (Arial). Las letras con tilde miden como su letra base.</summary>
    private static int Units(char c)
    {
        if (c > 127 && char.IsLetter(c))
        {
            var baseLetter = c.ToString().Normalize(NormalizationForm.FormD)[0];
            if (baseLetter < 128) c = baseLetter;
        }

        return c switch
        {
            'i' or 'j' or 'l' => 222,
            'f' or 't' or 'I' or ' ' or '.' or ',' or ':' or ';' or '/' or '!' or '|' => 278,
            'r' or '-' or '(' or ')' or '[' or ']' => 333,
            '"' => 355,
            'c' or 'k' or 's' or 'v' or 'x' or 'y' or 'z' or 'J' => 500,
            'L' => 556,
            'F' or 'T' or 'Z' => 611,
            'A' or 'B' or 'E' or 'K' or 'P' or 'S' or 'V' or 'X' or 'Y' or '&' => 667,
            'C' or 'D' or 'H' or 'N' or 'R' or 'U' => 722,
            'w' => 722,
            'G' or 'O' or 'Q' => 778,
            'm' => 833,
            'M' => 833,
            '%' => 889,
            'W' => 944,
            '—' or '…' => 1000,
            _ => 556
        };
    }
}
