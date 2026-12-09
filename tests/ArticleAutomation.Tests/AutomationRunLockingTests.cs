using Domain.Entities;
using Domain.Events;
using Moq;

namespace ArticleAutomation.Tests;

/// <summary>La corrida respeta el bloqueo compartido y avisa de su progreso por el outbox.</summary>
public class AutomationRunLockingTests
{
    [Fact]
    public async Task RunOnceAsync_No_Hace_Nada_Si_Otra_Corrida_Tiene_El_Bloqueo()
    {
        var harness = new AutomationHarness();
        await using var held = await harness.Lock.TryAcquireAsync();

        var run = await harness.CreateService().RunOnceAsync(AutomationTrigger.Manual);

        Assert.Null(run);
        harness.State.Verify(s => s.InsertRunAsync(It.IsAny<AutomationRun>()), Times.Never);
    }

    [Fact]
    public async Task RunOnceAsync_Libera_El_Bloqueo_Al_Terminar()
    {
        var harness = new AutomationHarness();

        await harness.CreateService().RunOnceAsync(AutomationTrigger.Manual);

        Assert.False(await harness.Lock.IsBusyAsync());
    }

    [Fact]
    public async Task RunOnceAsync_Avisa_Inicio_Progreso_Y_Fin_Por_El_Outbox()
    {
        var harness = new AutomationHarness();

        var run = await harness.CreateService().RunOnceAsync(AutomationTrigger.Manual);

        var changes = harness.Events.OfType<AutomationRunChanged>().Select(e => e.Change).ToList();
        Assert.All(harness.Events.OfType<AutomationRunChanged>(), e => Assert.Equal(run!.Id, e.RunId));
        Assert.Equal(AutomationRunChange.Started, changes.First());
        Assert.Contains(AutomationRunChange.ArticleGenerated, changes);
        Assert.Equal(AutomationRunChange.Completed, changes.Last());
    }

    [Fact]
    public async Task RunOnceAsync_Queda_Detenida_Si_Se_Pide_Parar()
    {
        var harness = new AutomationHarness();
        harness.Ai
            .Setup(a => a.GenerateAsync(It.IsAny<Application.Interfaces.TopicGenerationRequest>(), It.IsAny<CancellationToken>()))
            .Returns(async (Application.Interfaces.TopicGenerationRequest _, CancellationToken ct) =>
            {
                await harness.Lock.RequestStopAsync(CancellationToken.None);
                ct.ThrowIfCancellationRequested();
                throw new InvalidOperationException("No debería llegar aquí.");
            });

        var run = await harness.CreateService().RunOnceAsync(AutomationTrigger.Manual);

        Assert.Equal(AutomationRunStatus.Detenido, run!.Status);
        Assert.Equal(AutomationRunChange.Stopped, harness.Events.OfType<AutomationRunChanged>().Last().Change);
    }
}
