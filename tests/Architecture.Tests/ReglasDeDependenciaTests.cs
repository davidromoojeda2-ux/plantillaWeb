using System.Xml.Linq;
using NetArchTest.Rules;
using Xunit.Abstractions;

namespace Architecture.Tests;

/// <summary>
/// Reglas de la sección 2.3 de <c>docs/plan-refactorizacion-proyecto-actual.md</c>, en modo informe:
/// las violaciones existentes están en <see cref="LineaBase"/> y solo fallan las nuevas. Cuando una
/// fase corrige una violación, la prueba pide quitarla de la línea base para que no vuelva.
/// </summary>
public sealed class ReglasDeDependenciaTests(ITestOutputHelper output)
{
    [Fact]
    public void El_dominio_no_depende_de_MongoDB_ni_de_ASP_NET_ni_de_otras_capas() =>
        Comprobar(
            Regla.DominioIndependiente,
            Types.InAssembly(Capas.Dominio)
                .ShouldNot()
                .HaveDependencyOnAny("MongoDB", "Microsoft.AspNetCore", Capas.NamespaceAplicacion, Capas.NamespaceInfraestructura)
                .GetResult());

    [Fact]
    public void La_aplicacion_no_depende_de_MongoDB_ni_de_la_infraestructura() =>
        Comprobar(
            Regla.AplicacionSinInfraestructura,
            Types.InAssembly(Capas.Aplicacion)
                .ShouldNot()
                .HaveDependencyOnAny("MongoDB", Capas.NamespaceInfraestructura)
                .GetResult());

    [Fact]
    public void La_aplicacion_no_depende_de_ASP_NET() =>
        Comprobar(
            Regla.AplicacionSinAspNet,
            Types.InAssembly(Capas.Aplicacion)
                .ShouldNot()
                .HaveDependencyOn("Microsoft.AspNetCore")
                .GetResult());

    // La regla anterior solo ve los tipos que se usan; esta impide además volver a enlazar el marco
    // compartido de ASP.NET Core (fase 1: la aplicación depende solo de Microsoft.Extensions.*).
    [Fact]
    public void El_proyecto_de_aplicacion_no_referencia_el_marco_de_ASP_NET()
    {
        var proyecto = XDocument.Load(Path.Combine(RaizDelRepositorio(), "Application", "Application.csproj"));

        var marcos = proyecto.Descendants("FrameworkReference")
            .Select(e => (string?)e.Attribute("Include"))
            .ToList();
        var paquetesAspNet = proyecto.Descendants("PackageReference")
            .Select(e => (string?)e.Attribute("Include") ?? "")
            .Where(p => p.StartsWith("Microsoft.AspNetCore", StringComparison.OrdinalIgnoreCase))
            .ToList();

        Assert.True(marcos.Count == 0, $"Application no debe tener FrameworkReference: {string.Join(", ", marcos)}");
        Assert.True(paquetesAspNet.Count == 0, $"Application no debe usar paquetes de ASP.NET: {string.Join(", ", paquetesAspNet)}");
    }

    [Fact]
    public void La_web_solo_usa_la_infraestructura_en_la_raiz_de_composicion() =>
        Comprobar(
            Regla.WebSinInfraestructura,
            Types.InAssembly(Capas.Web)
                .That().DoNotHaveName("Program")
                .ShouldNot()
                .HaveDependencyOn(Capas.NamespaceInfraestructura)
                .GetResult());

    [Fact]
    public void La_web_no_usa_repositorios() =>
        Comprobar(
            Regla.WebSinRepositorios,
            Types.InAssembly(Capas.Web)
                .That().DoNotHaveName("Program")
                .ShouldNot()
                .HaveDependencyOnAny(RepositoriosDeAplicacion())
                .GetResult());

    // Fase 8 (ADR-008): las herramientas MCP solo llaman a casos de uso, sin línea base.
    [Fact]
    public void Las_herramientas_MCP_solo_usan_casos_de_uso()
    {
        var resultado = Types.InAssembly(Capas.Web)
            .That().ResideInNamespace("paginaWeb.Mcp")
            .ShouldNot()
            .HaveDependencyOnAny("Application.Services", "Application.Interfaces", Capas.NamespaceInfraestructura)
            .GetResult();

        Assert.True(resultado.IsSuccessful, string.Join(", ", resultado.FailingTypeNames ?? []));
    }

    // Fase 5 (ADR-004): Hangfire es un detalle de infraestructura; la aplicación solo ve IBackgroundJobQueue.
    [Fact]
    public void El_dominio_y_la_aplicacion_no_dependen_de_Hangfire()
    {
        Comprobar(
            Regla.AplicacionSinHangfire,
            Types.InAssemblies([Capas.Dominio, Capas.Aplicacion])
                .ShouldNot()
                .HaveDependencyOn("Hangfire")
                .GetResult());
    }

    [Fact]
    public void El_worker_no_depende_de_la_web() =>
        Comprobar(
            Regla.WorkerSinWeb,
            Types.InAssembly(Capas.Worker)
                .ShouldNot()
                .HaveDependencyOn("paginaWeb")
                .GetResult());

    private static string[] RepositoriosDeAplicacion() =>
        Capas.Aplicacion.GetTypes()
            .Where(t => t.IsInterface && t.Name.EndsWith("Repository", StringComparison.Ordinal) && t.FullName is not null)
            .Select(t => t.FullName!)
            .ToArray();

    private static string RaizDelRepositorio()
    {
        for (var dir = new DirectoryInfo(AppContext.BaseDirectory); dir is not null; dir = dir.Parent)
        {
            if (File.Exists(Path.Combine(dir.FullName, "paginaWeb.slnx")))
                return dir.FullName;
        }

        throw new InvalidOperationException("No se encontró paginaWeb.slnx por encima de la carpeta de las pruebas.");
    }

    private void Comprobar(Regla regla, TestResult resultado)
    {
        var violaciones = (resultado.FailingTypeNames ?? [])
            .Select(NombreDeTipoRaiz)
            .ToHashSet(StringComparer.Ordinal);
        var conocidas = LineaBase.Para(regla);

        var nuevas = violaciones.Except(conocidas).OrderBy(n => n, StringComparer.Ordinal).ToList();
        var corregidas = conocidas.Except(violaciones).OrderBy(n => n, StringComparer.Ordinal).ToList();

        output.WriteLine($"{regla}: {violaciones.Count} violación(es) conocida(s) en la línea base.");
        foreach (var nombre in violaciones.Intersect(conocidas).OrderBy(n => n, StringComparer.Ordinal))
            output.WriteLine($"  · {nombre}");

        Assert.True(nuevas.Count == 0,
            $"Violaciones nuevas de la regla {regla}:\n  {string.Join("\n  ", nuevas)}");
        Assert.True(corregidas.Count == 0,
            $"Estos tipos ya cumplen la regla {regla}; quítalos de LineaBase:\n  {string.Join("\n  ", corregidas)}");
    }

    // Los tipos anidados y los generados por el compilador (lambdas, async) cuentan como su tipo raíz.
    private static string NombreDeTipoRaiz(string nombre)
    {
        var raiz = nombre.Split('+')[0];
        var generado = raiz.IndexOf('<');
        return generado > 0 ? raiz[..generado] : raiz;
    }
}
