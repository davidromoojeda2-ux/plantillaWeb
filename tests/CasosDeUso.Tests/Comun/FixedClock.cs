namespace CasosDeUso.Tests;

/// <summary>Reloj UTC que solo avanza cuando la prueba lo pide.</summary>
internal sealed class FixedClock(DateTime now) : TimeProvider
{
    private DateTimeOffset _now = new(now, TimeSpan.Zero);
    public void Advance(TimeSpan by) => _now = _now.Add(by);
    public override DateTimeOffset GetUtcNow() => _now;
}
