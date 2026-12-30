using Application.Advertising;
using Application.Articles;
using Application.Authors;
using Application.Automation;
using Application.Common;
using System.Text.Json;
using Application.Content;
using Application.DTOs;
using Application.DTOs.Automation;
using Application.Exceptions;
using Application.Interfaces;
using Application.Realtime;
using Application.Seo;
using Application.Configuration;
using Microsoft.Extensions.Options;
using Domain.Common;
using Domain.Entities;
using Domain.Events;
using Domain.Exceptions;
using Microsoft.Extensions.Logging;

namespace Application.Services;

public interface IAutomationService
{
    Task<AutomationRun?> RunOnceAsync(AutomationTrigger trigger, CancellationToken ct = default);
    Task<AutomationStatusDto> GetStatusAsync(CancellationToken ct = default);
    Task<List<AutomationRun>> GetRunsAsync(int skip = 0, int take = 20, CancellationToken ct = default);
    Task<AutomationRun?> GetRunAsync(string id, CancellationToken ct = default);
    Task<AutomationSettings> GetSettingsAsync(CancellationToken ct = default);
    Task SaveSettingsAsync(AutomationSettings settings, CancellationToken ct = default);
    Task<List<PendingDecisionDto>> GetPendingDecisionsAsync(CancellationToken ct = default);
    Task ResolveDecisionAsync(string runId, string decisionId, bool continueCreating, DateTime? scheduledAt = null, CancellationToken ct = default);
}

/// <summary>
/// Orquestador del pipeline de automatización: descubre temáticas, detecta repeticiones,
/// genera artículos con IA y los publica o deja en borrador reutilizando el flujo existente.
/// </summary>
public sealed class ArticleAutomationService : IAutomationService
{
    private readonly ITopicDiscoveryService _discovery;
    private readonly IAiArticleGenerator _ai;
    private readonly ITopicCountryValidator _countryValidator;
    private readonly IAiArticleDataReviewer _dataReviewer;
    private readonly IAdvertisingReader? _advertising;
    private readonly IArticleService _articleService;
    private readonly ICommandHandler<CreateArticleCommand, ArticleResponseDto> _createArticle;
    private readonly EditorialSignature _signature;
    private readonly IArticleRepository _articleRepository;
    private readonly ICategoryService _categoryService;
    private readonly IAutomationStateRepository _state;
    private readonly IAutomationRunLock _runLock;
    private readonly IDomainEventPublisher _events;
    private readonly ILogger<ArticleAutomationService> _logger;
    private readonly AutomationLiveState? _live;
    private readonly IRedirectRepository? _redirects;
    private readonly Uri? _site;

    public ArticleAutomationService(
        ITopicDiscoveryService discovery,
        IAiArticleGenerator ai,
        ITopicCountryValidator countryValidator,
        IAiArticleDataReviewer dataReviewer,
        IArticleService articleService,
        ICommandHandler<CreateArticleCommand, ArticleResponseDto> createArticle,
        EditorialSignature signature,
        IArticleRepository articleRepository,
        ICategoryService categoryService,
        IAutomationStateRepository state,
        IAutomationRunLock runLock,
        IDomainEventPublisher events,
        ILogger<ArticleAutomationService> logger,
        AutomationLiveState? live = null,
        IRedirectRepository? redirects = null,
        IOptions<ContentSecurityOptions>? contentSecurity = null,
        IAdvertisingReader? advertising = null)
    {
        _advertising = advertising;
        _redirects = redirects;
        _site = LinkNormalizer.ParseSite(contentSecurity?.Value.SiteBaseUrl);
        _discovery = discovery;
        _ai = ai;
        _countryValidator = countryValidator;
        _dataReviewer = dataReviewer;
        _articleService = articleService;
        _createArticle = createArticle;
        _signature = signature;
        _articleRepository = articleRepository;
        _categoryService = categoryService;
        _state = state;
        _runLock = runLock;
        _events = events;
        _logger = logger;
        _live = live;
    }

