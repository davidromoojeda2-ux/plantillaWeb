using Application.Categories;
using Application.DTOs;

namespace paginaWeb.Models;

/// <summary>Datos del navbar público: menú de categorías y grupos de WhatsApp activos.</summary>
public class NavbarViewModel
{
    public IReadOnlyList<MenuSection> MenuSections { get; set; } = [];
    public List<WhatsAppGroupDto> WhatsAppGroups { get; set; } = [];
    public bool HasSolarCalculator { get; set; }
}
