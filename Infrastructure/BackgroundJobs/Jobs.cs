using Application.Articles;
using Application.Automation;
using Application.Common;
using Application.Security;
using Application.Services;
using Domain.Entities;
using Hangfire;
using Microsoft.Extensions.Logging;

namespace Infrastructure.BackgroundJobs;

/// <summary>Colas de Hangfire. Cada una la atiende un servidor de un hilo (ver <see cref="BackgroundJobsRegistration"/>).</summary>
public static class JobQueues
{
    /// <summary>Corridas de automatización: largas y de una en una.</summary>
    public const string Automation = "automation";

    /// <summary>Trabajos cortos y periódicos: publicación de programados y comprobación de corridas.</summary>
    public const string Publishing = "publishing";
}

/// <summary>
/// Trabajos que ejecuta Hangfire. Solo adaptan: la lógica está en los casos de uso.
/// Sin reintentos automáticos: una corrida fallida gasta créditos de IA y los periódicos vuelven en un minuto.
/// </summary>
public sealed class BackgroundJobs
{
    private readonly IAutomationService automation;
    private readonly ICommandHandler<ScheduleDueAutomationRunCommand, bool> scheduleDue;
    private readonly ICommandHandler<PublishScheduledArticlesCommand, int> publishScheduled;
    private readonly ILogger<BackgroundJobs> logger;

    public BackgroundJobs(
        SystemExecution system,
        IAutomationService automation,
        ICommandHandler<ScheduleDueAutomationRunCommand, bool> scheduleDue,
        ICommandHandler<PublishScheduledArticlesCommand, int> publishScheduled,
        ILogger<BackgroundJobs> logger)
    {
        // Hangfire crea un ámbito de servicios por trabajo: todo lo que haga este lo hace el sistema.
        system.Enter();
        this.automation = automation;
        this.scheduleDue = scheduleDue;
        this.publishScheduled = publishScheduled;
        this.logger = logger;
    }

    [AutomaticRetry(Attempts = 0)]
    public async Task RunAutomationAsync(AutomationTrigger trigger, CancellationToken ct)
    {
        var run = await automation.RunOnceAsync(trigger, ct);
        if (run is null)
            logger.LogInformation("Corrida {Trigger} omitida: hay otra en curso o no está habilitada.", trigger);
    }

    [AutomaticRetry(Attempts = 0)]
    public async Task ScheduleDueAutomationRunAsync(CancellationToken ct)
    {
        var result = await scheduleDue.HandleAsync(new ScheduleDueAutomationRunCommand(), ct);
        if (result is { IsSuccess: true, Value: true })
            logger.LogInformation("Encolada una corrida programada de automatización.");
    }

    [AutomaticRetry(Attempts = 0)]
    public async Task PublishScheduledArticlesAsync(CancellationToken ct)
    {
        var result = await publishScheduled.HandleAsync(new PublishScheduledArticlesCommand(), ct);
        if (result is { IsSuccess: true, Value: > 0 })
            logger.LogInformation("Publicados {Count} artículo(s) programado(s).", result.Value);
    }
}

/// <summary>Adaptador de <see cref="IBackgroundJobQueue"/> sobre Hangfire.</summary>
public sealed class HangfireBackgroundJobQueue(IBackgroundJobClient client) : IBackgroundJobQueue
{
    public Task EnqueueAutomationRunAsync(AutomationTrigger trigger, CancellationToken ct = default)
    {
        client.Enqueue<BackgroundJobs>(JobQueues.Automation, j => j.RunAutomationAsync(trigger, CancellationToken.None));
        return Task.CompletedTask;
    }
}
