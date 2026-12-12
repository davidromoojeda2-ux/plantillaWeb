using Application.Services;
using Domain.Entities;

namespace Application.Categories;

/// <summary>Grupo del menú con sus categorías. Sin título cuando ninguna categoría tiene grupo.</summary>
public sealed record MenuSection(string? Title, IReadOnlyList<MenuCategory> Categories);

/// <summary>Grupos del menú de categorías: sus títulos, que comparten el sitio y el admin, y el reparto.</summary>
public static class CategoryMenu
{
    public const int MaxText = 70;

    private const string Ungrouped = "Más temas";

    /// <summary>Grupos en el orden en que salen en el menú.</summary>
    public static IReadOnlyList<CategoryMenuGroup> Groups { get; } = Enum.GetValues<CategoryMenuGroup>();

    public static string Title(CategoryMenuGroup group) => group switch
    {
        CategoryMenuGroup.Instalacion => "Instalar y cuidar mis placas",
        CategoryMenuGroup.Ahorro => "Pagar menos",
        CategoryMenuGroup.Ubicacion => "Según dónde vivo",
        _ => throw new ArgumentOutOfRangeException(nameof(group), group, null)
    };

    /// <summary>Solo admite los nombres de la lista; <c>Enum.TryParse</c> aceptaría también números.</summary>
    public static CategoryMenuGroup? Parse(string? value) =>
        Groups.Cast<CategoryMenuGroup?>().FirstOrDefault(g => g.ToString() == value);

    /// <summary>Reparte las categorías por grupo. Las que no tienen van al final para que ninguna desaparezca.</summary>
    public static IReadOnlyList<MenuSection> Sections(IReadOnlyCollection<MenuCategory> menu)
    {
        var sections = Groups
            .Select(group => new MenuSection(Title(group), menu.Where(c => c.Group == group).ToList()))
            .Where(section => section.Categories.Count > 0)
            .ToList();

        var ungrouped = menu.Where(c => c.Group is null).ToList();
        if (ungrouped.Count > 0)
            sections.Add(new MenuSection(sections.Count > 0 ? Ungrouped : null, ungrouped));
        return sections;
    }
}
