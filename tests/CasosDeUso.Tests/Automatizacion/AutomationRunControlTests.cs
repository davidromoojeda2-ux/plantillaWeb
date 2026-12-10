using Application.Automation;
using Application.Interfaces;
using Application.Realtime;
using Domain.Entities;
using Domain.Events;
using Moq;

namespace CasosDeUso.Tests.Automatizacion;

public class AutomationRunControlTests
{
    private static readonly DateTime Now = new(2026, 12, 9, 12, 0, 0, DateTimeKind.Utc);

    private readonly Mock<IAutomationRunLock> _lock = new();
    private readonly Mock<IBackgroundJobQueue> _jobs = new();
    private readonly Mock<IAutomationStateRepository> _state = new();

    private static AutomationSettings Settings(bool enabled = true, bool paused = false, int frequency = 60) =>
        new() { Enabled = enabled, Paused = paused, FrequencyMinutes = frequency, BaseTopics = ["placas solares"] };

    [Theory]
    [InlineData(false, false, 120, false)] // deshabilitada
    [InlineData(true, true, 120, false)]   // pausada
    [InlineData(true, false, 59, false)]   // aún no pasa la frecuencia
    [InlineData(true, false, 60, true)]    // justo la frecuencia
    [InlineData(true, false, 61, true)]
    public void IsDue_Respeta_Habilitada_Pausa_Y_Frecuencia(bool enabled, bool paused, int minutesAgo, bool expected)
    {
        var due = AutomationSchedule.IsDue(Settings(enabled, paused), Now.AddMinutes(-minutesAgo), Now);
        Assert.Equal(expected, due);
    }

    [Fact]
    public void IsDue_Sin_Tematicas_Base_No_Toca()
    {
        var settings = Settings();
        settings.BaseTopics = [" "];

        Assert.False(AutomationSchedule.IsDue(settings, null, Now));
    }

    [Fact]
    public void IsDue_Sin_Corridas_Previas_Toca_Ya()
    {
        Assert.True(AutomationSchedule.IsDue(Settings(), null, Now));
    }

    [Fact]
    public void IsDue_Frecuencia_Cero_Cuenta_Como_Un_Minuto()
    {
        Assert.True(AutomationSchedule.IsDue(Settings(frequency: 0), Now.AddMinutes(-1), Now));
        Assert.False(AutomationSchedule.IsDue(Settings(frequency: 0), Now.AddSeconds(-30), Now));
    }

    [Fact]
    public async Task Start_Marca_La_Peticion_Y_Encola_Una_Corrida_Manual()
    {
        var result = await new StartAutomationRunHandler(_lock.Object, _jobs.Object)
            .HandleAsync(new StartAutomationRunCommand());

        Assert.True(result.IsSuccess);
        _lock.Verify(l => l.MarkRequestedAsync(It.IsAny<CancellationToken>()), Times.Once);
        _jobs.Verify(j => j.EnqueueAutomationRunAsync(AutomationTrigger.Manual, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Start_No_Encola_Otra_Si_Ya_Hay_Una_En_Curso()
    {
        _lock.Setup(l => l.IsBusyAsync(It.IsAny<CancellationToken>())).ReturnsAsync(true);

        var result = await new StartAutomationRunHandler(_lock.Object, _jobs.Object)
            .HandleAsync(new StartAutomationRunCommand());

        Assert.True(result.IsFailure);
        _jobs.Verify(j => j.EnqueueAutomationRunAsync(It.IsAny<AutomationTrigger>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Stop_Devuelve_Si_Habia_Una_Corrida(bool running)
    {
        _lock.Setup(l => l.RequestStopAsync(It.IsAny<CancellationToken>())).ReturnsAsync(running);

        var result = await new StopAutomationRunHandler(_lock.Object).HandleAsync(new StopAutomationRunCommand());

        Assert.Equal(running, result.Value);
    }

    [Fact]
    public async Task ScheduleDue_Encola_Una_Corrida_Programada_Cuando_Toca()
    {
        GivenLastRunMinutesAgo(61);

        var result = await ScheduleDue().HandleAsync(new ScheduleDueAutomationRunCommand());

        Assert.True(result.Value);
        _lock.Verify(l => l.MarkRequestedAsync(It.IsAny<CancellationToken>()), Times.Once);
        _jobs.Verify(j => j.EnqueueAutomationRunAsync(AutomationTrigger.Programada, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task ScheduleDue_No_Encola_Si_Hay_Una_Corrida_En_Curso_O_Pedida()
    {
        GivenLastRunMinutesAgo(61);
        _lock.Setup(l => l.IsBusyAsync(It.IsAny<CancellationToken>())).ReturnsAsync(true);

        var result = await ScheduleDue().HandleAsync(new ScheduleDueAutomationRunCommand());

        Assert.False(result.Value);
        _jobs.Verify(j => j.EnqueueAutomationRunAsync(It.IsAny<AutomationTrigger>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task ScheduleDue_No_Encola_Si_No_Toca()
    {
        GivenLastRunMinutesAgo(10);

        var result = await ScheduleDue().HandleAsync(new ScheduleDueAutomationRunCommand());

        Assert.False(result.Value);
        _lock.Verify(l => l.MarkRequestedAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Notifier_Actualiza_La_Foto_Y_Avisa_Al_Panel()
    {
        var run = new AutomationRun { Status = AutomationRunStatus.EnProgreso, DiscoveredTopicsCount = 3 };
        _state.Setup(s => s.GetRunAsync(run.Id)).ReturnsAsync(run);
        var live = new AutomationLiveState();
        var changes = new Mock<ICmsChangePublisher>();

        await new AutomationProgressNotifier(_state.Object, live, changes.Object)
            .HandleAsync(new AutomationRunChanged(run.Id, AutomationRunChange.ArticleGenerated, Now));

        Assert.Equal(run.Id, live.Snapshot().RunId);
        Assert.Equal(3, live.Snapshot().DiscoveredTopicsCount);
        changes.Verify(c => c.Publish(CmsModule.Automation, run.Id, CmsChangeOperation.ArticleGenerated), Times.Once);
    }

    [Fact]
    public async Task Notifier_No_Tapa_La_Corrida_En_Curso_Con_Una_Antigua()
    {
        var current = new AutomationRun { Status = AutomationRunStatus.EnProgreso };
        var old = new AutomationRun { Status = AutomationRunStatus.Completado };
        _state.Setup(s => s.GetRunAsync(old.Id)).ReturnsAsync(old);
        var live = new AutomationLiveState();
        live.Sync(current);

        await new AutomationProgressNotifier(_state.Object, live)
            .HandleAsync(new AutomationRunChanged(old.Id, AutomationRunChange.DecisionResolved, Now));

        Assert.Equal(current.Id, live.Snapshot().RunId);
        Assert.True(live.Snapshot().IsRunning);
    }

    private ScheduleDueAutomationRunHandler ScheduleDue() =>
        new(_state.Object, _lock.Object, _jobs.Object, new FixedClock(Now));

    private void GivenLastRunMinutesAgo(int minutes)
    {
        _state.Setup(s => s.GetSettingsAsync()).ReturnsAsync(Settings());
        _state.Setup(s => s.GetRunsAsync(0, 1)).ReturnsAsync([new AutomationRun { StartedAt = Now.AddMinutes(-minutes) }]);
    }

    private sealed class FixedClock(DateTime now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => new(now);
    }
}
