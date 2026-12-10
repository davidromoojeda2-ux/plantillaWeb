using System.Text.RegularExpressions;

namespace Architecture.Tests;

/// <summary>
/// Fase 6 (ADR-005): los colores de marca se definen una sola vez, en <c>@theme</c> de
/// <c>Styles/tailwind.css</c>. El resto usa las clases (<c>bg-brand-900</c>) o
/// <c>var(--color-brand-900)</c>.
/// </summary>
public sealed partial class ColoresDeMarcaTests
{
    private static readonly string[] Carpetas = ["Views", "Areas", "Components", "Styles", "Helpers", "wwwroot/js"];
    private static readonly string[] Extensiones = [".cshtml", ".razor", ".css", ".js", ".cs"];

    /// <summary>
    /// Archivos que el cambio <c>paginas-fijas-en-bd</c> elimina o reescribe a la vez que esta fase.
    /// Se quitan de aquí al integrarlo.
    /// </summary>
    private static readonly string[] EnOtroCambio =
    [
        "Views/Home/Contacto.cshtml",
        "Views/Home/PaginaFija.cshtml",
        "Areas/Admin/Views/Secciones/Index.cshtml",
        "Areas/Admin/Views/Secciones/_PageForm.cshtml"
    ];

    [Fact]
    public void Los_codigos_de_marca_solo_estan_en_los_tokens()
    {
        var web = Path.Combine(RaizDelRepositorio(), "paginaWeb");
        var archivos = Carpetas
            .SelectMany(carpeta => Directory.EnumerateFiles(Path.Combine(web, carpeta), "*", SearchOption.AllDirectories))
            .Where(archivo => Extensiones.Contains(Path.GetExtension(archivo)))
            .Select(archivo => Path.GetRelativePath(web, archivo).Replace('\\', '/'))
            .Where(archivo => archivo != "Styles/tailwind.css" && !EnOtroCambio.Contains(archivo))
            .ToList();
        Assert.NotEmpty(archivos);

        var sueltos = archivos
            .SelectMany(archivo => File.ReadLines(Path.Combine(web, archivo))
                .SelectMany(linea => CodigoDeMarca().Matches(linea))
                .Select(codigo => $"{archivo}: {codigo.Value}"))
            .Distinct()
            .ToList();

        Assert.True(sueltos.Count == 0,
            $"Usa los tokens de Styles/tailwind.css en lugar de códigos de marca:\n  {string.Join("\n  ", sueltos)}");
    }

    /// <summary>Paleta anterior (#00296B, #FDC500…) y vigente (#003566, #FFC300…).</summary>
    [GeneratedRegex("#(00296B|003F88|00509D|001D4A|FDC500|FFD500|000E24|001933|003566|00427F|004F99|FFC300|664E00)\\b", RegexOptions.IgnoreCase)]
    private static partial Regex CodigoDeMarca();

    private static string RaizDelRepositorio()
    {
        var carpeta = new DirectoryInfo(AppContext.BaseDirectory);
        while (carpeta is not null && !File.Exists(Path.Combine(carpeta.FullName, "paginaWeb.slnx")))
            carpeta = carpeta.Parent;

        return carpeta?.FullName ?? throw new InvalidOperationException("No se encuentra la raíz del repositorio.");
    }
}
