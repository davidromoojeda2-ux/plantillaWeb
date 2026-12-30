using System.Text.Json;
using Application.Common;
using Application.Security;
using Application.DTOs;
using Application.DTOs.Automation;
using Application.DTOs.ContentBlocks;
using Application.Interfaces;
using Application.Mappers;
using Application.Serialization;
using Application.Services;
using static Application.Articles.ArticleLinkSets;

namespace Application.Articles;

// ─── Validación editorial ──────────────────────────────────────────────────────

public sealed record ValidateArticleQuery(
    string? Title,
    string? Summary,
    string? Slug,
    string? Author,
    string? CategoryId,
    string? CoverImageUrl,
    string? Status,
    string? BlocksJson,
    Uri BaseUri,
    ExperienceMaterialDto? Experience = null) : IQuery<ArticleValidationReport>
{
    /// <summary>
    /// Los únicos enlaces que se pueden visitar, si la IA acaba de escribir con un caso privado delante y nadie ha mirado aún el resultado
    /// (<see cref="ArticleCorrectionProposal.KnownLinks"/>). Los demás se avisan. <c>null</c>: todos.
    /// </summary>
    public IReadOnlyCollection<string>? KnownLinks { get; init; }
}

public sealed record ArticleValidationReport(
    IReadOnlyList<ArticleValidationIssue> Issues,
    IReadOnlyList<ArticleValidationIssue> BlockIssues,
    IReadOnlyList<string> Errors,
    IReadOnlyList<string> Warnings,
    IReadOnlyList<ArticleLinkCheckResult> Links,
    IReadOnlySet<string> InternalLinkUrls);

internal sealed class ValidateArticleHandler(IArticleLinkChecker checker, IAutomationService automation)
    : IQueryHandler<ValidateArticleQuery, ArticleValidationReport>
{
    public async Task<Result<ArticleValidationReport>> HandleAsync(ValidateArticleQuery query, CancellationToken ct = default)
    {
        var issues = new List<ArticleValidationIssue>();
        var blocks = new List<ContentBlockDto>();

        try
        {
            blocks = ContentBlockJson.Deserialize(query.BlocksJson);
        }
        catch (JsonException ex)
        {
            issues.Add(new ArticleValidationIssue(ArticleIssueSeverity.Error, "json", ex.Message, "contentBlocksEditor"));
        }

        var validation = ArticleFormValidator.Validate(
            query.Title, query.Summary, query.Slug, query.Author, query.CategoryId, query.CoverImageUrl, query.Status,
            blocks,
            blocks.Count > 0 ? await ArticleAiSettings.ResolveParagraphStyleAsync(automation) : null);

        issues.AddRange(validation.EffectiveIssues);
        var blockIssues = validation.EffectiveBlockIssues.ToList();
        foreach (var issue in ExperienceReview.Check(query.Title, query.Summary, blocks, query.Experience))
        {
            issues.Add(issue);
            blockIssues.AddRange((issue.BlockIndexes ?? []).Select(index => issue with { BlockIndexes = [index] }));
        }

        var known = query.KnownLinks is null ? null : Canonical(query.KnownLinks, query.BaseUri);
        var linksToCheck = new List<string>();
        foreach (var link in validation.Links)
        {
            if (known is null || known.Contains(ArticleFormValidator.CanonicalizeLink(link, query.BaseUri)))
            {
                linksToCheck.Add(link);
                continue;
            }

            var issue = new ArticleValidationIssue(ArticleIssueSeverity.Warning, ArticleIssueCode.UncheckedLink,
                $"Enlace nuevo de la IA, sin comprobar: {link}. Mira que no lleve datos del caso y pulsa «Validar».",
                BlockIndexes: ArticleFormValidator.FindBlocksWithLink(blocks, link, query.BaseUri), Url: link);
            issues.Add(issue);
            blockIssues.AddRange((issue.BlockIndexes ?? []).Select(index => issue with { BlockIndexes = [index] }));
        }
        if (!string.IsNullOrWhiteSpace(query.CoverImageUrl))
            linksToCheck.Add(query.CoverImageUrl);

        var baseUri = query.BaseUri;
        var links = await checker.CheckAsync(linksToCheck, baseUri, ct);

        foreach (var link in links)
        {
            if (!link.IsBroken && !link.IsWarning) continue;

            var isCover = !string.IsNullOrWhiteSpace(query.CoverImageUrl)
                && string.Equals(link.Url, query.CoverImageUrl, StringComparison.Ordinal);

            var issue = new ArticleValidationIssue(
                link.IsBroken ? ArticleIssueSeverity.Error : ArticleIssueSeverity.Warning,
                "link",
                link.IsBroken
                    ? $"Enlace caído: {link.Url} ({link.Detail ?? link.Status})."
                    : $"Enlace restringido: {link.Url} ({link.StatusCode}).",
                isCover ? "coverImageUrlInput" : null,
                isCover ? null : ArticleFormValidator.FindBlocksWithLink(blocks, link.Url, baseUri),
                link.Url);

            issues.Add(issue);
            if (!isCover && issue.BlockIndexes is { Count: > 0 })
                blockIssues.AddRange(issue.BlockIndexes.Select(index => issue with { BlockIndexes = [index] }));
        }

        blockIssues = blockIssues
            .GroupBy(issue => (issue.Code, issue.Message, Index: issue.BlockIndexes?.FirstOrDefault() ?? -1, issue.Url))
            .Select(group => group.First())
            .OrderBy(issue => issue.BlockIndexes![0])
            .ThenBy(issue => issue.Code, StringComparer.Ordinal)
            .ToList();

        // La corrección con IA no toca los enlaces internos; el editor necesita saber cuáles son.
        var internalLinkUrls = issues.Select(issue => issue.Url)
            .Concat(links.Select(link => link.Url))
            .Where(url => url is not null && ArticleFormValidator.IsInternalLink(url, baseUri))
            .Select(url => url!)
            .ToHashSet(StringComparer.Ordinal);

        var (errors, warnings) = ArticleFormValidator.SplitBySeverity(issues);
        return new ArticleValidationReport(issues, blockIssues, errors, warnings, links, internalLinkUrls);
    }
}

