using System.Security.Cryptography;
using System.Text;

namespace Application.Security;

/// <summary>Puerto del algoritmo de hash de contraseñas.</summary>
public interface IPasswordHasher
{
    string Hash(string password);
    bool Verify(string password, string hash);
}

public static class PasswordRules
{
    public const int MinLength = 12;

    /// <summary>BCrypt ignora lo que pasa de 72 bytes; más largo daría una seguridad falsa.</summary>
    public const int MaxBytes = 72;

    /// <summary>
    /// Contraseña del administrador que crean las bases de desarrollo nuevas, pública en el repositorio.
    /// Quien entra con ella debe cambiarla, también en una base antigua.
    /// </summary>
    public const string KnownInitialPassword = "Admin123!";

    /// <summary>Devuelve el motivo por el que la contraseña no sirve, o <c>null</c>.</summary>
    public static string? Check(string? password, string username)
    {
        if (password is null || password.Length < MinLength)
            return $"La contraseña debe tener al menos {MinLength} caracteres.";
        if (Encoding.UTF8.GetByteCount(password) > MaxBytes)
            return $"La contraseña es demasiado larga: el máximo es {MaxBytes} caracteres, menos si lleva tildes.";
        if (password.Contains(username, StringComparison.OrdinalIgnoreCase))
            return "La contraseña no puede contener tu usuario.";
        if (password.Distinct().Count() < 5)
            return "La contraseña repite demasiado los mismos caracteres.";
        return null;
    }

    /// <summary>Contraseña temporal de 16 caracteres, sin los que se confunden al copiarla a mano.</summary>
    internal static string GenerateTemporary() =>
        RandomNumberGenerator.GetString("abcdefghijkmnpqrstuvwxyzABCDEFGHJKLMNPQRSTUVWXYZ23456789", 16);
}
