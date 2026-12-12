using Application.Categories;
using Application.Interfaces;
using Application.Services;
using Domain.Entities;
using Microsoft.Extensions.Caching.Memory;
using Moq;

namespace CasosDeUso.Tests.Categorias;

public class CategoryMenuTests
{
    private static Category Root(string id, int order, CategoryMenuGroup? group = null, string? text = null) =>
        new() { Id = id, Name = id, Slug = id, Order = order, MenuGroup = group, MenuText = text };

    private static async Task<List<MenuCategory>> MenuAsync(params Category[] categories)
    {
        var repository = new Mock<ICategoryRepository>();
        repository.Setup(r => r.GetMenuCategoriesAsync()).ReturnsAsync([.. categories]);
        var emptyCache = new Mock<IMemoryCache>();
        emptyCache.Setup(c => c.CreateEntry(It.IsAny<object>())).Returns(Mock.Of<ICacheEntry>());
        return await new MenuService(emptyCache.Object, repository.Object).GetMenuAsync();
    }

    private static async Task<string[]> SectionsAsync(params Category[] categories) =>
        [.. CategoryMenu.Sections(await MenuAsync(categories)).Select(s => $"{s.Title}: {string.Join(", ", s.Categories.Select(c => c.Name))}")];

    [Fact]
    public async Task Agrupa_por_objetivo_y_respeta_el_orden_dentro_de_cada_grupo()
    {
        var sections = await SectionsAsync(
            Root("guias", 1, CategoryMenuGroup.Ubicacion),
            Root("baterias", 3, CategoryMenuGroup.Instalacion),
            Root("placas", 2, CategoryMenuGroup.Instalacion));

        Assert.Equal(["Instalar y cuidar mis placas: placas, baterias", "Según dónde vivo: guias"], sections);
    }

    [Fact]
    public async Task Las_categorias_sin_grupo_van_al_final_en_mas_temas()
    {
        var sections = await SectionsAsync(Root("eolica", 1), Root("ahorro", 2, CategoryMenuGroup.Ahorro));

        Assert.Equal(["Pagar menos: ahorro", "Más temas: eolica"], sections);
    }

    [Fact]
    public async Task Sin_ningun_grupo_no_hay_titulos()
    {
        var section = Assert.Single(CategoryMenu.Sections(await MenuAsync(Root("placas", 1), Root("ahorro", 2))));

        Assert.Null(section.Title);
        Assert.Equal(["placas", "ahorro"], section.Categories.Select(c => c.Name));
    }

    [Fact]
    public async Task Cada_categoria_lleva_su_texto_y_sus_subcategorias()
    {
        var child = new Category { Id = "autoconsumo", Name = "Autoconsumo", Slug = "autoconsumo", ParentId = "placas" };

        var category = Assert.Single(await MenuAsync(Root("placas", 1, text: "Qué placas elegir"), child));

        Assert.Equal("Qué placas elegir", category.Text);
        Assert.Equal("Autoconsumo", Assert.Single(category.Children).Name);
    }

    [Fact]
    public void Sin_categorias_no_hay_secciones() => Assert.Empty(CategoryMenu.Sections([]));
}