// ─── Corrección con IA (propone; la persona confirma en el editor) ─────────────

/// <summary>Observación del panel de validación que se manda a corregir.</summary>
public sealed record ArticleCorrectionIssue(string? Code, string? Message, string? Severity = null, string? Url = null);

[RequiresPermission(Permission.ArticlesWrite)]
public sealed record CorrectArticleWithAiCommand(
    string? Title,
    string? Summary,
    string? BlocksJson,
    IReadOnlyList<ArticleCorrectionIssue> Issues,
    Uri BaseUri,
    string? ArticleId = null,
    ExperienceMaterialDto? Experience = null) : ICommand<ArticleCorrectionProposal>
{
    /// <summary>Los <see cref="ArticleCorrectionProposal.KnownLinks"/> de una corrección anterior cuyo resultado nadie ha validado aún.</summary>
    public IReadOnlyCollection<string>? KnownLinks { get; init; }
}

public sealed record ProposedLinkAction(string Type, string Url, string? Replacement, string? Reason, bool Verified, string Validation);

public sealed record ArticleCorrectionProposal(
    string Title,
    string Summary,
    IReadOnlyList<string> Tags,
    string BlocksJson,
    IReadOnlyList<ProposedLinkAction> LinkActions,
    int RemainingStyleIssues,
    int Attempts)
{
    /// <summary>Normas de redacción que la propuesta sigue sin cumplir.</summary>
    public IReadOnlyList<string> RemainingErrors { get; init; } = [];

    /// <summary>
    /// Los enlaces que ya estaban antes de la IA, si tuvo delante un caso privado: uno nuevo podría llevarlo escrito, y visitarlo lo
    /// enviaría fuera. Se dicen los conocidos y no los nuevos porque el editor rehace el HTML y cambia cómo se leen. <c>null</c>: sin caso.
    /// </summary>
    public IReadOnlyCollection<string>? KnownLinks { get; init; }
}

