using System.Text.Json;
using System.Text.RegularExpressions;
using Application.DTOs.ContentBlocks;
using Application.Mappers;
using Domain.ContentBlocks;

namespace Application.History;

public enum ChangeKind
{
    Igual,
    Anadido,
    Quitado,
    Modificado,

    /// <summary>El texto es el mismo; cambia la negrita, un enlace, la imagen u otro dato que no se lee.</summary>
    Formato
}

/// <summary>Trozo de texto igual, añadido o quitado. Es texto plano: quien lo pinta lo codifica.</summary>
public sealed record TextPart(string Text, ChangeKind Kind);

public sealed record BlockChange(ChangeKind Kind, string Type, IReadOnlyList<TextPart> Parts);

/// <summary>Compara dos cuerpos bloque a bloque y, dentro de un bloque modificado, palabra a palabra.</summary>
public static partial class ContentComparison
{
    /// <summary>Por encima, un bloque se muestra quitado y añadido entero en vez de comparar sus palabras.</summary>
    private const long MaxWordComparisons = 4_000_000;

    private const double MinSimilarity = 0.4;

    private sealed record Piece(string Key, string Type, string Text, string[] Tokens);

    public static IReadOnlyList<BlockChange> Compare(IReadOnlyList<ContentBlock> before, IReadOnlyList<ContentBlock> after)
    {
        var old = before.Select(ToPiece).ToList();
        var current = after.Select(ToPiece).ToList();
        var result = new List<BlockChange>();
        var removed = new List<Piece>();
        var added = new List<Piece>();

        foreach (var (kind, i, j) in Align(old.Select(p => p.Key).ToList(), current.Select(p => p.Key).ToList()))
        {
            switch (kind)
            {
                case ChangeKind.Quitado:
                    removed.Add(old[i]);
                    break;
                case ChangeKind.Anadido:
                    added.Add(current[j]);
                    break;
                default:
                    Flush();
                    result.Add(Whole(current[j], ChangeKind.Igual));
                    break;
            }
        }

        Flush();
        return result;

        // Entre dos bloques iguales, cada bloque quitado se empareja con el primero añadido que se le parezca.
        void Flush()
        {
            var next = 0;
            foreach (var piece in removed)
            {
                var match = added.FindIndex(next, candidate => IsSimilar(piece, candidate));
                if (match < 0)
                {
                    result.Add(Whole(piece, ChangeKind.Quitado));
                    continue;
                }

                for (; next < match; next++) result.Add(Whole(added[next], ChangeKind.Anadido));
                result.Add(Modified(piece, added[match]));
                next = match + 1;
            }

            for (; next < added.Count; next++) result.Add(Whole(added[next], ChangeKind.Anadido));
            removed.Clear();
            added.Clear();
        }
    }

    private static BlockChange Whole(Piece piece, ChangeKind kind) => new(kind, piece.Type, [new TextPart(piece.Text, kind)]);

    private static BlockChange Modified(Piece before, Piece after)
    {
        if (before.Text == after.Text)
            return new BlockChange(ChangeKind.Formato, after.Type, [new TextPart(after.Text, ChangeKind.Igual)]);

        if ((long)before.Tokens.Length * after.Tokens.Length > MaxWordComparisons)
        {
            return new BlockChange(ChangeKind.Modificado, after.Type,
                [new TextPart(before.Text, ChangeKind.Quitado), new TextPart(after.Text, ChangeKind.Anadido)]);
        }

        var parts = new List<TextPart>();
        foreach (var (kind, i, j) in Align(before.Tokens, after.Tokens))
        {
            var token = kind == ChangeKind.Quitado ? before.Tokens[i] : after.Tokens[j];
            if (parts.Count > 0 && parts[^1].Kind == kind)
                parts[^1] = parts[^1] with { Text = parts[^1].Text + token };
            else
                parts.Add(new TextPart(token, kind));
        }

        return new BlockChange(ChangeKind.Modificado, after.Type, parts);
    }

    private static bool IsSimilar(Piece a, Piece b)
    {
        if (a.Type != b.Type) return false;
        if (a.Text == b.Text) return true;

        var words = a.Tokens.Where(IsWord).GroupBy(t => t).ToDictionary(g => g.Key, g => g.Count());
        var common = 0;
        var total = words.Values.Sum();
        foreach (var word in b.Tokens.Where(IsWord))
        {
            total++;
            if (!words.TryGetValue(word, out var left) || left == 0) continue;
            words[word] = left - 1;
            common++;
        }

        return total > 0 && 2.0 * common / total >= MinSimilarity;
    }

