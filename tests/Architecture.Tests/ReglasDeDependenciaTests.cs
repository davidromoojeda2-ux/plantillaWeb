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

    private static string[] RepositoriosDeAplicacion() =>
        Capas.Aplicacion.GetTypes()
            .Where(t => t.IsInterface && t.Name.EndsWith("Repository", StringComparison.Ordinal) && t.FullName is not null)
            .Select(t => t.FullName!)
            .ToArray();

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
