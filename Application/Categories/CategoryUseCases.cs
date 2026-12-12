using Application.Common;
using Application.DTOs;
using Application.Security;
using Application.Services;

namespace Application.Categories;

/// <summary>
/// Crea una categoría (sin <paramref name="Id"/>) o la actualiza. Sin slug sale del nombre; al editar, solo si el
/// nombre cambia: la dirección pública no se mueve por tocar el orden o la descripción.
/// </summary>
[RequiresPermission(Permission.CategoriesManage)]
public sealed record SaveCategoryCommand(string? Id, CategoryDto Values) : ICommand<CategoryResponseDto>;

/// <summary>Borra una categoría con sus subcategorías. Devuelve cuántas subcategorías se borraron.</summary>
[RequiresPermission(Permission.CategoriesManage)]
public sealed record DeleteCategoryCommand(string Id) : ICommand<int>;

internal sealed class SaveCategoryHandler(ICategoryService categories, IMenuService menu)
    : ICommandHandler<SaveCategoryCommand, CategoryResponseDto>
{
    private const int MaxName = 100;
    private const int MaxDescription = 500;

    public async Task<Result<CategoryResponseDto>> HandleAsync(SaveCategoryCommand command, CancellationToken ct = default)
    {
        var values = command.Values;
        var name = (values.Name ?? string.Empty).Trim();
        if (name.Length is 0 or > MaxName)
            return Error.Validation($"El nombre es obligatorio y admite hasta {MaxName} caracteres.", nameof(values.Name));
        if (values.Description?.Trim().Length > MaxDescription)
            return Error.Validation($"La descripción admite hasta {MaxDescription} caracteres.", nameof(values.Description));

        var menuGroup = NullIfBlank(values.MenuGroup);
        if (menuGroup is not null && CategoryMenu.Parse(menuGroup) is null)
            return Error.Validation("Elige un grupo del menú de la lista.", nameof(values.MenuGroup));
        var menuText = NullIfBlank(values.MenuText);
        if (menuText?.Length > CategoryMenu.MaxText)
            return Error.Validation($"El texto del menú admite hasta {CategoryMenu.MaxText} caracteres.", nameof(values.MenuText));

        var all = await categories.GetAllAsync();
        var current = command.Id is null ? null : all.FirstOrDefault(c => c.Id == command.Id);
        if (command.Id is not null && current is null)
            return Error.NotFound("La categoría no existe.");

        var parentId = NullIfBlank(values.ParentId);
        if (ParentError(parentId, current, all) is { } parentError)
            return parentError;

        var saved = new CategoryDto
        {
            Name = name,
            Slug = await ResolveSlugAsync(values.Slug, name, current),
            ParentId = parentId,
            Description = values.Description,
            // Las subcategorías salen dentro de su categoría principal: no tienen sitio propio en el menú.
            MenuGroup = parentId is null ? menuGroup : null,
            MenuText = parentId is null ? menuText : null,
            Order = values.Order,
            ShowInMenu = values.ShowInMenu,
            IsActive = values.IsActive
        };

        var result = current is null
            ? await categories.CreateAsync(saved)
            : await categories.UpdateAsync(current.Id, saved);
        menu.InvalidateMenu();
        return result;
    }

    private static string? NullIfBlank(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private static Error? ParentError(string? parentId, CategoryResponseDto? current, List<CategoryResponseDto> all)
    {
        if (parentId is null) return null;

        const string field = nameof(CategoryDto.ParentId);
        if (parentId == current?.Id)
            return Error.Validation("Una categoría no puede ser padre de sí misma.", field);
        if (all.FirstOrDefault(c => c.Id == parentId) is not { ParentId: null })
            return Error.Validation("Elige una categoría principal: solo hay dos niveles.", field);
        if (current is not null && all.Any(c => c.ParentId == current.Id))
            return Error.Validation("No puedes convertir en subcategoría una categoría que ya tiene subcategorías.", field);
        return null;
    }

    private async Task<string> ResolveSlugAsync(string? requested, string name, CategoryResponseDto? current)
    {
        if (current is not null && requested?.Trim() == current.Slug) return current.Slug;
        // Escrito a mano: si ya existe, lo rechaza el servicio en vez de cambiarlo sin avisar.
        if (SlugGenerator.Slugify(requested) is { Length: > 0 } slug) return slug;
        if (current is not null && current.Name == name) return current.Slug;

        var baseSlug = SlugGenerator.Slugify(name) is { Length: > 0 } fromName ? fromName : "categoria";
        var candidate = baseSlug;
        for (var i = 1; await categories.SlugExistsAsync(candidate, current?.Id); i++)
            candidate = $"{baseSlug}-{i}";
        return candidate;
    }
}

internal sealed class DeleteCategoryHandler(ICategoryService categories, IMenuService menu)
    : ICommandHandler<DeleteCategoryCommand, int>
{
    public async Task<Result<int>> HandleAsync(DeleteCategoryCommand command, CancellationToken ct = default)
    {
        var all = await categories.GetAllAsync();
        if (all.All(c => c.Id != command.Id))
            return Error.NotFound("La categoría no existe.");

        var children = all.Where(c => c.ParentId == command.Id).ToList();
        foreach (var child in children)
            await categories.DeleteAsync(child.Id);
        await categories.DeleteAsync(command.Id);

        menu.InvalidateMenu();
        return children.Count;
    }
}
