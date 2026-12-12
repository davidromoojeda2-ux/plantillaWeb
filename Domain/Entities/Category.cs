using Domain.Common;
using Domain.Exceptions;

namespace Domain.Entities;

/// <summary>
/// Categoría del portal de noticias con soporte de jerarquía (padre/hijo).
/// Permite hasta dos niveles: categoría raíz (ParentId == null) y subcategoría.
/// </summary>
public class Category
{
    public string Id { get; set; } = EntityId.New();

    /// <summary>Id de la categoría padre; null indica categoría raíz.</summary>
    public string? ParentId { get; set; }

    public string Name { get; set; } = string.Empty;

    /// <summary>Slug único para URL amigable, e.g. "tecnologia".</summary>
    public string Slug { get; set; } = string.Empty;

    public string? Description { get; set; }

    /// <summary>Orden de aparición en el menú (ascendente).</summary>
    public int Order { get; set; } = 0;

    /// <summary>Objetivo del lector bajo el que sale en el menú; null la deja en «Más temas». Solo en categorías raíz.</summary>
    public CategoryMenuGroup? MenuGroup { get; set; }

    /// <summary>Frase corta del menú. No es <see cref="Description"/>, que también se publica en los metadatos.</summary>
    public string? MenuText { get; set; }

    /// <summary>Si es true, aparece en el menú de navegación.</summary>
    public bool ShowInMenu { get; set; } = true;

    /// <summary>Si es false, la categoría está oculta en el sitio público.</summary>
    public bool IsActive { get; set; } = true;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

    /// <summary>
    /// Asigna la categoría padre validando que no se cree una auto-referencia cíclica.
    /// </summary>
    public void AsignarPadre(string? parentId)
    {
        var cleanedParentId = string.IsNullOrWhiteSpace(parentId) ? null : parentId.Trim();
        if (!string.IsNullOrEmpty(cleanedParentId) && !string.IsNullOrEmpty(Id) && string.Equals(cleanedParentId, Id, StringComparison.OrdinalIgnoreCase))
        {
            throw new DomainValidationException("Una categoría no puede ser padre de sí misma.", nameof(ParentId));
        }

        ParentId = cleanedParentId;
    }

    /// <summary>
    /// Valida las invariantes de la categoría según las reglas de negocio del dominio.
    /// </summary>
    public void ValidarInvariantes()
    {
        if (string.IsNullOrWhiteSpace(Name))
            throw new DomainValidationException("El nombre de la categoría es obligatorio.", nameof(Name));

        if (string.IsNullOrWhiteSpace(Slug))
            throw new DomainValidationException("El slug de la categoría es obligatorio.", nameof(Slug));

        if (!string.IsNullOrEmpty(ParentId) && !string.IsNullOrEmpty(Id) && string.Equals(ParentId, Id, StringComparison.OrdinalIgnoreCase))
            throw new DomainValidationException("Una categoría no puede ser padre de sí misma.", nameof(ParentId));
    }
}
