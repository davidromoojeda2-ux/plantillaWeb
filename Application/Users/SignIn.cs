using Application.Common;
using Application.Interfaces;
using Application.Security;
using Domain.Entities;

namespace Application.Users;

/// <summary>Datos de la sesión del panel. <see cref="SecurityStamp"/> la invalida cuando cambia la cuenta.</summary>
public sealed record AdminSession(
    string UserId, string Username, string DisplayName, AdminRole Role, string SecurityStamp, bool MustChangePassword)
{
    internal static AdminSession From(AdminUser user) =>
        new(user.Id, user.Username, user.DisplayName, user.Role, user.SecurityStamp, user.MustChangePassword);

    /// <summary>Con la contraseña pendiente de cambiar, la sesión no tiene permisos.</summary>
    public Actor ToActor() => MustChangePassword
        ? new Actor(ActorKind.User, UserId, Username, new HashSet<Permission>())
        : Actor.User(UserId, Username, Role);
}

[NoPermissionRequired("Es el propio acceso al panel.")]
public sealed record SignInCommand(string? Username, string? Password) : ICommand<AdminSession>;

/// <summary>
/// Cierra la sesión renovando el sello de la cuenta: ninguna copia de la cookie sigue valiendo y se cierran
/// también las demás sesiones abiertas de esa persona.
/// </summary>
[NoPermissionRequired("Cada persona cierra su propia sesión, también cuando tiene la contraseña pendiente y la sesión no da permisos.")]
public sealed record SignOutCommand : ICommand<Unit>;

/// <summary>Comprueba que una sesión abierta sigue siendo válida.</summary>
public sealed record GetAdminSessionQuery(string? UserId, string? SecurityStamp) : IQuery<AdminSession>;

/// <summary>Comprobación de contraseña con bloqueo temporal, común al acceso y al cambio de contraseña.</summary>
internal sealed class PasswordCheck(IAdminUserRepository users, IPasswordHasher hasher, IAuditTrail audit, TimeProvider clock)
{
    private const int MaxFailures = 5;
    private static readonly TimeSpan LockTime = TimeSpan.FromMinutes(15);

    public async Task<bool> IsValidAsync(AdminUser user, string? password, CancellationToken ct)
    {
        // El hash se calcula siempre: si no, el tiempo de respuesta delataría que la cuenta está bloqueada.
        var matches = hasher.Verify(password ?? string.Empty, user.PasswordHash);
        var now = clock.GetUtcNow().UtcDateTime;
        if (user.IsLocked(now)) return false;
        if (matches) return true;

        if (await users.IncrementFailedLoginsAsync(user.Id, ct) >= MaxFailures)
        {
            await users.LockAsync(user.Id, now + LockTime, ct);
            await audit.RecordAsync(new Actor(ActorKind.User, user.Id, user.Username, new HashSet<Permission>()),
                AuditAction.AccountLocked, user.Id, user.Username, ct);
        }

        return false;
    }
}

internal sealed class SignInHandler(
    IAdminUserRepository users, IPasswordHasher hasher, PasswordCheck passwords, IAuditTrail audit, TimeProvider clock)
    : ICommandHandler<SignInCommand, AdminSession>
{
    // El mismo mensaje en todos los casos: no se dice si la cuenta existe ni si está bloqueada.
    private static readonly Error Invalid = Error.Validation(
        "Usuario o contraseña incorrectos. Tras varios intentos fallidos, el acceso se bloquea 15 minutos.");

    // Hash de relleno para que un usuario inexistente tarde lo mismo.
    private static string? _placeholderHash;

    public async Task<Result<AdminSession>> HandleAsync(SignInCommand command, CancellationToken ct = default)
    {
        var username = command.Username?.Trim() ?? string.Empty;
        // Las cuentas nuevas se guardan en minúsculas; las antiguas pueden no estarlo.
        var user = await users.GetByUsernameAsync(username) ?? await users.GetByUsernameAsync(username.ToLowerInvariant());
        if (user is null)
        {
            _placeholderHash ??= hasher.Hash(Guid.NewGuid().ToString("N"));
            hasher.Verify(command.Password ?? string.Empty, _placeholderHash);
            return Invalid;
        }

        if (!await passwords.IsValidAsync(user, command.Password, ct))
            return Invalid;

        if (command.Password == PasswordRules.KnownInitialPassword && !user.MustChangePassword)
        {
            user.CambiarContrasena(user.PasswordHash, temporal: true);
            await users.UpdateAsync(user, ct);
        }

        await users.RegisterLoginAsync(user.Id, clock.GetUtcNow().UtcDateTime, ct);
        var session = AdminSession.From(user);
        await audit.RecordAsync(session.ToActor(), AuditAction.SignedIn, user.Id, user.Username, ct);
        return session;
    }
}

internal sealed class SignOutHandler(IAdminUserRepository users, ICurrentActor currentActor, IAuditTrail audit)
    : ICommandHandler<SignOutCommand, Unit>
{
    public async Task<Result<Unit>> HandleAsync(SignOutCommand command, CancellationToken ct = default)
    {
        var actor = await currentActor.GetAsync(ct);
        var user = actor is { Kind: ActorKind.User, Id: { } id } ? await users.GetByIdAsync(id) : null;
        if (user is not { IsActive: true })
            return Error.Forbidden();

        user.CerrarSesiones();
        await users.UpdateAsync(user, ct);
        await audit.RecordAsync(AuditAction.SignedOut, user.Id, user.Username, ct);
        return Unit.Value;
    }
}

internal sealed class GetAdminSessionHandler(IAdminUserRepository users) : IQueryHandler<GetAdminSessionQuery, AdminSession>
{
    private static readonly Error Expired = Error.Forbidden("La sesión ya no es válida.");

    public async Task<Result<AdminSession>> HandleAsync(GetAdminSessionQuery query, CancellationToken ct = default)
    {
        if (!Domain.Common.EntityId.IsValid(query.UserId) || string.IsNullOrEmpty(query.SecurityStamp))
            return Expired;

        var user = await users.GetByIdAsync(query.UserId!);
        return user is { IsActive: true } && user.SecurityStamp == query.SecurityStamp ? AdminSession.From(user) : Expired;
    }
}
