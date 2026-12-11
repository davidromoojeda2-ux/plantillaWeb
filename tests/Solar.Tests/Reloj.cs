namespace Solar.Tests;

/// <summary>Un instante fijo.</summary>
internal sealed class Reloj(string ahora) : TimeProvider
{
    public override DateTimeOffset GetUtcNow() => DateTimeOffset.Parse(ahora);
}