    public async Task<AutomationRun?> RunOnceAsync(AutomationTrigger trigger, CancellationToken ct = default)
    {
        // Una sola corrida a la vez entre todos los procesos (web y worker).
        await using var lease = await _runLock.TryAcquireAsync(ct);
        if (lease is null) return null;

        // Token propio de la corrida: se cancela al pulsar "Detener" (o al apagar el proceso).
        using var runCts = CancellationTokenSource.CreateLinkedTokenSource(ct, lease.StopToken);
        var runToken = runCts.Token;

        var settings = await GetSettingsAsync(ct);

        // Las ejecuciones manuales se permiten aunque la automatización esté deshabilitada:
        // el botón "Ejecutar ahora" es una acción explícita del usuario.
        if (!settings.Enabled && trigger != AutomationTrigger.Manual)
        {
            _logger.LogInformation("Automatización deshabilitada; se omite la corrida programada.");
            return null;
        }

        if (settings.BaseTopics.Count == 0)
        {
            _logger.LogWarning("No hay temáticas base configuradas; no se generan artículos.");
            return null;
        }

        var run = new AutomationRun { Trigger = trigger, Status = AutomationRunStatus.EnProgreso };
        await _state.InsertRunAsync(run);
        await NotifyAsync(run, AutomationRunChange.Started, save: false);

        try
        {
            var baseTopics = settings.BaseTopics
                .Where(t => !string.IsNullOrWhiteSpace(t))
                .Select(t => t.Trim())
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();

            // Con round-robin se garantiza al menos un artículo por temática base,
            // aunque el máximo configurado sea menor que el número de temáticas.
            var targetCount = settings.RoundRobinTopics
                ? Math.Max(settings.MaxArticlesPerRun, baseTopics.Count)
                : settings.MaxArticlesPerRun;

            IReadOnlyList<DiscoveredTopic> topics;
            if (!settings.DiscoverWithSerper)
            {
                // Sin Serper: cada temática base es directamente la keyword principal.
                topics = baseTopics
                    .Select(t => new DiscoveredTopic { Title = t, BaseTopic = t })
                    .ToList();
            }
            else
            {
                var discovery = await _discovery.DiscoverAsync(new TopicDiscoveryRequest
                {
                    Topics = baseTopics,
                    Country = settings.Country,
                    Language = settings.Language,
                    Limit = Math.Max(1, targetCount * 2),
                    ApiKey = settings.SerperApiKey,
                    Num = Math.Max(1, settings.SerperNum),
                    Recency = settings.SerperRecency,
                    SearchType = settings.SerperType,
                    Safe = settings.SerperSafe,
                    Autocorrect = settings.SerperAutocorrect,
                    RoundRobin = settings.RoundRobinTopics
                }, runToken);
                run.SerperCredits += discovery.Credits;
                topics = discovery.Topics;
            }

            run.DiscoveredTopicsCount = topics.Count;
            await NotifyAsync(run, AutomationRunChange.Progress);

            var generated = 0;
            var groups = BuildTopicGroups(topics, baseTopics, settings.RoundRobinTopics);

            if (settings.RoundRobinTopics)
            {
                foreach (var baseTopic in baseTopics)
                {
                    if (!groups.Any(g => string.Equals(g.Key, baseTopic, StringComparison.OrdinalIgnoreCase)))
                        _logger.LogWarning("Serper no devolvió candidatos para la temática base '{Topic}'.", baseTopic);
                }
            }

            // Fase 1: una oportunidad real por temática. Si el primer candidato ya existe,
            // se busca el siguiente de la misma temática antes de pasar a la siguiente.
            // Una temática descartada por país no vuelve a intentarse en esta corrida.
            var skippedBaseTopics = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            if (settings.RoundRobinTopics)
            {
                foreach (var group in groups)
                {
                    if (generated >= targetCount) break;

                    while (group.HasNext)
                    {
                        var outcome = await ProcessNextCandidateAsync(
                            run, group, settings, skippedBaseTopics, runToken);
                        if (outcome == TopicOutcome.Generated) generated++;
                        if (outcome != TopicOutcome.Duplicate) break;
                    }
                }
            }

            // Fase 2: completa el cupo restante repartiendo los candidatos entre temáticas.
            while (generated < targetCount)
            {
                var progressed = false;

                foreach (var group in groups)
                {
                    if (generated >= targetCount) break;
                    if (group.Skipped || !group.HasNext) continue;

                    progressed = true;
                    var outcome = await ProcessNextCandidateAsync(
                        run, group, settings, skippedBaseTopics, runToken);
                    if (outcome == TopicOutcome.Generated) generated++;
                }

                if (!progressed) break;
            }

            run.Status = AutomationRunStatus.Completado;
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
            run.Status = AutomationRunStatus.Fallido;
            run.Errors.Add("Corrida cancelada por el cierre de la aplicación.");
            throw;
        }
        catch (OperationCanceledException) when (runToken.IsCancellationRequested)
        {
            run.Status = AutomationRunStatus.Detenido;
            run.Errors.Add("Corrida detenida por el usuario.");
        }
        catch (Exception ex)
        {
            run.Status = AutomationRunStatus.Fallido;
            run.Errors.Add(ex.Message);
            _logger.LogError(ex, "La corrida de automatización terminó con un error.");
        }
        finally
        {
            run.FinishedAt = DateTime.UtcNow;
            await _state.UpdateRunAsync(run);
            await NotifyAsync(run, run.Status switch
            {
                AutomationRunStatus.Completado => AutomationRunChange.Completed,
                AutomationRunStatus.Detenido => AutomationRunChange.Stopped,
                _ => AutomationRunChange.Failed
            }, save: false);
        }

        return run;
    }