    private static bool IsWord(string token) => !char.IsWhiteSpace(token[0]);

    /// <summary>Subsecuencia común más larga: devuelve cada elemento con su índice en las dos listas.</summary>
    private static IEnumerable<(ChangeKind Kind, int Before, int After)> Align(IReadOnlyList<string> a, IReadOnlyList<string> b)
    {
        // Lo que coincide al principio y al final no entra en la tabla: es casi todo en una edición normal.
        var start = 0;
        while (start < a.Count && start < b.Count && a[start] == b[start]) start++;
        var tail = 0;
        while (tail < a.Count - start && tail < b.Count - start && a[a.Count - 1 - tail] == b[b.Count - 1 - tail]) tail++;

        int rows = a.Count - start - tail, columns = b.Count - start - tail;
        var lengths = new int[rows + 1, columns + 1];
        for (var i = rows - 1; i >= 0; i--)
        {
            for (var j = columns - 1; j >= 0; j--)
            {
                lengths[i, j] = a[start + i] == b[start + j]
                    ? lengths[i + 1, j + 1] + 1
                    : Math.Max(lengths[i + 1, j], lengths[i, j + 1]);
            }
        }

        for (var i = 0; i < start; i++) yield return (ChangeKind.Igual, i, i);

        int x = 0, y = 0;
        while (x < rows || y < columns)
        {
            if (x < rows && y < columns && a[start + x] == b[start + y])
                yield return (ChangeKind.Igual, start + x++, start + y++);
            else if (y >= columns || (x < rows && lengths[x + 1, y] >= lengths[x, y + 1]))
                yield return (ChangeKind.Quitado, start + x++, -1);
            else
                yield return (ChangeKind.Anadido, -1, start + y++);
        }

        for (var i = tail; i > 0; i--) yield return (ChangeKind.Igual, a.Count - i, b.Count - i);
    }

    private static Piece ToPiece(ContentBlock block)
    {
        var (type, text) = Describe(block);
        return new Piece(
            JsonSerializer.Serialize<ContentBlockDto>(ContentBlockMapper.ToDto(block)), type, text,
            Tokens().Matches(text).Select(m => m.Value).ToArray());
    }

    private static (string Type, string Text) Describe(ContentBlock block) => block switch
    {
        ContentParagraphBlock b => ("Párrafo", b.Text.Text),
        ContentHeadingBlock b => ($"Título {b.Level}", b.Text.Value),
        ContentOrderedListBlock b => ("Lista numerada", Lines(b.Items.Select((item, i) => $"{i + 1}. {item.Text}"))),
        ContentBulletListBlock b => ("Lista", Lines(b.Items.Select(item => $"• {item.Text}"))),
        ContentQuoteBlock b => ("Cita", Lines([b.Text.Text, b.Attribution?.Value, b.SourceUrl?.Value])),
        ContentCalloutBlock b => ("Aviso", Lines([b.Title?.Value, b.Text.Text])),
        ContentImageBlock b => ("Imagen", Lines([b.Alt.Value, b.Caption?.Value, b.Credit?.Value])),
        ContentDocumentBlock b => ("Documento", Lines([b.Title?.Value, b.Description?.Value])),
        ContentTableBlock b => ("Tabla", Lines(
            [b.Caption?.Value, Row(b.Headers.Select(h => h.Value)), .. b.Rows.Select(row => Row(row.Select(c => c.Value)))])),
        ContentCodeBlock b => ("Código", b.Code.Value),
        ContentDividerBlock => ("Separador", string.Empty),
        ContentFaqBlock b => ("Preguntas frecuentes", Lines(b.Questions.SelectMany(q => new[] { q.Question.Value, q.Answer.Text }))),
        ContentCtaBlock b => ("Llamada a la acción", Lines([b.Title?.Value, b.Text?.Value, b.ButtonText.Value, b.Url?.Value])),
        ContentVideoBlock b => ("Vídeo", Lines([b.Title.Value, b.VideoId])),
        ContentAdBlock => ("Anuncio", string.Empty),
        _ => (block.Type, string.Empty)
    };

    private static string Lines(IEnumerable<string?> lines) =>
        string.Join('\n', lines.Where(line => !string.IsNullOrWhiteSpace(line)));

    private static string Row(IEnumerable<string> cells) => string.Join(" | ", cells);

    [GeneratedRegex(@"\s+|\S+")]
    private static partial Regex Tokens();
}
