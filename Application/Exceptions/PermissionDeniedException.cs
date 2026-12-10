namespace Application.Exceptions;

/// <summary>El actor no tiene permiso. Los casos de uso la traducen a un error; la web, a un 403.</summary>
public sealed class PermissionDeniedException() : Exception(DefaultMessage)
{
    public const string DefaultMessage = "No tienes permiso para hacer esto.";
}
