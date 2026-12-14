using Domain.Common;
using Domain.Exceptions;

namespace Domain.Entities;

/// <summary>Rol de una cuenta del panel. Qué puede hacer cada uno lo define la capa de aplicación.</summary>
public enum AdminRole
{
    Administrador,
    Editor,
    Autor,
    Revisor
}

/// <summary>Cuenta del panel /admin. La contraseña solo se guarda como hash BCrypt.</summary>
public class AdminUser
{
    public const int MaxDisplayNameLength = 80;

    public string Id { get; private set; } = EntityId.New();

    public string Username { get; private set; } = string.Empty;

    public string Email { get; private set; } = string.Empty;

    public string PasswordHash { get; private set; } = string.Empty;

    public string DisplayName { get; private set; } = string.Empty;

    /// <summary>Sin rol guardado se aplica el de menos alcance; la migración de arranque pone el suyo a las cuentas antiguas.</summary>
    public AdminRole Role { get; private set; } = AdminRole.Revisor;

    public bool IsActive { get; private set; } = true;

    /// <summary>La contraseña es temporal: hay que cambiarla antes de usar el panel.</summary>
    public bool MustChangePassword { get; private set; }

    /// <summary>Cambia con la contraseña, el rol, el estado o al salir, y eso cierra las sesiones abiertas.</summary>
    public string SecurityStamp { get; private set; } = string.Empty;

    /// <summary>Fallos seguidos. Los incrementa el repositorio de forma atómica.</summary>
    public int FailedLogins { get; private set; }

    public DateTime? LockedUntil { get; private set; }

    public DateTime CreatedAt { get; private set; } = DateTime.UtcNow;

    public DateTime? LastLoginAt { get; private set; }

    /// <summary>Crea una cuenta con contraseña temporal.</summary>
    public static AdminUser Create(
        string? username, string? email, string? displayName, AdminRole role, string passwordHash, DateTime now)
    {
        var name = username?.Trim().ToLowerInvariant() ?? string.Empty;
        if (name.Length is < 3 or > 20 || !name.All(char.IsAsciiLetterOrDigit))
            throw new DomainValidationException("El usuario debe tener de 3 a 20 letras o números, sin tildes ni espacios.", nameof(Username));

        var user = new AdminUser { Username = name, CreatedAt = now };
        user.CambiarDatos(displayName, email);
        user.CambiarRol(role);
        user.CambiarContrasena(passwordHash, temporal: true);
        return user;
    }

    public void CambiarDatos(string? displayName, string? email)
    {
        var name = displayName?.Trim() ?? string.Empty;
        if (name.Length is 0 or > MaxDisplayNameLength)
            throw new DomainValidationException($"Escribe un nombre de hasta {MaxDisplayNameLength} caracteres.", nameof(DisplayName));

        var address = email?.Trim().ToLowerInvariant() ?? string.Empty;
        var at = address.IndexOf('@');
        if (at <= 0 || at == address.Length - 1 || address.Length > 254 || address.Any(char.IsWhiteSpace))
            throw new DomainValidationException("El correo no es válido.", nameof(Email));

        DisplayName = name;
        Email = address;
    }

    public void CambiarRol(AdminRole role)
    {
        if (!Enum.IsDefined(role))
            throw new DomainValidationException("El rol no existe.", nameof(Role));
        if (Role == role && SecurityStamp.Length > 0) return;

        Role = role;
        CerrarSesiones();
    }

    public void CambiarEstado(bool active)
    {
        if (IsActive == active) return;

        IsActive = active;
        CerrarSesiones();
    }

    public void CambiarContrasena(string passwordHash, bool temporal)
    {
        PasswordHash = passwordHash;
        MustChangePassword = temporal;
        FailedLogins = 0;
        LockedUntil = null;
        CerrarSesiones();
    }

    public bool IsLocked(DateTime now) => LockedUntil > now;

    /// <summary>Invalida todas las sesiones abiertas de la cuenta, también cualquier copia de su cookie.</summary>
    public void CerrarSesiones() => SecurityStamp = Guid.NewGuid().ToString("N");
}
