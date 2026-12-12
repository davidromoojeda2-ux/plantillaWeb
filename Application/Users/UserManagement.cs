using Application.Common;
using Application.Interfaces;
using Application.Security;
using Domain.Entities;

namespace Application.Users;

public sealed record AdminUserDto(
    string Id,
    string Username,
    string DisplayName,
    string Email,
    AdminRole Role,
    bool IsActive,
    bool MustChangePassword,
    DateTime? LastLoginAt);

/// <summary>Contraseña temporal recién creada. No se puede volver a obtener.</summary>
public sealed record TemporaryPassword(string Username, string Password);

[RequiresPermission(Permission.UsersManage)]
public sealed record GetAdminUsersQuery : IQuery<IReadOnlyList<AdminUserDto>>;

[RequiresPermission(Permission.UsersManage)]
public sealed record CreateAdminUserCommand(string? Username, string? DisplayName, string? Email, AdminRole Role)
    : ICommand<TemporaryPassword>;

[RequiresPermission(Permission.UsersManage)]
public sealed record UpdateAdminUserCommand(string Id, string? DisplayName, string? Email, AdminRole Role) : ICommand<Unit>;

[RequiresPermission(Permission.UsersManage)]
public sealed record SetAdminUserActiveCommand(string Id, bool Active) : ICommand<Unit>;

[RequiresPermission(Permission.UsersManage)]
public sealed record ResetAdminUserPasswordCommand(string Id) : ICommand<TemporaryPassword>;

[NoPermissionRequired("Cada persona cambia su propia contraseña, también cuando la tiene pendiente y la sesión no da permisos.")]
public sealed record ChangeOwnPasswordCommand(string? CurrentPassword, string? NewPassword) : ICommand<AdminSession>;

internal sealed class GetAdminUsersHandler(IAdminUserRepository users)
    : IQueryHandler<GetAdminUsersQuery, IReadOnlyList<AdminUserDto>>
{
    public async Task<Result<IReadOnlyList<AdminUserDto>>> HandleAsync(GetAdminUsersQuery query, CancellationToken ct = default) =>
        (await users.GetAllAsync(ct))
            .OrderByDescending(u => u.IsActive).ThenBy(u => u.Username, StringComparer.Ordinal)
            .Select(u => new AdminUserDto(
                u.Id, u.Username, u.DisplayName, u.Email, u.Role, u.IsActive, u.MustChangePassword, u.LastLoginAt))
            .ToList();
}

/// <summary>Reglas que necesitan ver todas las cuentas. Son pocas, así que se cargan enteras.</summary>
internal static class UserRules
{
    public static Error? CheckUnique(IEnumerable<AdminUser> all, AdminUser user)
    {
        var others = all.Where(u => u.Id != user.Id).ToList();
        if (others.Any(u => string.Equals(u.Username, user.Username, StringComparison.OrdinalIgnoreCase)))
            return Error.Conflict("Ya hay una cuenta con ese usuario.", nameof(AdminUser.Username));
        if (others.Any(u => string.Equals(u.Email, user.Email, StringComparison.OrdinalIgnoreCase)))
            return Error.Conflict("Ya hay una cuenta con ese correo.", nameof(AdminUser.Email));
        return null;
    }

    /// <summary>Impide que alguien se quite el acceso y que desaparezca el último administrador.</summary>
    public static Error? CheckLosesAdmin(IEnumerable<AdminUser> all, AdminUser user, Actor actor)
    {
        if (user.Id == actor.Id)
            return Error.Validation("No puedes cambiar tu propio rol ni desactivarte. Pídeselo a otro administrador.");
        if (user is { Role: AdminRole.Administrador, IsActive: true }
            && !all.Any(u => u.Id != user.Id && u is { Role: AdminRole.Administrador, IsActive: true }))
            return Error.Validation("Es el único administrador activo: nombra antes a otro.");
        return null;
    }
}

internal sealed class CreateAdminUserHandler(
    IAdminUserRepository users, IPasswordHasher hasher, IAuditTrail audit, TimeProvider clock)
    : ICommandHandler<CreateAdminUserCommand, TemporaryPassword>
{
    public async Task<Result<TemporaryPassword>> HandleAsync(CreateAdminUserCommand command, CancellationToken ct = default)
    {
        var password = PasswordRules.GenerateTemporary();
        var user = AdminUser.Create(command.Username, command.Email, command.DisplayName, command.Role,
            hasher.Hash(password), clock.GetUtcNow().UtcDateTime);
        if (UserRules.CheckUnique(await users.GetAllAsync(ct), user) is { } error)
            return error;

        await users.InsertAsync(user);
        await audit.RecordAsync(AuditAction.UserCreated, user.Id, $"{user.Username} ({user.Role})", ct);
        return new TemporaryPassword(user.Username, password);
    }
}

