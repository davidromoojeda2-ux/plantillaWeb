using Application.Categories;
using Application.Common;
using Application.DTOs;
using Application.Services;
using Moq;

namespace CasosDeUso.Tests.Categorias;

public class CategoryUseCasesTests
{
    private const string Solar = "solar", Baterias = "baterias", Autoconsumo = "autoconsumo";

    private readonly Mock<ICategoryService> _categories = new();
    private readonly Mock<IMenuService> _menu = new();
    private CategoryDto? _saved;

    public CategoryUseCasesTests()
    {
        var all = new List<CategoryResponseDto>
        {
            new() { Id = Solar, Name = "Energía solar", Slug = "solar-en-casa" },
            new() { Id = Baterias, Name = "Baterías", Slug = "baterias" },
            new() { Id = Autoconsumo, Name = "Autoconsumo", Slug = "autoconsumo", ParentId = Solar }
        };
        _categories.Setup(c => c.GetAllAsync()).ReturnsAsync(all);
        _categories.Setup(c => c.SlugExistsAsync(It.IsAny<string>(), It.IsAny<string?>()))
            .ReturnsAsync((string slug, string? except) => all.Any(c => c.Slug == slug && c.Id != except));
        _categories.Setup(c => c.CreateAsync(It.IsAny<CategoryDto>()))
            .Callback((CategoryDto dto) => _saved = dto).ReturnsAsync(new CategoryResponseDto());
        _categories.Setup(c => c.UpdateAsync(It.IsAny<string>(), It.IsAny<CategoryDto>()))
            .Callback((string _, CategoryDto dto) => _saved = dto).ReturnsAsync(new CategoryResponseDto());
    }

    private Task<Result<CategoryResponseDto>> SaveAsync(string? id, CategoryDto values) =>
        new SaveCategoryHandler(_categories.Object, _menu.Object).HandleAsync(new SaveCategoryCommand(id, values));

    [Theory]
    [InlineData(null, "Aerotermia y climatización", null, "aerotermia-y-climatizacion")]
    [InlineData(null, "Baterías", null, "baterias-1")]                         // ya existe: lleva un número
    [InlineData(null, "Otra", "Mi Dirección", "mi-direccion")]
    [InlineData(Solar, "Energía solar", null, "solar-en-casa")]                // sin cambiar el nombre, no se mueve
    [InlineData(Solar, "Solar fotovoltaica", "solar-en-casa", "solar-en-casa")]
    [InlineData(Solar, "Solar fotovoltaica", null, "solar-fotovoltaica")]
    public async Task La_direccion_sale_del_nombre_solo_cuando_hace_falta(string? id, string name, string? slug, string expected)
    {
        var result = await SaveAsync(id, new CategoryDto { Name = name, Slug = slug! });

        Assert.True(result.IsSuccess);
        Assert.Equal(expected, _saved!.Slug);
        _menu.Verify(m => m.InvalidateMenu(), Times.Once);
    }

    [Theory]
    [InlineData(null, Autoconsumo, "dos niveles")]
    [InlineData(null, "no-existe", "dos niveles")]
    [InlineData(Baterias, Baterias, "sí misma")]
    [InlineData(Solar, Baterias, "ya tiene subcategorías")]
    public async Task No_hay_un_tercer_nivel(string? id, string parentId, string reason)
    {
        var result = await SaveAsync(id, new CategoryDto { Name = "Cualquiera", ParentId = parentId });

        Assert.Contains(reason, result.Error!.Message);
        Assert.Null(_saved);
        _menu.Verify(m => m.InvalidateMenu(), Times.Never);
    }

    [Fact]
    public async Task Un_nombre_vacio_o_una_categoria_borrada_no_se_guardan()
    {
        Assert.Equal(ErrorType.Validation, (await SaveAsync(null, new CategoryDto { Name = "  " })).Error!.Type);
        Assert.Equal(ErrorType.NotFound, (await SaveAsync("borrada", new CategoryDto { Name = "Algo" })).Error!.Type);
        Assert.Null(_saved);
    }

    [Fact]
    public async Task El_grupo_y_el_texto_del_menu_se_guardan_sin_espacios_sobrantes()
    {
        var result = await SaveAsync(Solar, new CategoryDto { Name = "Energía solar", MenuGroup = "Ahorro", MenuText = "  Cuánto baja tu factura  " });

        Assert.True(result.IsSuccess);
        Assert.Equal(("Ahorro", "Cuánto baja tu factura"), (_saved!.MenuGroup, _saved.MenuText));
    }

    [Fact]
    public async Task Los_campos_del_menu_en_blanco_se_guardan_vacios()
    {
        await SaveAsync(Solar, new CategoryDto { Name = "Energía solar", MenuGroup = "", MenuText = "  " });

        Assert.Equal((null, null), (_saved!.MenuGroup, _saved.MenuText));
    }

    [Theory]
    [InlineData("Inventado")]
    [InlineData("0")]
    public async Task Un_grupo_del_menu_desconocido_no_se_guarda(string group)
    {
        var result = await SaveAsync(Solar, new CategoryDto { Name = "Energía solar", MenuGroup = group });

        Assert.Equal((ErrorType.Validation, nameof(CategoryDto.MenuGroup)), (result.Error!.Type, result.Error.Field));
        Assert.Null(_saved);
    }

    [Fact]
    public async Task El_texto_del_menu_admite_70_caracteres()
    {
        Assert.True((await SaveAsync(Solar, new CategoryDto { Name = "Energía solar", MenuText = new string('a', 70) })).IsSuccess);

        var result = await SaveAsync(Solar, new CategoryDto { Name = "Energía solar", MenuText = new string('a', 71) });

        Assert.Contains("70", result.Error!.Message);
    }

    [Fact]
    public async Task Una_subcategoria_se_guarda_sin_datos_del_menu()
    {
        await SaveAsync(Baterias, new CategoryDto { Name = "Baterías", ParentId = Solar, MenuGroup = "Ahorro", MenuText = "Algo" });

        Assert.Equal((null, null), (_saved!.MenuGroup, _saved.MenuText));
    }

    [Fact]
    public async Task Borrar_una_principal_borra_sus_subcategorias()
    {
        var delete = new DeleteCategoryHandler(_categories.Object, _menu.Object);

        var result = await delete.HandleAsync(new DeleteCategoryCommand(Solar));

        Assert.Equal(1, result.Value);
        _categories.Verify(c => c.DeleteAsync(Autoconsumo));
        _categories.Verify(c => c.DeleteAsync(Solar));
        _categories.Verify(c => c.DeleteAsync(Baterias), Times.Never);
        _menu.Verify(m => m.InvalidateMenu(), Times.Once);
        Assert.Equal(ErrorType.NotFound, (await delete.HandleAsync(new DeleteCategoryCommand("borrada"))).Error!.Type);
    }
}
