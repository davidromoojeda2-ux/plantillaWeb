using Application.Common;
using Application.Exceptions;
using Application.Interfaces;
using Domain.Entities;
using Microsoft.Extensions.Logging;

namespace Application.Security;

public interface IAuditTrail
{
    /// <summary>Registra una acción del actor actual.</summary>
    Task RecordAsync(AuditAction action, string? targetId, string? summary, CancellationToken ct = default);

    /// <summary>Igual, con el actor explícito: al iniciar sesión todavía no hay actor.</summary>
    Task RecordAsync(Actor actor, AuditAction action, string? targetId, string? summary, CancellationToken ct = default);
}

internal sealed class AuditTrail(
    IAuditRepository repository, ICurrentActor currentActor, TimeProvider clock, ILogger<AuditTrail> logger) : IAuditTrail
{
    public async Task RecordAsync(AuditAction action, string? targetId, string? summary, CancellationToken ct = default) =>
        await RecordAsync(await currentActor.GetAsync(ct), action, targetId, summary, ct);

    public async Task RecordAsync(Actor actor, AuditAction action, string? targetId, string? summary, CancellationToken ct = default)
    {
        try
        {
            // La acción ya está hecha: cancelar la petición no debe dejarla sin registrar.
            await repository.InsertAsync(
                AuditEntry.Create(actor.Id, actor.Name, action, targetId, summary, clock.GetUtcNow().UtcDateTime),
                CancellationToken.None);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "No se pudo registrar la acción {Action} sobre {TargetId}.", action, targetId);
        }
    }
}

/// <summary>Comprueba el permiso antes de llamar a los servicios anteriores a ADR-002.</summary>
public sealed class AccessGuard(ICurrentActor currentActor, IAuditTrail audit)
{
    public IAuditTrail Audit { get; } = audit;

    public async Task RequireAsync(Permission permission, CancellationToken ct = default)
    {
        if (!(await currentActor.GetAsync(ct)).Can(permission))
            throw new PermissionDeniedException();
    }
}

internal sealed class AuthorizationCommandDecorator<TCommand, TResponse>(
    ICommandHandler<TCommand, TResponse> inner, ICurrentActor currentActor, Permission permission)
    : ICommandHandler<TCommand, TResponse>
    where TCommand : ICommand<TResponse>
{
    public async Task<Result<TResponse>> HandleAsync(TCommand command, CancellationToken ct = default) =>
        (await currentActor.GetAsync(ct)).Can(permission) ? await inner.HandleAsync(command, ct) : Error.Forbidden();
}

internal sealed class AuthorizationQueryDecorator<TQuery, TResponse>(
    IQueryHandler<TQuery, TResponse> inner, ICurrentActor currentActor, Permission permission)
    : IQueryHandler<TQuery, TResponse>
    where TQuery : IQuery<TResponse>
{
    public async Task<Result<TResponse>> HandleAsync(TQuery query, CancellationToken ct = default) =>
        (await currentActor.GetAsync(ct)).Can(permission) ? await inner.HandleAsync(query, ct) : Error.Forbidden();
}
