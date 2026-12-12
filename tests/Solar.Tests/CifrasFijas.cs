using Application.Solar;

namespace Solar.Tests;

/// <summary>Cifras que no cambian: sustituyen al lector con caché de la aplicación.</summary>
internal sealed class CifrasFijas(SolarParameterSet cifras) : ISolarParametersSource
{
    public int Lecturas { get; private set; }

    public ValueTask<SolarParameterSet> GetAsync(CancellationToken ct = default)
    {
        Lecturas++;
        return ValueTask.FromResult(cifras);
    }
}
