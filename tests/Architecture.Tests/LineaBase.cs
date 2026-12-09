namespace Architecture.Tests;

public enum Regla
{
    DominioIndependiente,
    AplicacionSinInfraestructura,
    AplicacionSinAspNet,
    WebSinInfraestructura,
    WebSinRepositorios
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
        // Fase 1: ImageService e ImageMapper pasan detrás de interfaces de la capa de aplicación.
        [Regla.WebSinInfraestructura] =
        [
            "paginaWeb.Areas.Admin.Controllers.ArticulosController",
            "paginaWeb.Areas.Admin.Controllers.DashboardController",
            "paginaWeb.Areas.Admin.Controllers.ImagenesController",
            "paginaWeb.Components.Admin.ArticleList",
            "paginaWeb.Controllers.CategoryController",
            "paginaWeb.Controllers.HomeController",
            "paginaWeb.Controllers.PublicacionesController",
            "paginaWeb.Controllers.SeoController",
            "paginaWeb.Helpers.ImageCatalogHelper"
        ],
        // Fase 2: la revalidación de la sesión del admin pasa a un caso de uso.
        [Regla.WebSinRepositorios] =
        [
            "paginaWeb.Realtime.RevalidatingAdminAuthenticationStateProvider"
        ]
    };

    public static IReadOnlySet<string> Para(Regla regla) =>
        new HashSet<string>(Violaciones[regla], StringComparer.Ordinal);
}
