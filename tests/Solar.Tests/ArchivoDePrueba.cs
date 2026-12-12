using Application.Solar;
using Domain.Solar;

namespace Solar.Tests;

/// <summary>
/// El archivo de cifras con una versión 0 fija: sin firma y con todas las fuentes consultadas el 10-12-2026. Las
/// pruebas de propuestas no deben depender de si el archivo del repositorio está firmado ni de cuándo se
/// consultaron sus fuentes: eso cambia cada vez que alguien lo revisa.
/// </summary>
internal sealed class ArchivoDePrueba(ISolarParametersFile archivo) : ISolarParametersFile
{
    public static readonly DateOnly Consultado = new(2026, 12, 10);

    public SolarFigureVersion Initial { get; } = SolarFigureVersion.FromFile(
        archivo.Initial.Values.ToDictionary(v => v.Key, v => v.Value with { ConsultedOn = Consultado }),
        archivo.Initial.Aids.ToDictionary(a => a.Key, a => a.Value with { ConsultedOn = Consultado }),
        reviewedBy: null, reviewedOn: null);

    public SolarParameterSet Compose(SolarFigureVersion version) => archivo.Compose(version);
}
