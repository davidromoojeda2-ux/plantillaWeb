using Application.Common;
using Application.Security;
using Application.Interfaces;
using Domain.Entities;

namespace Application.Automation;

/// <summary>
/// Bloqueo de la corrida de automatización compartido por todos los procesos (web y worker).
/// Sustituye al coordinador en memoria (ADR-004).
/// </summary>
public interface IAutomationRunLock
{
    /// <summary>Toma el bloqueo o devuelve <c>null</c> si otra corrida lo tiene.</summary>
    Task<IAutomationRunLease?> TryAcquireAsync(CancellationToken ct = default);

    /// <summary>Hay una corrida en curso o una petición manual que aún no ha empezado.</summary>
    Task<bool> IsBusyAsync(CancellationToken ct = default);

    /// <summary>Anota que se pidió una corrida manual, para mostrar «Procesando…» hasta que empiece.</summary>
    Task MarkRequestedAsync(CancellationToken ct = default);

    /// <summary>Pide detener la corrida en curso. <c>false</c> si no había ninguna.</summary>
    Task<bool> RequestStopAsync(CancellationToken ct = default);
}

/// <summary>Bloqueo tomado. Se renueva solo mientras exista y se libera al desecharlo.</summary>
public interface IAutomationRunLease : IAsyncDisposable
{
    /// <summary>Se cancela cuando alguien pide detener la corrida.</summary>
    CancellationToken StopToken { get; }
}

/// <summary>Cola de trabajos en segundo plano (Hangfire en infraestructura).</summary>
public interface IBackgroundJobQueue
{
    Task EnqueueAutomationRunAsync(AutomationTrigger trigger, CancellationToken ct = default);
}

/// <summary>Cuándo toca una corrida programada.</summary>
public static class AutomationSchedule
{
    /// <param name="lastRunStartedAt">Inicio de la última corrida guardada, manual o programada.</param>
    public static bool IsDue(AutomationSettings settings, DateTime? lastRunStartedAt, DateTime now)
    {
        if (!settings.Enabled || settings.Paused) return false;

        // Sin temáticas base la corrida no haría nada: no se encola cada minuto en vano.
        if (!settings.BaseTopics.Any(t => !string.IsNullOrWhiteSpace(t))) return false;
        if (lastRunStartedAt is null) return true;

        var interval = TimeSpan.FromMinutes(Math.Max(1, settings.FrequencyMinutes));
        return now - lastRunStartedAt.Value >= interval;
    }
}

/// <summary>«Ejecutar ahora»: encola una corrida manual. Falla si ya hay una en curso o pedida.</summary>
[RequiresPermission(Permission.AutomationRun)]
public sealed record StartAutomationRunCommand : ICommand<bool>;

/// <summary>«Detener»: pide parar la corrida en curso. Devuelve si había una.</summary>
[RequiresPermission(Permission.AutomationRun)]
public sealed record StopAutomationRunCommand : ICommand<bool>;

/// <summary>
/// Comprobación periódica: si toca una corrida programada y no hay otra en curso ni pedida, la encola.
/// Devuelve si encoló una corrida.
/// </summary>
[RequiresPermission(Permission.AutomationRun)]
public sealed record ScheduleDueAutomationRunCommand : ICommand<bool>;

internal sealed class StartAutomationRunHandler(IAutomationRunLock runLock, IBackgroundJobQueue jobs, IAuditTrail audit)
    : ICommandHandler<StartAutomationRunCommand, bool>
{
    public async Task<Result<bool>> HandleAsync(StartAutomationRunCommand command, CancellationToken ct = default)
    {
        // Otra corrida encolada se omitiría al no poder tomar el bloqueo: mejor decirlo ya.
        if (await runLock.IsBusyAsync(ct))
            return Error.Conflict("Ya hay una corrida de automatización en curso.");

        await runLock.MarkRequestedAsync(ct);
        await jobs.EnqueueAutomationRunAsync(AutomationTrigger.Manual, ct);
        await audit.RecordAsync(AuditAction.AutomationStarted, null, null, ct);
        return true;
    }
}

internal sealed class ScheduleDueAutomationRunHandler(
    IAutomationStateRepository state,
    IAutomationRunLock runLock,
    IBackgroundJobQueue jobs,
    TimeProvider clock) : ICommandHandler<ScheduleDueAutomationRunCommand, bool>
{
    public async Task<Result<bool>> HandleAsync(ScheduleDueAutomationRunCommand command, CancellationToken ct = default)
    {
        var settings = await state.GetSettingsAsync() ?? new AutomationSettings();
        var lastRun = (await state.GetRunsAsync(0, 1)).FirstOrDefault();

        if (!AutomationSchedule.IsDue(settings, lastRun?.StartedAt, clock.GetUtcNow().UtcDateTime))
            return false;

        // La marca de petición evita encolar otra corrida en el minuto siguiente si esta aún no empezó.
        if (await runLock.IsBusyAsync(ct))
            return false;

        await runLock.MarkRequestedAsync(ct);
        await jobs.EnqueueAutomationRunAsync(AutomationTrigger.Programada, ct);
        return true;
    }
}

internal sealed class StopAutomationRunHandler(IAutomationRunLock runLock, IAuditTrail audit)
    : ICommandHandler<StopAutomationRunCommand, bool>
{
    public async Task<Result<bool>> HandleAsync(StopAutomationRunCommand command, CancellationToken ct = default)
    {
        var stopped = await runLock.RequestStopAsync(ct);
        if (stopped)
            await audit.RecordAsync(AuditAction.AutomationStopped, null, null, ct);
        return stopped;
    }
}
