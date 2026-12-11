using System.Text.RegularExpressions;
using Domain.ValueObjects;

namespace CasosDeUso.Tests.Seo;

/// <summary>
/// En Linux, <c>Uri.TryCreate("/ruta", UriKind.Absolute)</c> da una dirección <c>file://</c>; en Windows, no.
/// Como las pruebas corren en los dos, la regla se protege leyendo el código fuente.
/// </summary>
public class EnlacesDelSitioTests
{
    [Theory]
    [InlineData("/articulos/destino")]
    [InlineData("/articulos/destino#precio")]
    [InlineData("//unautonomo.com/articulos/destino")]
    [InlineData("\\\\servidor\\carpeta")]
    [InlineData("")]
    [InlineData(null)]
    public void Una_ruta_del_sitio_nunca_es_una_direccion_absoluta(string? value) =>
        Assert.False(WebUri.TryCreateAbsolute(value, out _));

    [Theory]
    [InlineData("https://unautonomo.com/articulos/destino", "https")]
    [InlineData("http://unautonomo.com/", "http")]
    [InlineData("mailto:hola@unautonomo.com", "mailto")]
    public void Una_direccion_con_esquema_es_absoluta(string value, string scheme)
    {
        Assert.True(WebUri.TryCreateAbsolute(value, out var uri));
        Assert.Equal(scheme, uri.Scheme);
    }

    // Archivos donde una ruta que empieza por «/» no puede llegar a Uri.TryCreate, o donde el esquema se
    // comprueba después, así que «file» se descarta igual. Cualquier archivo nuevo debe usar WebUri o justificarse aquí.
    private static readonly Dictionary<string, string> Revisados = new(StringComparer.OrdinalIgnoreCase)
    {
        ["Domain/ValueObjects/WebUri.cs"] = "Es el método compartido.",
        ["Domain/ValueObjects/SafeUrl.cs"] = "Trata la ruta con «/» antes de llegar a Uri.",
        ["Domain/ValueObjects/YouTubeVideoId.cs"] = "Exige esquema http o https.",
        ["Domain/Entities/Author.cs"] = "Exige esquema https.",
        ["Domain/Entities/AdvertisingSettings.cs"] = "Exige esquema https y un host de la lista.",
        ["Application/Services/SiteSettingsService.cs"] = "Exige esquema http o https.",
        ["Application/Media/MediaReferences.cs"] = "Trata la ruta con «/» antes de llegar a Uri y exige http o https.",
        ["Application/Agents/AgentQueries.cs"] = "La base sale de la configuración y exige http o https.",
        ["Application/Agents/ContentHealth.cs"] = "La base sale de la configuración y exige http o https.",
        ["Infrastructure/Agents/SitePageAuditor.cs"] = "Compara el host de la canonical, que si es una ruta no coincide en ningún sistema.",
        ["Infrastructure/Security/GanssHtmlSanitizer.cs"] = "Exige esquema http o https para añadir target y rel.",
        ["paginaWeb/Models/Autores/AuthorPageViewModel.cs"] = "Solo recibe direcciones https validadas por el autor.",
        ["paginaWeb/Seo/SitemapDocumentBuilder.cs"] = "Exige esquema http o https y si no resuelve contra la base.",
    };

    [Fact]
    public void Ningun_codigo_interpreta_un_enlace_como_absoluto_sin_pasar_por_WebUri()
    {
        var raiz = RaizDelRepositorio();
        var llamada = new Regex(@"Uri\.TryCreate\([^;{}]*UriKind\.Absolute", RegexOptions.Singleline);
        var sinRevisar = new List<string>();

        foreach (var carpeta in new[] { "Domain", "Application", "Infrastructure", "paginaWeb" })
        {
            foreach (var archivo in Directory.EnumerateFiles(Path.Combine(raiz, carpeta), "*.*", SearchOption.AllDirectories)
                         .Where(f => f.EndsWith(".cs") || f.EndsWith(".razor") || f.EndsWith(".cshtml")))
            {
                var relativo = Path.GetRelativePath(raiz, archivo).Replace('\\', '/');
                if (relativo.Contains("/obj/") || relativo.Contains("/bin/") || relativo.Contains("/node_modules/")) continue;
                if (Revisados.ContainsKey(relativo)) continue;
                if (llamada.IsMatch(File.ReadAllText(archivo))) sinRevisar.Add(relativo);
            }
        }

        Assert.True(sinRevisar.Count == 0,
            "Usa WebUri.TryCreateAbsolute en lugar de Uri.TryCreate(..., UriKind.Absolute) en: " + string.Join(", ", sinRevisar));
    }

    private static string RaizDelRepositorio()
    {
        for (var dir = new DirectoryInfo(AppContext.BaseDirectory); dir is not null; dir = dir.Parent)
            if (File.Exists(Path.Combine(dir.FullName, "paginaWeb.slnx"))) return dir.FullName;

        throw new InvalidOperationException("No se encontró paginaWeb.slnx por encima de la carpeta de las pruebas.");
    }
}
