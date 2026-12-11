using Application.Common;
using Application.DTOs.Automation;
using Application.Security;
using Application.Services;
using Domain.Entities;

namespace Application.Automation;

[RequiresPermission(Permission.AutomationConfigure)]
public sealed record GetAutomationConfigurationQuery : IQuery<AutomationConfigurationDto>;

/// <summary>Guarda la configuración; los valores fuera de rango se ajustan a su límite.</summary>
[RequiresPermission(Permission.AutomationConfigure)]
public sealed record SaveAutomationConfigurationCommand(AutomationConfigurationDto Values) : ICommand<Unit>;

/// <summary>Pausa o reanuda las corridas programadas. Devuelve si queda pausada.</summary>
[RequiresPermission(Permission.AutomationConfigure)]
public sealed record ToggleAutomationPauseCommand : ICommand<bool>;

internal sealed class GetAutomationConfigurationHandler(IAutomationService automation)
    : IQueryHandler<GetAutomationConfigurationQuery, AutomationConfigurationDto>
{
    public async Task<Result<AutomationConfigurationDto>> HandleAsync(
        GetAutomationConfigurationQuery query, CancellationToken ct = default) =>
        AutomationConfigurationDto.FromSettings(await automation.GetSettingsAsync(ct));
}

internal sealed class SaveAutomationConfigurationHandler(IAutomationService automation, ICategoryService categories)
    : ICommandHandler<SaveAutomationConfigurationCommand, Unit>
{
    public async Task<Result<Unit>> HandleAsync(
        SaveAutomationConfigurationCommand command, CancellationToken ct = default)
    {
        var settings = command.Values.ToSettings(await automation.GetSettingsAsync(ct));

        // Una categoría borrada mientras se editaba no cuenta como elegida.
        var existing = (await categories.GetAllAsync()).Select(c => c.Id).ToHashSet();
        settings.CategoryIds.RemoveAll(id => !existing.Contains(id));

        if (settings.Enabled && Missing(settings).ToList() is { Count: > 0 } missing)
            return Error.Validation($"No se ha guardado. Para tenerla habilitada falta: {string.Join(", ", missing)}.");

        await automation.SaveSettingsAsync(settings, ct);
        return Unit.Value;
    }

    private static IEnumerable<string> Missing(AutomationSettings settings)
    {
        if (string.IsNullOrWhiteSpace(settings.SerperApiKey)) yield return "la clave de Serper";
        if (string.IsNullOrWhiteSpace(settings.AiApiKey)) yield return "la clave de IA";
        if (settings.BaseTopics.Count == 0) yield return "una temática base";
        if (settings.CategoryIds.Count == 0) yield return "una categoría";
    }
}

internal sealed class ToggleAutomationPauseHandler(IAutomationService automation)
    : ICommandHandler<ToggleAutomationPauseCommand, bool>
{
    public async Task<Result<bool>> HandleAsync(ToggleAutomationPauseCommand command, CancellationToken ct = default)
    {
        var settings = await automation.GetSettingsAsync(ct);
        settings.Paused = !settings.Paused;
        await automation.SaveSettingsAsync(settings, ct);
        return settings.Paused;
    }
}
