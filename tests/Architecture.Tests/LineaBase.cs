namespace Architecture.Tests;

public enum Regla
{
    DominioIndependiente,
    AplicacionSinInfraestructura,
    AplicacionSinAspNet,
    WebSinInfraestructura,
    WebSinRepositorios,
    AplicacionSinHangfire,
    WorkerSinWeb
}

/// <summary>
/// Violaciones que existían al crear las reglas (fase 0). Las fases 1 a 3 las van eliminando;
/// no se añaden entradas nuevas salvo con un ADR que lo justifique.
/// </summary>
internal static class LineaBase
{
    private static readonly Dictionary<Regla, string[]> Violaciones = new()
    {
        [Regla.DominioIndependiente] = [],
        [Regla.AplicacionSinInfraestructura] = [],
        [Regla.AplicacionSinAspNet] = [],
        // Fase 5: reglas nuevas, nacen sin violaciones.
        [Regla.AplicacionSinHangfire] = [],
        [Regla.WorkerSinWeb] = [],
        // Vaciada en la fase 1: la web usa IImageService en lugar de Infrastructure.Storage.ImageService.
        [Regla.WebSinInfraestructura] = [],
        // Fase 2: la revalidación de la sesión del admin pasa a un caso de uso.
        [Regla.WebSinRepositorios] =
        [
            "paginaWeb.Realtime.RevalidatingAdminAuthenticationStateProvider"
        ]
    };

    public static IReadOnlySet<string> Para(Regla regla) =>
        new HashSet<string>(Violaciones[regla], StringComparer.Ordinal);
}