internal sealed class CorrectArticleWithAiHandler(
    IAutomationService automation,
    IArticleService articles,
    IAiArticleCorrector corrector,
    IArticleLinkChecker checker) : ICommandHandler<CorrectArticleWithAiCommand, ArticleCorrectionProposal>
{
    public async Task<Result<ArticleCorrectionProposal>> HandleAsync(CorrectArticleWithAiCommand command, CancellationToken ct = default)
    {
        var settings = await automation.GetSettingsAsync();
        if (string.IsNullOrWhiteSpace(settings.AiApiKey))
            return Error.Validation(ArticleAiSettings.AiNotConfigured);

        if (!ArticleLinkTools.TryReadBlocks(command.BlocksJson, out var blocks, out var blocksError))
            return Error.Validation(blocksError!);

        var plan = ArticleGenerationPlanner.FromSettings(settings);
        var internalLinks = await articles.GetInternalLinkCandidatesAsync(command.Title ?? string.Empty, excludeArticleId: command.ArticleId) ?? [];
        var baseUri = command.BaseUri;

        var issues = command.Issues
            // El panel agrupa el estilo en mensajes sin bloque; el pipeline los regenera con el índice y el detalle exactos.
            .Where(issue => !(issue.Code?.StartsWith("style-", StringComparison.Ordinal) ?? false))
            // Los enlaces internos no se corrigen con IA: se conservan tal cual.
            .Where(issue => !ShouldSkipIssue(issue, baseUri))
            .Where(issue => !ArticleIssueCode.NeedsPerson(issue.Code))
            .Select(issue => issue.Message?.Trim())
            .Where(message => !string.IsNullOrWhiteSpace(message))
            .Select(message => message!)
            .ToList();

        var experience = ExperienceMapper.Usable(command.Experience);
        ArticleCorrectionOutcome outcome;
        try
        {
            outcome = await ArticleCorrectionPipeline.CorrectAsync(
                new GeneratedArticle { Title = command.Title ?? string.Empty, Summary = command.Summary ?? string.Empty, Blocks = blocks },
                issues,
                plan,
                new ArticleCorrectionRequest
                {
                    InternalLinks = internalLinks,
                    Experience = experience,
                    Temperature = plan.Temperature,
                    MaxTokens = plan.MaxTokens,
                    ApiKey = settings.AiApiKey,
                    BaseUrl = settings.AiBaseUrl,
                    Model = settings.AiModel
                },
                corrector,
                ct);
        }
        catch (OperationCanceledException) when (!ct.IsCancellationRequested)
        {
            return Error.Failure(ArticleAiSettings.AiNoResponse);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            return Error.Failure($"No se pudo corregir el artículo: {ex.Message}");
        }

        var corrected = outcome.Article;

        // La IA propone cambios, pero no se aplican aquí: se validan y se devuelven para que el usuario
        // los confirme. Antes, se restauran los href originales por si el modelo los cambió por su cuenta.
        ArticleFormValidator.RestoreLinkHrefs(corrected.Blocks, blocks);

        // La IA no debe inventar enlaces internos: solo se admiten artículos que existen y los internos que ya estaban.
        var preservedInternalLinks = ArticleFormValidator.ExtractLinks(blocks)
            .Where(link => ArticleFormValidator.IsInternalLink(link, baseUri))
            .Select(link => ArticleFormValidator.CanonicalizeLink(link, baseUri))
            .Where(canonical => canonical is not null)
            .Select(canonical => canonical!)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);
        var allowedSlugs = internalLinks.Select(link => link.Slug).ToHashSet(StringComparer.OrdinalIgnoreCase);
        ArticleFormValidator.RemoveUnknownInternalLinks(corrected.Blocks, allowedSlugs, preservedInternalLinks, baseUri);

        // Solo se consideran enlaces externos: los internos se dejan intactos.
        var externalActions = corrected.LinkActions
            .Where(action => !ArticleFormValidator.IsInternalLink(action.Url, baseUri))
            .ToList();
        var correctedLinks = ArticleFormValidator.ExtractLinks(corrected.Blocks)
            .Where(link => !ArticleFormValidator.IsInternalLink(link, baseUri))
            .ToList();

        // Con un caso privado en las instrucciones, una dirección nueva podría llevarlo escrito, y visitarla lo enviaría fuera antes de que
        // nadie la vea. Se comprueban solo las que ya estaban; las demás, cuando la persona las vea y valide.
        var knownLinks = command.KnownLinks ?? (experience is null ? null : [.. ArticleFormValidator.ExtractLinks(blocks)]);
        var known = knownLinks is null ? null : Canonical(knownLinks, baseUri);
        bool CanVisit(string? link) => known is null || known.Contains(ArticleFormValidator.CanonicalizeLink(link, baseUri));

        var checks = await ArticleLinkTools.CheckLinkMapAsync(
            checker,
            externalActions.SelectMany(action => new[] { action.Url, action.Replacement }).Concat(correctedLinks)
                .Where(CanVisit),
            baseUri,
            ct);

        bool ExistsInBody(string? url)
        {
            var canonical = ArticleFormValidator.CanonicalizeLink(url, baseUri);
            return canonical is not null && correctedLinks.Any(link =>
                string.Equals(ArticleFormValidator.CanonicalizeLink(link, baseUri), canonical, StringComparison.OrdinalIgnoreCase));
        }

        var proposed = new List<ProposedLinkAction>();
        foreach (var action in externalActions)
        {
            var type = action.Type.Trim().ToLowerInvariant();
            if (type is not ("replace" or "remove")) continue;

            // Solo se proponen cambios para enlaces externos caídos que sigan en el artículo corregido.
            var originalCheck = ArticleLinkTools.Find(checks, action.Url, baseUri);
            if (!ExistsInBody(action.Url) || originalCheck?.IsBroken != true) continue;

            if (type == "replace")
            {
                var replacement = action.Replacement?.Trim();
                if (string.IsNullOrWhiteSpace(replacement))
                {
                    proposed.Add(new("replace", action.Url, null, action.Reason, false, "Falta la URL de reemplazo."));
                    continue;
                }

                var check = ArticleLinkTools.Find(checks, replacement, baseUri);
                var verified = check is not null && !check.IsBroken;
                var validation = check is null
                    ? "No se pudo comprobar el reemplazo."
                    : check.IsBroken
                        ? "El reemplazo no responde."
                        : $"Reemplazo verificado ({check.StatusCode?.ToString() ?? check.Status}).";

                proposed.Add(new("replace", action.Url, replacement, action.Reason, verified, validation));
            }
            else
            {
                var verified = originalCheck.Status == ArticleLinkTools.BrokenStatus;
                var validation = verified ? "Enlace caído confirmado." : "El enlace no está caído; no se quitará.";

                proposed.Add(new("remove", action.Url, null, action.Reason, verified, validation));
            }
        }

        // Ningún enlace caído se queda sin propuesta: si la IA no lo cubrió, se ofrece quitarlo, pero el usuario decide.
        foreach (var link in correctedLinks)
        {
            if (ArticleLinkTools.Find(checks, link, baseUri)?.Status != ArticleLinkTools.BrokenStatus) continue;

            var canonical = ArticleFormValidator.CanonicalizeLink(link, baseUri);
            var covered = proposed.Any(action => action.Verified
                && string.Equals(ArticleFormValidator.CanonicalizeLink(action.Url, baseUri), canonical, StringComparison.OrdinalIgnoreCase));
            if (!covered)
                proposed.Add(new("remove", link, null, "Enlace caído detectado en la validación.", true, "Enlace caído confirmado."));
        }

        var preferred = new List<ProposedLinkAction>();
        foreach (var group in proposed.GroupBy(action => ArticleFormValidator.CanonicalizeLink(action.Url, baseUri)))
        {
            var replace = group.FirstOrDefault(action => action.Type == "replace" && action.Verified);
            if (replace is not null)
                preferred.Add(replace);
            else
                preferred.AddRange(group);
        }

        var linkActions = preferred
            .GroupBy(action => (
                action.Type,
                Url: ArticleFormValidator.CanonicalizeLink(action.Url, baseUri),
                Replacement: ArticleFormValidator.CanonicalizeLink(action.Replacement, baseUri)))
            .Select(group => group.OrderByDescending(action => action.Verified).First())
            .Take(10)
            .ToList();

        return new ArticleCorrectionProposal(
            string.IsNullOrWhiteSpace(corrected.Title) ? command.Title ?? string.Empty : corrected.Title,
            string.IsNullOrWhiteSpace(corrected.Summary) ? command.Summary ?? string.Empty : corrected.Summary,
            corrected.Tags,
            ContentBlockJson.Serialize(corrected.Blocks),
            linkActions,
            outcome.RemainingFindings.Count,
            outcome.Attempts)
        {
            RemainingErrors = outcome.RemainingErrors,
            KnownLinks = knownLinks
        };
    }

    /// <summary>
    /// La IA solo recibe errores de enlaces externos caídos: los avisos de enlaces restringidos y los
    /// enlaces internos se quedan fuera del prompt.
    /// </summary>
    private static bool ShouldSkipIssue(ArticleCorrectionIssue issue, Uri baseUri)
    {
        if (!string.Equals(issue.Code, "link", StringComparison.OrdinalIgnoreCase))
            return false;

        if (!string.Equals(issue.Severity, ArticleIssueSeverity.Error, StringComparison.OrdinalIgnoreCase))
            return true;

        return issue.Url is not null && ArticleFormValidator.IsInternalLink(issue.Url, baseUri);
    }
}

