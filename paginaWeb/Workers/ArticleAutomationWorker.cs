using Application.Articles;
using Application.Common;
using Application.Services;
using Domain.Entities;

namespace paginaWeb.Workers;

/// <summary>
/// Worker embebido que (1) publica los artículos programados cuya fecha venció y
/// (2) ejecuta el pipeline de generación según la frecuencia o un disparo manual.
/// El bucle está blindado para que ningún fallo detenga la aplicación web.
/// </summary>
public sealed class ArticleAutomationWorker : BackgroundService
{
    private static readonly TimeSpan Tick = TimeSpan.FromSeconds(30);

    private readonly IServiceScopeFactory _scopeFactory;
    private readonly AutomationCoordinator _coordinator;
    private readonly ILogger<ArticleAutomationWorker> _logger;

    public ArticleAutomationWorker(
        IServiceScopeFactory scopeFactory,
        AutomationCoordinator coordinator,
        ILogger<ArticleAutomationWorker> logger)
    {
        _scopeFactory = scopeFactory;
        _coordinator = coordinator;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        DateTime? lastRun = DateTime.UtcNow;

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                // Espera una señal manual o el siguiente tick.
                var manual = await _coordinator.WaitForSignalAsync(Tick, stoppingToken);

                var settings = await ReadSettingsAsync(stoppingToken);

                // Las corridas manuales se permiten aunque la automatización esté deshabilitada:
                // el botón "Ejecutar ahora" es una acción explícita del usuario.
                if (!settings.Enabled && !manual) continue;

                // Publicar artículos programados cuya fecha venció.
                await PublishScheduledAsync(stoppingToken);

                var interval = TimeSpan.FromMinutes(Math.Max(1, settings.FrequencyMinutes));
                var due = DateTime.UtcNow - lastRun >= interval;

                if (manual || (due && !settings.Paused))
                {
                    lastRun = DateTime.UtcNow;
                    await RunAsync(manual ? AutomationTrigger.Manual : AutomationTrigger.Programada, stoppingToken);
                }
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error en el worker de automatización.");
            }
        }
    }

    private async Task PublishScheduledAsync(CancellationToken ct)
    {
        using var scope = _scopeFactory.CreateScope();
        var publish = scope.ServiceProvider
            .GetRequiredService<ICommandHandler<PublishScheduledArticlesCommand, int>>();
        var result = await publish.HandleAsync(new PublishScheduledArticlesCommand(), ct);
        if (result is { IsSuccess: true, Value: > 0 })
            _logger.LogInformation("Publicados {Count} artículo(s) programado(s).", result.Value);
    }

    private async Task RunAsync(AutomationTrigger trigger, CancellationToken ct)
    {
        using var scope = _scopeFactory.CreateScope();
        var automation = scope.ServiceProvider.GetRequiredService<IAutomationService>();
        await automation.RunOnceAsync(trigger, ct);
    }

    private async Task<AutomationSettings> ReadSettingsAsync(CancellationToken ct)
    {
        using var scope = _scopeFactory.CreateScope();
        var automation = scope.ServiceProvider.GetRequiredService<IAutomationService>();
        return await automation.GetSettingsAsync(ct);
    }
}
