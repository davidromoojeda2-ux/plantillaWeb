using Application.DTOs.ContentBlocks;
using Domain.Content;

namespace Application.Services;

/// <summary>
/// Datos personales en el texto de un artículo, incluidos los enlaces a un correo o a un teléfono. Es un aviso y no repite el dato:
/// el contacto de un organismo puede ser correcto, y lo decide una persona.
/// </summary>
internal static class PersonalDataReview
{
    /// <summary>El aviso y sus bloques, o <c>null</c> si no hay ninguno.</summary>
    public static (string Message, IReadOnlyList<int>? Blocks)? Describe(
        string? title, string? summary, IReadOnlyList<ContentBlockDto> blocks)
    {
        var head = PersonalData.KindsIn(title).Concat(PersonalData.KindsIn(summary)).ToList();
        var found = Enumerable.Range(0, blocks.Count).Select(i => (Index: i, Kinds: KindsIn(blocks[i]))).Where(b => b.Kinds.Count > 0).ToList();
        var kinds = head.Concat(found.SelectMany(b => b.Kinds)).Distinct().ToList();
        if (kinds.Count == 0) return null;

        var places = (head.Count > 0 ? new[] { "el título o el resumen" } : []).Concat(found.Select(b => $"el bloque {b.Index + 1}"));
        return ($"Hay {string.Join(" y ", kinds)} en {string.Join(", ", places)}. Si es de una persona, quítalo.",
            found.Count > 0 ? [.. found.Select(b => b.Index)] : null);
    }

    private static IReadOnlyList<string> KindsIn(ContentBlockDto block) =>
    [
        .. GeneratedArticleText.AllTextsOf(block).Select(GeneratedArticleText.Plain)
            .Concat(ArticleFormValidator.ContactLinksOf(block))
            .SelectMany(PersonalData.KindsIn).Distinct()
    ];
}
