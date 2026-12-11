using NetArchTest.Rules;

namespace Architecture.Tests;

/// <summary>
/// Reglas de la fase 3 (plan, sección 4; ADR-005). Son estrictas, sin línea base: el sitio público ya
/// las cumple. Van aparte de <see cref="ReglasDeDependenciaTests"/> para no tocar <c>LineaBase</c>.
/// </summary>
public sealed class VistasPublicasTests
{
    /// <summary>Controladores que pintan páginas públicas. Seo y Descargas no pintan vistas.</summary>
    private static readonly string[] ControladoresDePaginas =
    [
        "paginaWeb.Controllers.HomeController",
        "paginaWeb.Controllers.CategoryController",
        "paginaWeb.Controllers.PublicacionesController",
        "paginaWeb.Controllers.CalculadoraController"
    ];

    private static readonly string[] ServiciosDeAplicacion = ["Application.Services", "Application.Interfaces"];

    [Fact]
    public void Las_vistas_publicas_no_inyectan_servicios()
    {
        var vistas = Path.Combine(RaizDelRepositorio(), "paginaWeb", "Views");
        var conInject = Directory.EnumerateFiles(vistas, "*.cshtml", SearchOption.AllDirectories)
            .Where(archivo => File.ReadLines(archivo).Any(linea => linea.TrimStart().StartsWith("@inject", StringComparison.Ordinal)))
            .Select(archivo => Path.GetRelativePath(vistas, archivo))
            .ToList();

        Assert.True(conInject.Count == 0,
            $"Las vistas públicas no pueden usar @inject (usa el modelo, un View Component o un Tag Helper):\n  {string.Join("\n  ", conInject)}");
    }

    [Fact]
    public void Los_controladores_de_paginas_solo_usan_casos_de_uso()
    {
        var controladores = Types.InAssembly(Capas.Web)
            .That().ResideInNamespace("paginaWeb.Controllers")
            .And().HaveNameMatching($"^({string.Join('|', ControladoresDePaginas.Select(n => n.Split('.')[^1]))})$");
        Assert.Equal(ControladoresDePaginas.Length, controladores.GetTypes().Count());

        var resultado = controladores
            .ShouldNot().HaveDependencyOnAny(ServiciosDeAplicacion)
            .GetResult();

        Assert.True(resultado.IsSuccessful,
            $"Estos controladores dependen de servicios en lugar de casos de uso:\n  {string.Join("\n  ", resultado.FailingTypeNames ?? [])}");
    }

    [Fact]
    public void Los_View_Components_publicos_solo_usan_casos_de_uso()
    {
        var resultado = Types.InAssembly(Capas.Web)
            .That().ResideInNamespace("paginaWeb.ViewComponents")
            .ShouldNot().HaveDependencyOnAny(ServiciosDeAplicacion)
            .GetResult();

        Assert.True(resultado.IsSuccessful,
            $"Estos View Components dependen de servicios en lugar de casos de uso:\n  {string.Join("\n  ", resultado.FailingTypeNames ?? [])}");
    }

    private static string RaizDelRepositorio()
    {
        for (var dir = new DirectoryInfo(AppContext.BaseDirectory); dir is not null; dir = dir.Parent)
        {
            if (File.Exists(Path.Combine(dir.FullName, "paginaWeb.slnx")))
                return dir.FullName;
        }

        throw new InvalidOperationException("No se encontró paginaWeb.slnx por encima de la carpeta de las pruebas.");
    }
}