    /// <summary>
    /// Guarda la corrida (si hace falta) y avisa por el outbox. La web despacha el evento y actualiza
    /// la barra de progreso aunque la corrida se ejecute en el worker. Un fallo al avisar no detiene la corrida.
    /// </summary>
    private async Task NotifyAsync(AutomationRun run, AutomationRunChange change, bool save = true)
    {
        try
        {
            if (save) await _state.UpdateRunAsync(run);
            _live?.Sync(run);
            await _events.PublishAsync([new AutomationRunChanged(run.Id, change, DateTime.UtcNow)], CancellationToken.None);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "No se pudo avisar del progreso de la corrida {RunId}.", run.Id);
        }
    }

    public async Task<AutomationStatusDto> GetStatusAsync(CancellationToken ct = default)
    {
        var settings = await GetSettingsAsync(ct);
        var pendingCount = await _state.GetPendingDecisionCountAsync();
        var runs = await _state.GetRunsAsync(0, 1);
        var (totalTokens, totalCredits, runCount) = await _state.GetUsageTotalsAsync();
        var isBusy = await _runLock.IsBusyAsync(ct);

        // Si la web se reinició durante una corrida del worker, recupera la foto desde la base.
        if (isBusy && _live is not null && !_live.Snapshot().IsRunning
            && runs.FirstOrDefault() is { Status: AutomationRunStatus.EnProgreso } current)
        {
            _live.Sync(current);
        }

        return new AutomationStatusDto
        {
            Enabled = settings.Enabled,
            Paused = settings.Paused,
            IsRunning = isBusy,
            AutoPublish = settings.AutoPublish,
            FrequencyMinutes = settings.FrequencyMinutes,
            PendingDecisionsCount = pendingCount,
            LastRun = runs.FirstOrDefault() is { } r
                ? new AutomationRunSummary
                {
                    Status = r.Status.ToString(),
                    Trigger = r.Trigger.ToString(),
                    GeneratedCount = r.GeneratedArticles.Count,
                    TotalTokens = r.TotalTokens
                }
                : null,
            Usage = new UsageTotalsDto
            {
                TotalTokens = totalTokens,
                TotalCredits = totalCredits,
                RunCount = runCount
            },
            Live = _live?.Snapshot()
        };
    }

    public Task<List<AutomationRun>> GetRunsAsync(int skip = 0, int take = 20, CancellationToken ct = default) =>
        _state.GetRunsAsync(skip, take);

    public async Task<AutomationRun?> GetRunAsync(string id, CancellationToken ct = default) =>
        EntityId.IsValid(id) ? await _state.GetRunAsync(id) : null;

    public async Task<AutomationSettings> GetSettingsAsync(CancellationToken ct = default) =>
        await _state.GetSettingsAsync() ?? new AutomationSettings();

    public async Task SaveSettingsAsync(AutomationSettings settings, CancellationToken ct = default)
    {
        await _state.SaveSettingsAsync(settings);
        await _events.PublishAsync([new AutomationSettingsChanged(settings.Id, DateTime.UtcNow)], ct);
    }

    public async Task<List<PendingDecisionDto>> GetPendingDecisionsAsync(CancellationToken ct = default)
    {
        var items = await _state.GetPendingDecisionsAsync();
        return items.Select(i => new PendingDecisionDto
        {
            RunId = i.Run.Id,
            DecisionId = i.Decision.Id,
            TopicTitle = i.Decision.TopicTitle,
            Source = i.Decision.Source,
            Kind = i.Decision.Kind,
            ValidationErrors = i.Decision.ValidationErrors,
            ValidationWarnings = i.Decision.ValidationWarnings
        }).ToList();
    }

    public async Task ResolveDecisionAsync(string runId, string decisionId, bool continueCreating, DateTime? scheduledAt = null, CancellationToken ct = default)
    {
        var run = await _state.GetRunAsync(runId)
            ?? throw new NotFoundException("Corrida", runId);

        var decision = run.PendingDecisions.FirstOrDefault(d => d.Id == decisionId)
            ?? throw new NotFoundException("Decisión", decisionId);

        if (continueCreating)
        {
            var settings = await GetSettingsAsync(ct);

            if (decision.Kind == AutomationDecisionKind.Validacion)
            {
                if (string.IsNullOrWhiteSpace(decision.DraftJson))
                    throw new DomainValidationException("La decisión no contiene el artículo generado.");

                var draft = JsonSerializer.Deserialize<GeneratedArticle>(decision.DraftJson)
                    ?? throw new DomainValidationException("No se pudo recuperar el artículo generado.");

                var (info, reviewTokens) = await ReviewAndCreateAsync(draft, settings, scheduledAt, ct);
                AccumulateUsage(run, reviewTokens);
                if (info is null)
                    throw new DomainValidationException("No se pudo guardar el artículo pendiente (el título no genera un slug válido).");

                info.LinkPlacementNotes = [.. decision.LinkPlacementNotes];
                run.GeneratedArticles.Add(info);
            }
            else
            {
                var topic = new DiscoveredTopic { Title = decision.TopicTitle, Source = decision.Source };
                var (info, pendingDecision, totalTokens) = await GenerateAndCreateAsync(topic, settings, scheduledAt, ct);
                AccumulateUsage(run, totalTokens);

                if (info is not null)
                    run.GeneratedArticles.Add(info);
                else if (pendingDecision is not null)
                    run.PendingDecisions.Add(pendingDecision);
            }
        }

        decision.Status = continueCreating
            ? AutomationDecisionStatus.Continuado
            : AutomationDecisionStatus.Omitido;

        // El borrador ya no es necesario una vez resuelta la decisión.
        if (decision.Kind == AutomationDecisionKind.Validacion)
            decision.DraftJson = null;

        await NotifyAsync(run, AutomationRunChange.DecisionResolved);
    }

    /// <summary>
    /// Publicación que se habría aplicado (fecha explícita, hora configurada o publicación inmediata).
    /// Ya no se aplica: queda como propuesta y una persona decide al aprobar el artículo.
    /// </summary>
    private static AiProposal ResolveProposal(AutomationSettings settings, DateTime? explicitScheduledAt)
    {
        if (explicitScheduledAt is not null)
            return new AiProposal(explicitScheduledAt.Value.ToUniversalTime(), false);

        if (settings.ScheduleEnabled)
            return new AiProposal(NextOccurrence(settings.PublishHour, settings.PublishMinute), false);

        return new AiProposal(null, settings.AutoPublish);
    }

    private static DateTime NextOccurrence(int hour, int minute)
    {
        var nowLocal = DateTime.Now;
        var candidate = nowLocal.Date.AddHours(hour).AddMinutes(minute);
        if (candidate <= nowLocal) candidate = candidate.AddDays(1);
        return candidate.ToUniversalTime();
    }

    private static void AccumulateUsage(AutomationRun run, int? totalTokens)
    {
        if (totalTokens is null) return;

        run.TotalTokens += totalTokens.Value;
    }

    private async Task<(GeneratedArticleInfo? Info, AutomationDecision? PendingDecision, int? TotalTokens)> GenerateAndCreateAsync(
        DiscoveredTopic topic, AutomationSettings settings, DateTime? scheduledAt, CancellationToken ct)
    {
        var plan = ArticleGenerationPlanner.FromSettings(settings);
        var internalLinks = await _articleService.GetInternalLinkCandidatesAsync(topic.Title) ?? [];
        var graph = await BuildLinkGraphAsync(ct);
        var (generated, validationErrors, totalTokens, removedLinks, placementNotes) =
            await GenerateWithValidationAsync(topic, settings, plan, internalLinks, graph, ct);

        if (validationErrors.Count > 0)
        {
            return (null, new AutomationDecision
            {
                TopicTitle = topic.Title,
                Source = topic.Source,
                Kind = AutomationDecisionKind.Validacion,
                ValidationErrors = validationErrors.ToList(),
                ValidationWarnings = WarningsOf(generated),
                LinkPlacementNotes = [.. placementNotes],
                DraftJson = JsonSerializer.Serialize(generated)
            }, totalTokens);
        }

        var (info, reviewTokens) = await ReviewAndCreateAsync(generated, settings, scheduledAt, ct);
        if (info is not null && removedLinks.Count > 0)
        {
            info.RemovedInternalLinks = [.. removedLinks];
            _logger.LogWarning(
                "Se quitaron {Count} enlaces internos a artículos que no existen en '{Title}': {Links}",
                removedLinks.Count, info.Title, string.Join(", ", removedLinks));
        }

        if (info is not null) info.LinkPlacementNotes = [.. placementNotes];

        return (info, null, totalTokens + (reviewTokens ?? 0));
    }

    /// <summary>
    /// Pide la revisión de datos y guarda el artículo «En revisión» con lo que haya señalado. La revisión nunca lo
    /// impide: si falla, la corrida dice que los datos están sin revisar.
    /// </summary>
    private async Task<(GeneratedArticleInfo? Info, int? ReviewTokens)> ReviewAndCreateAsync(
        GeneratedArticle generated, AutomationSettings settings, DateTime? scheduledAt, CancellationToken ct)
    {
        var (review, tokens) = await ReviewDataAsync(generated, settings, ct);
        var info = await CreateArticleAsync(generated, settings, scheduledAt);
        if (info is not null)
        {
            info.DataReview = review;
            info.Warnings = WarningsOf(generated);
        }
        return (info, tokens);
    }

    /// <summary>Lo que no impide guardar el borrador, pero tiene que mirar una persona.</summary>
    private static List<string> WarningsOf(GeneratedArticle generated) =>
    [
        .. new[]
        {
            UnsourcedFigures.Describe(UnsourcedFigures.In(generated.Blocks)),
            PersonalDataReview.Describe(generated.Title, generated.Summary, generated.Blocks)?.Message
        }.OfType<string>()
    ];

    private async Task<(AutomationDataReview Review, int? Tokens)> ReviewDataAsync(
        GeneratedArticle generated, AutomationSettings settings, CancellationToken ct)
    {
        try
        {
            var result = await _dataReviewer.ReviewAsync(new ArticleDataReviewRequest
            {
                Title = generated.Title,
                Summary = generated.Summary,
                Blocks = generated.Blocks,
                CountryCode = settings.Country,
                Language = settings.Language,
                ApiKey = settings.AiApiKey,
                BaseUrl = settings.AiBaseUrl,
                Model = settings.AiModel
            }, ct);

            return (ArticleDataReviewStep.Completed(generated, result.Findings), result.TotalTokens);
        }
        catch (Exception ex) when (!ct.IsCancellationRequested)
        {
            _logger.LogWarning(ex, "No se pudieron revisar los datos de '{Title}'; se guarda sin esa revisión.", generated.Title);
            return (new AutomationDataReview { Completed = false }, null);
        }
    }

    /// <summary>Los artículos publicados y las redirecciones, para saber a dónde lleva cada enlace interno.</summary>
    private async Task<InternalLinkGraph> BuildLinkGraphAsync(CancellationToken ct)
    {
        var published = await _articleRepository.GetAllPublishedAsync() ?? [];
        var redirects = _redirects is null ? [] : await _redirects.GetAllAsync(ct) ?? [];
        return new InternalLinkGraph(published, redirects, _site);
    }

    /// <summary>
    /// Quita los enlaces a /articulos/… que no llevan a ningún artículo publicado ni tienen redirección. El texto del
    /// enlace se queda. Devuelve los enlaces quitados, tal como los escribió la IA.
    /// </summary>
    private IReadOnlyList<string> RemoveUnknownInternalLinks(GeneratedArticle generated, InternalLinkGraph graph)
    {
        var broken = graph.Of(generated.Blocks, articleId: null, slug: null).Broken;
        if (broken.Count > 0) ArticleFormValidator.RemoveLinks(generated.Blocks, broken, _site);
        return broken;
    }

    /// <summary>
    /// Genera el artículo y lo valida contra el plan efectivo. Si no cumple, reintenta
    /// enviando los errores como indicaciones de corrección hasta el máximo configurado.
    /// Si se agotan los intentos, devuelve el último artículo y sus incumplimientos para
    /// que el usuario decida si desea guardarlo de todos modos.
    /// </summary>
    private async Task<(GeneratedArticle Generated, IReadOnlyList<string> Errors, int TotalTokens, IReadOnlyList<string> RemovedLinks, IReadOnlyList<string> PlacementNotes)> GenerateWithValidationAsync(
        DiscoveredTopic topic, AutomationSettings settings, ArticleGenerationPlan plan,
        IReadOnlyList<InternalLinkCandidate> internalLinks, InternalLinkGraph graph, CancellationToken ct)
    {
        var totalTokens = 0;
        string? correctionHint = null;
        var advertising = _advertising is null ? null : await _advertising.GetCurrentAsync(ct);

        for (var attempt = 1; ; attempt++)
        {
            ct.ThrowIfCancellationRequested();

            var generated = await _ai.GenerateAsync(new TopicGenerationRequest
            {
                TopicTitle = topic.Title,
                Snippet = topic.Snippet,
                Source = topic.Source,
                Language = settings.Language,
                TargetWords = plan.TargetWords,
                MaxTokens = plan.MaxTokens,
                Template = plan.Template,
                Tone = plan.Tone,
                PrimaryKeyword = topic.Title,
                RequireExperience = plan.NeedsExperienceGap,
                InternalLinks = [.. internalLinks],
                MinBlocks = plan.MinBlocks,
                IncludeList = plan.IncludeList,
                IncludeTable = plan.IncludeTable,
                IncludeQuote = plan.IncludeQuote,
                IncludeConclusion = plan.IncludeConclusion,
                IncludeFaq = plan.IncludeFaq,
                IncludeCta = plan.IncludeCta,
                IncludeLinks = plan.IncludeLinks,
                ParagraphStyles = plan.ParagraphStyles,
                Temperature = plan.Temperature,
                CorrectionHint = correctionHint,
                ApiKey = settings.AiApiKey,
                BaseUrl = settings.AiBaseUrl,
                Model = settings.AiModel
            }, ct);

            // La IA puede ignorar la instrucción de no añadir secciones opcionales:
            // se eliminan antes de validar para que nunca se publiquen sin seleccionarlas.
            // El pipeline, además, normaliza los párrafos y analiza su estilo.
            var draftStyle = ArticleDraftPipeline.Process(generated, plan);

            // Antes de validar: si la IA solo puso enlaces inventados, la validación pide enlaces y se reintenta.
            var removedLinks = RemoveUnknownInternalLinks(generated, graph);
            var placementNotes = InternalLinkPlacement.Apply(generated.Blocks, graph.TargetOf,
                blocks => advertising is null ? new HashSet<int>() : ArticleAdPositions.Of(blocks, advertising));

            if (generated.TotalTokens is not null)
                totalTokens += generated.TotalTokens.Value;

            var validation = GeneratedArticleValidator.Validate(generated, plan, draftStyle.Findings, topic.Title);

            // El estilo nunca bloquea por sí solo: solo fuerza un reintento mientras
            // queden intentos. Al agotarlos, el artículo se guarda y se registra el aviso.
            if (validation.IsValid && !draftStyle.HasHardIssues)
                return (generated, [], totalTokens, removedLinks, placementNotes);

            correctionHint = validation.ToCorrectionHint();

            if (attempt >= plan.MaxGenerationAttempts)
                return (generated, validation.Errors, totalTokens, removedLinks, placementNotes);

            _logger.LogWarning(
                "El artículo generado para '{Topic}' no cumple la estructura o el estilo de párrafo (intento {Attempt}/{Attempts}): {Errors}",
                topic.Title, attempt, plan.MaxGenerationAttempts,
                string.Join(" | ", validation.Errors.Concat(validation.EffectiveStyleHints)));
        }
    }

    /// <summary>
    /// Procesa un candidato: omite duplicados y genera/registra el artículo.
    /// Devuelve el resultado para que la corrida decida si debe probar otro candidato.
    /// </summary>
    private async Task<TopicOutcome> ProcessTopicAsync(
        AutomationRun run, DiscoveredTopic topic, AutomationSettings settings, CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();

        var hash = SlugGenerator.Hash(topic.Title);
        run.TopicHashes.Add(hash);

        var slug = SlugGenerator.Slugify(topic.Title);
        var isDuplicate = await _state.HashExistsAsync(hash)
                          || await _articleRepository.SlugExistsAsync(slug);

        if (isDuplicate)
        {
            run.PendingDecisions.Add(new AutomationDecision
            {
                TopicTitle = topic.Title,
                Source = topic.Source
            });
            await NotifyAsync(run, AutomationRunChange.DecisionCreated);
            return TopicOutcome.Duplicate;
        }

        // El filtro de país de Serper (gl) es solo una pista de localización: antes de
        // redactar se confirma con IA que el tema corresponde al país configurado.
        if (settings.DiscoverWithSerper)
        {
            var check = await ValidateCountryAsync(run, topic, settings, ct);
            if (!check) return TopicOutcome.NotRelevant;
        }

        try
        {
            var (info, pendingDecision, totalTokens) = await GenerateAndCreateAsync(topic, settings, null, ct);
            AccumulateUsage(run, totalTokens);

            if (info is not null)
            {
                run.GeneratedArticles.Add(info);
                await NotifyAsync(run, AutomationRunChange.ArticleGenerated);
                return TopicOutcome.Generated;
            }

            if (pendingDecision is not null)
            {
                run.PendingDecisions.Add(pendingDecision);
                await NotifyAsync(run, AutomationRunChange.DecisionCreated);
                return TopicOutcome.Pending;
            }

            return TopicOutcome.Failed;
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex)
        {
            run.Errors.Add($"Error generando '{topic.Title}': {ex.Message}");
            return TopicOutcome.Failed;
        }
    }

    /// <summary>
    /// Toma el siguiente candidato del grupo y aplica la exclusión por país: si la temática
    /// ya fue descartada se evita volver a procesarla, y si este candidato resulta de otro
    /// país se marca el grupo como omitido (round-robin) para no intentar más candidatos.
    /// </summary>
    private async Task<TopicOutcome> ProcessNextCandidateAsync(
        AutomationRun run, TopicGroup group, AutomationSettings settings,
        HashSet<string> skippedBaseTopics, CancellationToken ct)
    {
        var topic = group.Next()!;
        var key = BaseTopicKey(topic);

        if (skippedBaseTopics.Contains(key))
        {
            if (settings.RoundRobinTopics) group.Skipped = true;
            return TopicOutcome.NotRelevant;
        }

        var outcome = await ProcessTopicAsync(run, topic, settings, ct);
        if (outcome == TopicOutcome.NotRelevant)
        {
            skippedBaseTopics.Add(key);
            if (settings.RoundRobinTopics) group.Skipped = true;
        }

        return outcome;
    }

    /// <summary>
    /// Confirma con la IA que el tema corresponde al país configurado. Devuelve <c>false</c>
    /// cuando no es relevante o cuando la validación no se pudo completar (fail-closed):
    /// en ambos casos la temática se omite en esta corrida y se registra el motivo.
    /// </summary>
    private async Task<bool> ValidateCountryAsync(
        AutomationRun run, DiscoveredTopic topic, AutomationSettings settings, CancellationToken ct)
    {
        try
        {
            var result = await _countryValidator.ValidateAsync(new TopicCountryCheckRequest
            {
                TopicTitle = topic.Title,
                Snippet = topic.Snippet,
                Source = topic.Source,
                CountryCode = settings.Country,
                Language = settings.Language,
                ApiKey = settings.AiApiKey,
                BaseUrl = settings.AiBaseUrl,
                Model = settings.AiModel
            }, ct);

            AccumulateUsage(run, result.TotalTokens);

            if (result.IsRelevant) return true;

            AddSkippedTopic(run, topic, string.IsNullOrWhiteSpace(result.Reason)
                ? "El tema no corresponde al país configurado."
                : result.Reason.Trim());

            _logger.LogInformation(
                "Tema '{Topic}' omitido: no corresponde al país configurado ({Country}).",
                topic.Title, settings.Country);
            return false;
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex)
        {
            // Fail-closed: si no se puede validar, no se redacta el artículo.
            AddSkippedTopic(run, topic, $"No se pudo validar el país: {ex.Message}");

            _logger.LogWarning(ex,
                "No se pudo validar el país del tema '{Topic}'; se omite la temática.", topic.Title);
            return false;
        }
    }

    private static void AddSkippedTopic(AutomationRun run, DiscoveredTopic topic, string reason) =>
        run.SkippedTopics.Add(new AutomationSkippedTopic
        {
            TopicTitle = topic.Title,
            Source = topic.Source,
            BaseTopic = topic.BaseTopic,
            Reason = reason
        });

    private static string BaseTopicKey(DiscoveredTopic topic) =>
        string.IsNullOrWhiteSpace(topic.BaseTopic)
            ? topic.Title.Trim()
            : topic.BaseTopic.Trim();

    /// <summary>
    /// Agrupa los candidatos por temática base. Con round-robin se respeta el orden de
    /// configuración y cada temática recibe su propio turno; sin round-robin se conserva
    /// una única secuencia en el orden descubierto.
    /// </summary>
    private static List<TopicGroup> BuildTopicGroups(
        IReadOnlyList<DiscoveredTopic> topics, IReadOnlyList<string> baseTopics, bool roundRobin)
    {
        if (!roundRobin)
            return [new TopicGroup { Candidates = [.. topics] }];

        var byKey = new Dictionary<string, List<DiscoveredTopic>>(StringComparer.OrdinalIgnoreCase);

        foreach (var topic in topics)
        {
            var key = BaseTopicKey(topic);

            if (!byKey.TryGetValue(key, out var list))
            {
                list = [];
                byKey[key] = list;
            }

            list.Add(topic);
        }

        var groups = new List<TopicGroup>();

        // Primero las temáticas configuradas (aunque Serper no haya devuelto resultados).
        foreach (var baseTopic in baseTopics)
        {
            if (byKey.Remove(baseTopic, out var candidates) && candidates.Count > 0)
                groups.Add(new TopicGroup { Key = baseTopic, Candidates = candidates });
        }

        // Después cualquier grupo extra que no corresponda a una temática configurada.
        foreach (var (key, candidates) in byKey)
        {
            if (candidates.Count > 0)
                groups.Add(new TopicGroup { Key = key, Candidates = candidates });
        }

        return groups;
    }

    private enum TopicOutcome
    {
        Generated,
        Pending,
        Duplicate,
        NotRelevant,
        Failed
    }

    private sealed class TopicGroup
    {
        public string Key { get; init; } = string.Empty;
        public List<DiscoveredTopic> Candidates { get; init; } = [];
        public int Cursor { get; set; }
        public bool HasNext => Cursor < Candidates.Count;

        /// <summary>La temática se omite en la corrida (por país) y no admite más candidatos.</summary>
        public bool Skipped { get; set; }

        public DiscoveredTopic? Next() => HasNext ? Candidates[Cursor++] : null;
    }

    private async Task<GeneratedArticleInfo?> CreateArticleAsync(
        GeneratedArticle generated, AutomationSettings settings, DateTime? scheduledAt)
    {
        var slug = SlugGenerator.Slugify(generated.Title);
        if (string.IsNullOrEmpty(slug)) return null;

        var category = await ResolveCategoryAsync(generated.CategorySuggestion, settings);

        var summary = new[] { generated.Summary, generated.Title }
            .First(s => !string.IsNullOrWhiteSpace(s));

        var proposal = ResolveProposal(settings, scheduledAt);

        var dto = new ArticleDto
        {
            Title = Truncate(generated.Title.Trim(), 250),
            Slug = slug,
            Summary = Truncate(summary.Trim(), 500),
            Blocks = generated.Blocks,
            CategoryId = category?.Id,
            Tags = generated.Tags.Distinct(StringComparer.OrdinalIgnoreCase).Take(10).ToList(),
            Status = "EnRevision"
        };

        await _signature.ApplyAsync(dto, category?.Slug, category?.Name);

        var result = await _createArticle.HandleAsync(new CreateArticleCommand(dto, proposal));
        if (result.IsFailure)
            throw new DomainValidationException(result.Error!.Message);
        var created = result.Value;
        return new GeneratedArticleInfo
        {
            ArticleId = created.Id,
            Title = created.Title,
            Status = created.Status
        };
    }

    private async Task<CategoryResponseDto?> ResolveCategoryAsync(string? suggestion, AutomationSettings settings)
    {
        var categories = await _categoryService.GetAllAsync();
        if (categories.Count == 0) return null;

        if (!string.IsNullOrWhiteSpace(suggestion))
        {
            var match = categories.FirstOrDefault(c =>
                string.Equals(c.Name, suggestion, StringComparison.OrdinalIgnoreCase) ||
                string.Equals(c.Slug, suggestion, StringComparison.OrdinalIgnoreCase));
            if (match is not null) return match;
        }

        foreach (var id in settings.CategoryIds)
        {
            var selected = categories.FirstOrDefault(c => c.Id == id);
            if (selected is not null) return selected;
        }

        return null;
    }

    private static string Truncate(string value, int max) =>
        value.Length <= max ? value : value[..max];
}
