using Application.Security;

namespace paginaWeb.Areas.Admin.Models;

/// <summary>Pantalla del panel hecha entera en Blazor: el componente y, si la tiene, su acción de la cabecera.</summary>
public sealed record AdminScreen(Type Component, Dictionary<string, object?> Parameters, ScreenAction? Action);

/// <summary>Enlace de la cabecera, visible solo con su permiso.</summary>
public sealed record ScreenAction(string Label, string Url, Permission Required, string Icon = "plus");