internal sealed class UpdateAdminUserHandler(IAdminUserRepository users, ICurrentActor currentActor, IAuditTrail audit)
    : ICommandHandler<UpdateAdminUserCommand, Unit>
{
    public async Task<Result<Unit>> HandleAsync(UpdateAdminUserCommand command, CancellationToken ct = default)
    {
        var all = await users.GetAllAsync(ct);
        var user = all.FirstOrDefault(u => u.Id == command.Id);
        if (user is null)
            return Error.NotFound("La cuenta no existe.");

        if (command.Role != user.Role
            && UserRules.CheckLosesAdmin(all, user, await currentActor.GetAsync(ct)) is { } roleError)
            return roleError;

        user.CambiarDatos(command.DisplayName, command.Email);
        user.CambiarRol(command.Role);
        if (UserRules.CheckUnique(all, user) is { } error)
            return error;

        await users.UpdateAsync(user, ct);
        await audit.RecordAsync(AuditAction.UserUpdated, user.Id, $"{user.Username} ({user.Role})", ct);
        return Unit.Value;
    }
}

internal sealed class SetAdminUserActiveHandler(IAdminUserRepository users, ICurrentActor currentActor, IAuditTrail audit)
    : ICommandHandler<SetAdminUserActiveCommand, Unit>
{
    public async Task<Result<Unit>> HandleAsync(SetAdminUserActiveCommand command, CancellationToken ct = default)
    {
        var all = await users.GetAllAsync(ct);
        var user = all.FirstOrDefault(u => u.Id == command.Id);
        if (user is null)
            return Error.NotFound("La cuenta no existe.");
        if (user.IsActive == command.Active)
            return Unit.Value;
        if (!command.Active && UserRules.CheckLosesAdmin(all, user, await currentActor.GetAsync(ct)) is { } error)
            return error;

        user.CambiarEstado(command.Active);
        await users.UpdateAsync(user, ct);
        await audit.RecordAsync(
            command.Active ? AuditAction.UserActivated : AuditAction.UserDeactivated, user.Id, user.Username, ct);
        return Unit.Value;
    }
}

internal sealed class ResetAdminUserPasswordHandler(
    IAdminUserRepository users, IPasswordHasher hasher, ICurrentActor currentActor, IAuditTrail audit)
    : ICommandHandler<ResetAdminUserPasswordCommand, TemporaryPassword>
{
    public async Task<Result<TemporaryPassword>> HandleAsync(ResetAdminUserPasswordCommand command, CancellationToken ct = default)
    {
        var user = await users.GetByIdAsync(command.Id);
        if (user is null)
            return Error.NotFound("La cuenta no existe.");
        if (user.Id == (await currentActor.GetAsync(ct)).Id)
            return Error.Validation("Cambia tu contraseña en «Mi cuenta».");

        var password = PasswordRules.GenerateTemporary();
        user.CambiarContrasena(hasher.Hash(password), temporal: true);
        await users.UpdateAsync(user, ct);
        await audit.RecordAsync(AuditAction.UserPasswordReset, user.Id, user.Username, ct);
        return new TemporaryPassword(user.Username, password);
    }
}

internal sealed class ChangeOwnPasswordHandler(
    IAdminUserRepository users, IPasswordHasher hasher, PasswordCheck passwords, ICurrentActor currentActor, IAuditTrail audit)
    : ICommandHandler<ChangeOwnPasswordCommand, AdminSession>
{
    public async Task<Result<AdminSession>> HandleAsync(ChangeOwnPasswordCommand command, CancellationToken ct = default)
    {
        var actor = await currentActor.GetAsync(ct);
        var user = actor is { Kind: ActorKind.User, Id: { } id } ? await users.GetByIdAsync(id) : null;
        if (user is not { IsActive: true })
            return Error.Forbidden();

        if (!await passwords.IsValidAsync(user, command.CurrentPassword, ct))
            return Error.Validation("La contraseña actual no es correcta. Tras varios intentos fallidos, la cuenta se bloquea 15 minutos.",
                nameof(command.CurrentPassword));
        if (PasswordRules.Check(command.NewPassword, user.Username) is { } reason)
            return Error.Validation(reason, nameof(command.NewPassword));
        if (command.NewPassword == command.CurrentPassword)
            return Error.Validation("Elige una contraseña distinta de la actual.", nameof(command.NewPassword));

        user.CambiarContrasena(hasher.Hash(command.NewPassword!), temporal: false);
        await users.UpdateAsync(user, ct);
        await audit.RecordAsync(AuditAction.PasswordChanged, user.Id, user.Username, ct);
        return AdminSession.From(user);
    }
}
