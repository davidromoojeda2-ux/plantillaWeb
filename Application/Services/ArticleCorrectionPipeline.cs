using Application.DTOs.Automation;
using Application.Interfaces;

namespace Application.Services;

/// <summary>Resultado de corregir con IA y verificar el estilo con las reglas del panel.</summary>
public sealed record ArticleCorrectionOutcome(
    GeneratedArticle Article,
    IReadOnlyList<ParagraphFinding> RemainingFindings,
    int Attempts)
{
    /// <summary>Normas de redacción que la corrección sigue sin cumplir.</summary>
    public IReadOnlyList<string> RemainingErrors { get; init; } = [];
}

/// <summary>
/// Orquesta la corrección con IA: reescribe, normaliza los párrafos y vuelve a
/// analizarlos con las mismas reglas que usa el panel. Si quedan hallazgos, reintenta
/// con instrucciones concretas por bloque en lugar de mensajes agregados.
/// </summary>
public static class ArticleCorrectionPipeline
{
    /// <summary>
    /// Mínimo dos intentos (uno de corrección y otro de verificación) y como máximo
    /// tres, siguiendo la configuración de reintentos de la automatización.
    /// </summary>
    private const int MinAttempts = 2;
    private const int MaxAttempts = 3;

    public static async Task<ArticleCorrectionOutcome> CorrectAsync(
        GeneratedArticle source,
        IReadOnlyList<string> issues,
        ArticleGenerationPlan plan,
        ArticleCorrectionRequest config,
        IAiArticleCorrector corrector,
        CancellationToken ct = default)
    {
        var maxAttempts = Math.Clamp(plan.MaxGenerationAttempts, MinAttempts, MaxAttempts);
        var profile = ParagraphStyleProfile.Resolve(
            plan.Template, plan.ParagraphStyles, plan.Language);

        var externalIssues = issues
            .Where(issue => !string.IsNullOrWhiteSpace(issue))
            .Select(issue => issue.Trim())
            .Distinct(StringComparer.Ordinal)
            .ToList();

        var current = source;
        var linkActions = new List<ArticleLinkAction>();
        var hasExperience = config.Experience is not null;
        var instructions = externalIssues
            .Concat(GeneratedTextRules.Check(source, keyword: null, hasExperience, original: source))
            .Concat(ParagraphStyle.DescribeFindingsForPrompt(
                ParagraphStyle.Analyze(source.Blocks, profile), source.Blocks, profile))
            .Distinct(StringComparer.Ordinal)
            .ToList();

        for (var attempt = 1; ; attempt++)
        {
            ct.ThrowIfCancellationRequested();

            var corrected = await corrector.CorrectAsync(new ArticleCorrectionRequest
            {
                Title = current.Title,
                Summary = current.Summary,
                Blocks = current.Blocks,
                Language = plan.Language,
                Template = plan.Template,
                ParagraphStyles = plan.ParagraphStyles,
                Issues = instructions,
                InternalLinks = config.InternalLinks,
                Experience = config.Experience,
                Temperature = config.Temperature,
                MaxTokens = config.MaxTokens,
                ApiKey = config.ApiKey,
                BaseUrl = config.BaseUrl,
                Model = config.Model
            }, ct);

            if (corrected.Blocks.Count == 0)
                throw new InvalidOperationException(
                    "La IA no devolvió bloques para el artículo. Inténtalo de nuevo.");

            // Misma normalización que la automatización y, además, fusión de párrafos
            // demasiado cortos: la corrección manual debe resolver los avisos, no solo
            // señalarlos.
            ParagraphNormalizer.Apply(corrected.Blocks, profile, mergeShort: true);

            if (string.IsNullOrWhiteSpace(corrected.Title)) corrected.Title = current.Title;
            if (string.IsNullOrWhiteSpace(corrected.Summary)) corrected.Summary = current.Summary;
            GeneratedTextRules.RestoreMarkers(corrected, source,
                caseTold: config.Experience is { } material && GeneratedTextRules.TellsCase(corrected, source, material));

            var findings = ParagraphStyle.Analyze(corrected.Blocks, profile);
            var errors = GeneratedTextRules.Check(corrected, keyword: null, hasExperience, original: source)
                .Concat(hasExperience ? GeneratedTextRules.CheckUnresolvedGaps(corrected.Blocks) : [])
                .ToList();

            linkActions = linkActions
                .Concat(corrected.LinkActions)
                .GroupBy(action => (action.Type, action.Url, action.Replacement))
                .Select(group => group.First())
                .ToList();

            if (findings.Count + errors.Count == 0 || attempt >= maxAttempts)
            {
                corrected.LinkActions = linkActions;
                return new ArticleCorrectionOutcome(corrected, findings, attempt) { RemainingErrors = errors };
            }

            current = corrected;
            instructions = errors
                .Concat(ParagraphStyle.DescribeFindingsForPrompt(findings, corrected.Blocks, profile))
                .ToList();
        }
    }
}
