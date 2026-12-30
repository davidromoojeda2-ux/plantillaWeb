using Domain.ValueObjects;

namespace Domain.ContentBlocks;

/// <summary>Textos visibles de los bloques, sin HTML y en el orden en que se leen.</summary>
public static class ContentBlockText
{
    /// <summary>Textos para la búsqueda y el tiempo de lectura. No incluye el rótulo de los botones.</summary>
    public static IEnumerable<string> Of(ContentBlock block) => block switch
    {
        ContentParagraphBlock b => [b.Text.Text],
        ContentHeadingBlock b => [b.Text.Value],
        ContentOrderedListBlock b => b.Items.Select(i => i.Text),
        ContentBulletListBlock b => b.Items.Select(i => i.Text),
        ContentQuoteBlock b => [b.Text.Text, .. Optional(b.Attribution)],
        ContentCalloutBlock b => [.. Optional(b.Title), b.Text.Text],
        ContentImageBlock b => [b.Alt.Value, .. Optional(b.Caption), .. Optional(b.Credit)],
        ContentDocumentBlock b => [.. Optional(b.Title), .. Optional(b.Description)],
        ContentTableBlock b =>
            [.. b.Headers.Select(h => h.Value), .. Optional(b.Caption), .. b.Rows.SelectMany(row => row).Select(c => c.Value)],
        ContentCodeBlock b => [b.Code.Value],
        ContentFaqBlock b => b.Questions.SelectMany(q => new[] { q.Question.Value, q.Answer.Text }),
        ContentCtaBlock b => [.. Optional(b.Title), .. Optional(b.Text)],
        ContentVideoBlock b => [b.Title.Value],
        _ => []
    };

    /// <summary>Todo lo que ve quien lee, incluidos los rótulos de los botones.</summary>
    public static IEnumerable<string> AllOf(ContentBlock block) =>
        block is ContentCtaBlock cta ? Of(block).Append(cta.ButtonText.Value) : Of(block);

    private static IEnumerable<string> Optional(PlainText? text) => text is null ? [] : [text.Value];
}
