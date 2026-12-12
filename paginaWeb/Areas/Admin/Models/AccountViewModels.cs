using System.ComponentModel.DataAnnotations;

namespace paginaWeb.Areas.Admin.Models;

public sealed class LoginViewModel
{
    [Required(ErrorMessage = "Escribe tu usuario.")]
    [StringLength(100)]
    public string Username { get; set; } = string.Empty;

    [Required(ErrorMessage = "Escribe tu contraseña.")]
    [StringLength(200)]
    public string Password { get; set; } = string.Empty;

    public bool RememberMe { get; set; }
}

public sealed class ChangePasswordViewModel
{
    [Required(ErrorMessage = "Escribe tu contraseña actual.")]
    [StringLength(200)]
    public string CurrentPassword { get; set; } = string.Empty;

    [Required(ErrorMessage = "Escribe la contraseña nueva.")]
    [StringLength(200)]
    public string NewPassword { get; set; } = string.Empty;

    [Required(ErrorMessage = "Repite la contraseña nueva.")]
    [Compare(nameof(NewPassword), ErrorMessage = "Las dos contraseñas nuevas no coinciden.")]
    public string RepeatPassword { get; set; } = string.Empty;
}
