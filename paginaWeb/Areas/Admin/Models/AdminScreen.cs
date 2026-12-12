using Application.Security;

namespace paginaWeb.Areas.Admin.Models;

/// <summary>
/// Pantalla del panel hecha entera en Blazor: el componente y, si la tiene, su acción de la cabecera.
/// <paramref name="Live"/> es <c>false</c> en los formularios: <c>admin-live-fallback.js</c> recarga las pantallas en vivo
/// si el circuito cae, y un formulario con lo escrito sin guardar no puede recargarse.
/// </summary>
public sealed record AdminScreen(
    Type Component, Dictionary<string, object?> Parameters, ScreenAction? Action, bool Live = true);

/// <summary>Enlace de la cabecera, visible solo con su permiso.</summary>
public sealed record ScreenAction(string Label, string Url, Permission Required, string Icon = "plus");