// ─── Reescritura con IA (crea un artículo nuevo en revisión) ───────────────────

[RequiresPermission(Permission.ArticlesWrite)]
public sealed record RewriteArticleWithAiCommand(string Id) : ICommand<ArticleRewriteResult>;

/// <summary>Artículo reescrito y avisos de estilo de párrafo (nunca impiden guardar).</summary>
public sealed record ArticleRewriteResult(ArticleResponseDto Article, IReadOnlyList<string> StyleNotes);

internal sealed class RewriteArticleWithAiHandler(
    IArticleService articles,
    IAutomationService automation,
    IAiArticleRewriter rewriter,
    ICommandHandler<CreateArticleCommand, ArticleResponseDto> create,
    ICurrentActor currentActor,
    TimeProvider clock) : ICommandHandler<RewriteArticleWithAiCommand, ArticleRewriteResult>
{
    private const int MaxAttempts = 2;

    public async Task<Result<ArticleRewriteResult>> HandleAsync(RewriteArticleWithAiCommand command, CancellationToken ct = default)
    {
        var article = await articles.GetByIdAsync(command.Id);
        if (article is null)
            return Error.NotFound("El artículo no existe.");
        var actor = await currentActor.GetAsync(ct);
        if (!ArticleAccess.CanEdit(actor, article.Status, article.CreatedById, article.PublishedAt))
            return ArticleAccess.EditDenied;

        var settings = await automation.GetSettingsAsync();
        if (string.IsNullOrWhiteSpace(settings.AiApiKey))
            return Error.Validation(ArticleAiSettings.AiNotConfigured);

        var experience = await articles.GetExperienceAsync(article.Id, actor);
        var usable = ExperienceMapper.Usable(experience);
        List<string> errors;
        GeneratedArticle rewritten;
        ArticleDraftStyle draftStyle;
        ArticleGenerationPlan plan;
        try
        {
            plan = ArticleGenerationPlanner.FromSettings(settings);
            var internalLinks = await articles.GetInternalLinkCandidatesAsync(article.Title, excludeArticleId: article.Id) ?? [];

            var request = new ArticleRewriteRequest
            {
                Title = article.Title,
                Summary = article.Summary,
                Blocks = article.Blocks,
                Language = settings.Language,
                Tone = plan.Tone,
                Template = plan.Template,
                TargetWords = plan.TargetWords,
                MinBlocks = plan.MinBlocks,
                MaxTokens = plan.MaxTokens,
                IncludeList = plan.IncludeList,
                IncludeTable = plan.IncludeTable,
                IncludeQuote = plan.IncludeQuote,
                IncludeConclusion = plan.IncludeConclusion,
                IncludeFaq = plan.IncludeFaq,
                IncludeCta = plan.IncludeCta,
                IncludeLinks = plan.IncludeLinks,
                ParagraphStyles = plan.ParagraphStyles,
                InternalLinks = internalLinks,
                Experience = usable,
                Temperature = plan.Temperature,
                ApiKey = settings.AiApiKey,
                BaseUrl = settings.AiBaseUrl,
                Model = settings.AiModel
            };

            var original = new GeneratedArticle { Title = article.Title, Summary = article.Summary, Blocks = article.Blocks };
            bool TellsCase(GeneratedArticle text) => usable is not null && GeneratedTextRules.TellsCase(text, original, usable);

            // Lo que no cumpla las normas se pide otra vez, diciendo qué falla. Si sigue igual, lo ve quien lo revisa.
            for (var attempt = 1; ; attempt++)
            {
                rewritten = await rewriter.RewriteAsync(request, ct);
                draftStyle = ArticleDraftPipeline.Process(rewritten, plan);
                GeneratedTextRules.RestoreMarkers(rewritten, original, TellsCase(rewritten));
                errors = Unmet(rewritten);
                if (errors.Count == 0 || attempt == MaxAttempts) break;
                request.CorrectionHint = string.Join("\n", errors.Select(e => $"- {e}"));
            }

            List<string> Unmet(GeneratedArticle text)
            {
                var unmet = GeneratedTextRules.Check(text, keyword: null, usable is not null);
                if (usable is null)
                    return plan.NeedsCase && GeneratedTextRules.CheckExperienceGap(text, required: true, single: false) is { } gap ? [.. unmet, gap] : [.. unmet];

                string[] gaps = [.. GeneratedTextRules.CheckUnresolvedGaps(text.Blocks)];
                return gaps.Length > 0 || TellsCase(text)
                    ? [.. unmet, .. gaps]
                    : [.. unmet, "Falta la sección con el caso real aportado."];
            }
        }
        catch (OperationCanceledException) when (!ct.IsCancellationRequested)
        {
            return Error.Failure(ArticleAiSettings.AiNoResponse);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            return Error.Failure($"No se pudo reescribir el artículo: {ex.Message}");
        }

        var now = clock.GetUtcNow().UtcDateTime;
        var slugBase = SlugGenerator.Slugify(rewritten.Title);
        var slug = string.IsNullOrWhiteSpace(slugBase)
            ? $"reescritura-{now:yyyyMMddHHmmss}"
            : $"{slugBase}-reescrito-{now:yyyyMMddHHmmss}";

        var summary = string.IsNullOrWhiteSpace(rewritten.Summary) ? rewritten.Title : rewritten.Summary;

        // El texto lo ha escrito la IA: entra en revisión como cualquier artículo generado.
        var created = await create.HandleAsync(new CreateArticleCommand(new ArticleDto
        {
            Title = rewritten.Title.Trim(),
            Slug = slug,
            Summary = summary.Trim(),
            Blocks = rewritten.Blocks,
            Author = article.Author,
            AuthorId = article.AuthorId,
            CategoryId = article.CategoryId,
            SubcategoryId = article.SubcategoryId,
            Tags = rewritten.Tags,
            CoverImageId = article.CoverImageId,
            CoverImageUrl = article.CoverImageUrl,
            ImageIds = [.. article.ImageIds],
            Featured = false,
            Experience = experience,
            Status = "Borrador"
        }, new AiProposal(null, false)), ct);

        if (created.IsFailure)
            return created.Error!;

        var styleNotes = ParagraphStyle.Summarize(draftStyle.Findings, draftStyle.Profile);
        return new ArticleRewriteResult(created.Value, [.. errors, .. styleNotes]);
    }
}

internal static class ArticleLinkSets
{
    /// <summary>Los enlaces en su forma canónica, para compararlos aunque cambien las mayúsculas o la barra final.</summary>
    public static HashSet<string?> Canonical(IEnumerable<string> links, Uri baseUri) =>
        links.Select(link => ArticleFormValidator.CanonicalizeLink(link, baseUri)).ToHashSet(StringComparer.OrdinalIgnoreCase);
}

internal static class ArticleAiSettings
{
    public const string AiNotConfigured = "La IA no está configurada. Añade una clave en la configuración de automatización.";
    public const string AiNoResponse = "La IA no respondió a tiempo. Inténtalo de nuevo en unos minutos.";

    /// <summary>
    /// Perfil de párrafo vigente con la plantilla y los umbrales guardados. El editor no envía la
    /// plantilla, así que se usa la configuración global.
    /// </summary>
    public static async Task<ParagraphStyleProfile> ResolveParagraphStyleAsync(IAutomationService automation)
    {
        var settings = await automation.GetSettingsAsync();
        var plan = ArticleGenerationPlanner.FromSettings(settings);
        return ParagraphStyleProfile.Resolve(plan.Template, plan.ParagraphStyles, settings.Language);
    }
}
