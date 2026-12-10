using Application.Security;
using Microsoft.AspNetCore.Authorization;

namespace paginaWeb.Security;

/// <summary>
/// Exige un permiso para abrir una pantalla o enviar una petición. Evita mostrar pantallas inútiles: quien
/// protege los datos es la capa de aplicación.
/// </summary>
public sealed class HasPermissionAttribute(Permission permission) : AuthorizeAttribute(PolicyFor(permission))
{
    internal static string PolicyFor(Permission permission) => $"permiso:{permission}";
}
