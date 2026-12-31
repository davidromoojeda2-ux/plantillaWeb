using Application.DTOs;
using Application.DTOs.ContentBlocks;
using Application.Mappers;
using Domain.Content;

namespace Application.Services;

/// <summary>
/// Lo que el editor avisa sobre la experiencia propia, las fuentes y los datos personales. Nunca impide guardar: quien escribe puede contar algo que vivió.
/// </summary>
internal static class ExperienceReview
{
    public static IEnumerable<ArticleValidationIssue> Check(
        string? title, string? summary, IReadOnlyList<ContentBlockDto> blocks, ExperienceMaterialDto? material)
    {
        var state = ExperienceMaterialState.Of(material);
        var usable = state is { Missing: null };

        var gaps = Enumerable.Range(0, blocks.Count)
            .Where(i => GeneratedArticleText.MarkersOf(blocks[i]).Any(PendingMarkers.IsExperience))
            .ToLookup(i => usable && !CorrectionScope.IsPreserved(blocks[i]));
        if (gaps[true].Any())
            yield return Warning(ArticleIssueCode.ExperiencePending,
                "Falta redactar la experiencia. «Corregir con IA» sustituye la marca por el caso de «Experiencia propia».", [.. gaps[true]]);
        if (gaps[false].Any())
            yield return Warning(ArticleIssueCode.ExperienceMissing, state switch
            {
                null => "Falta un caso real. Rellena «Experiencia propia» o escríbelo tú en lugar de la marca.",
                { Missing: { } missing } => $"El caso de «Experiencia propia» no se puede usar todavía: {missing}",
                _ => "Falta un caso real donde «Corregir con IA» no escribe. Escríbelo tú en lugar de la marca."
            }, [.. gaps[false]]);

        if (!usable)
        {
            foreach (var claim in FabricatedExperienceDetector.Find(title, summary, blocks))
                yield return Warning(ArticleIssueCode.ExperienceClaim,
                    $"«{claim.Quote}» cuenta una experiencia. Si es real, añade el caso en «Experiencia propia»; si no, quítala o di que es un ejemplo.",
                    claim.BlockIndex is { } index ? [index] : null);
        }

        var figures = UnsourcedFigures.In(blocks);
        if (UnsourcedFigures.Describe(figures) is { } message)
            yield return Warning(ArticleIssueCode.UnsourcedFigures, message, figures);

        if (PersonalDataReview.Describe(title, summary, blocks) is { } personal)
            yield return Warning(ArticleIssueCode.PersonalData, personal.Message, personal.Blocks);
    }

    private static ArticleValidationIssue Warning(string code, string message, IReadOnlyList<int>? blocks) =>
        new(ArticleIssueSeverity.Warning, code, message, BlockIndexes: blocks);
}
