using Application.Common;
using Application.Interfaces;
using Application.Realtime;
using Domain.Entities;
using Domain.Events;

namespace Application.Automation;

/// <summary>
/// Lleva el progreso de la automatización al admin aunque la corrida se ejecute en el worker:
/// lee la corrida guardada, actualiza la foto en vivo y avisa por tiempo real. Idempotente.
/// </summary>
public sealed class AutomationProgressNotifier(
    IAutomationStateRepository state,
    AutomationLiveState live,
    ICmsChangePublisher? changes = null) :
    IDomainEventHandler<AutomationRunChanged>,
    IDomainEventHandler<AutomationSettingsChanged>
{
    public async Task HandleAsync(AutomationRunChanged e, CancellationToken ct = default)
    {
        // Solo la corrida que se está mostrando, una nueva en curso o la primera que llega tras arrancar:
        // resolver una decisión de una corrida antigua no debe tapar la que está en marcha.
        var shown = live.Snapshot().RunId;
        if (await state.GetRunAsync(e.RunId) is { } run
            && (shown is null || shown == run.Id || run.Status == AutomationRunStatus.EnProgreso))
        {
            live.Sync(run);
        }

        changes?.Publish(CmsModule.Automation, e.RunId, e.Change switch
        {
            AutomationRunChange.Started => CmsChangeOperation.Started,
            AutomationRunChange.ArticleGenerated => CmsChangeOperation.ArticleGenerated,
            AutomationRunChange.DecisionCreated => CmsChangeOperation.DecisionCreated,
            AutomationRunChange.DecisionResolved => CmsChangeOperation.DecisionResolved,
            AutomationRunChange.Completed => CmsChangeOperation.Completed,
            AutomationRunChange.Stopped => CmsChangeOperation.Stopped,
            AutomationRunChange.Failed => CmsChangeOperation.Failed,
            _ => CmsChangeOperation.Updated
        });
    }

    public Task HandleAsync(AutomationSettingsChanged e, CancellationToken ct = default)
    {
        changes?.Publish(CmsModule.Automation, e.SettingsId, CmsChangeOperation.SettingsChanged);
        return Task.CompletedTask;
    }
}
