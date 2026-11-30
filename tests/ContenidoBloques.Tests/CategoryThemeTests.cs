using paginaWeb.Helpers;

namespace ContenidoBloques.Tests;

public class CategoryThemeTests
{
    [Theory]
    [InlineData("Placas solares", "solar")]
    [InlineData("Baterías solares", "baterias")]
    [InlineData("Ayudas y subvenciones", "ayudas")]
    [InlineData("Guías por comunidad autónoma", "region")]
    [InlineData("Comunidades de vecinos", "comunidad")]
    [InlineData("Instalación y mantenimiento", "instalacion")]
    [InlineData("Ahorro y rentabilidad", "ahorro")]
    [InlineData("Energía eólica", "eolica")]
    public void Resuelve_el_tema_de_las_categorias_del_portal(string categoryName, string expectedKey)
    {
        Assert.Equal(expectedKey, CategoryTheme.Resolve(categoryName).Key);
    }

    [Fact]
    public void Usa_el_slug_cuando_el_nombre_no_coincide()
    {
        Assert.Equal("baterias", CategoryTheme.Resolve("Almacenaje", "baterias-solares").Key);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("Actualidad")]
    public void Devuelve_el_tema_general_si_no_hay_coincidencias(string? categoryName)
    {
        var theme = CategoryTheme.Resolve(categoryName);

        Assert.Same(CategoryTheme.General, theme);
        Assert.Equal("theme-general", theme.CssClass);
    }

    [Fact]
    public void No_confunde_palabras_cortas_con_prefijos()
    {
        // "red" solo coincide como palabra completa, no dentro de "credito".
        Assert.Equal("general", CategoryTheme.Resolve("Crédito personal").Key);
    }

    [Fact]
    public void Todos_los_temas_tienen_un_icono_definido()
    {
        string[] names =
        [
            "Placas solares", "Baterías", "Ayudas", "Guías", "Comunidades", "Instalación", "Ahorro",
            "Eólica", "Movilidad", "Hogar", "Red eléctrica", "Sostenibilidad", "Actualidad",
        ];

        foreach (var name in names)
            Assert.True(IconLibrary.Has(CategoryTheme.Resolve(name).Icon), $"Falta el icono del tema de '{name}'.");
    }
}
