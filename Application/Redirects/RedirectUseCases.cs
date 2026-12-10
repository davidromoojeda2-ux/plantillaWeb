using Application.Common;
using Application.Interfaces;
using Application.Security;
using Domain.Entities;

namespace Application.Redirects;

public sealed record RedirectDto(
    string Id, string FromPath, string ToPath, bool Automatic, DateTime CreatedAt, long Hits, DateTime? LastHitAt);

[RequiresPermission(Permission.RedirectsManage)]
public sealed record GetRedirectsQuery : IQuery<IReadOnlyList<RedirectDto>>;

[RequiresPermission(Permission.RedirectsManage)]
public sealed record CreateRedirectCommand(string? From, string? To) : ICommand<RedirectDto>;

[RequiresPermission(Permission.RedirectsManage)]
public sealed record DeleteRedirectCommand(string Id) : ICommand<Unit>;

/// <summary>Destino de una dirección sin contenido, o <c>null</c>. Cuenta el uso.</summary>
[NoPermissionRequired("Lo usa el sitio público.")]
public sealed record FollowRedirectCommand(string? Path) : ICommand<string?>;

internal sealed class GetRedirectsHandler(IRedirectRepository redirects)
    : IQueryHandler<GetRedirectsQuery, IReadOnlyList<RedirectDto>>
{
    public async Task<Result<IReadOnlyList<RedirectDto>>> HandleAsync(GetRedirectsQuery query, CancellationToken ct = default) =>
        (await redirects.GetAllAsync(ct)).Select(CreateRedirectHandler.ToDto).ToList();
}

internal sealed class CreateRedirectHandler(IRedirectRepository redirects, IAuditTrail audit, TimeProvider clock)
    : ICommandHandler<CreateRedirectCommand, RedirectDto>
{
    public async Task<Result<RedirectDto>> HandleAsync(CreateRedirectCommand command, CancellationToken ct = default)
    {
        var now = clock.GetUtcNow().UtcDateTime;
        var redirect = Redirect.Create(command.From, command.To, automatic: false, now);

        if (await redirects.GetByFromAsync(redirect.FromPath, ct) is not null)
            return Error.Conflict("Esa dirección ya tiene una redirección. Bórrala antes de crear otra.", nameof(command.From));

        // Si el destino ya redirige, se enlaza con el final para no encadenar saltos.
        if (await redirects.GetByFromAsync(redirect.ToPath, ct) is { } next)
        {
            if (next.ToPath == redirect.FromPath)
                return Error.Conflict("El destino ya redirige a esta dirección: se formaría un bucle.", nameof(command.To));
            redirect = Redirect.Create(redirect.FromPath, next.ToPath, automatic: false, now);
        }

        await redirects.SaveFlattenedAsync(redirect, ct);
        await audit.RecordAsync(AuditAction.RedirectCreated, redirect.Id, $"{redirect.FromPath} → {redirect.ToPath}", ct);
        return ToDto(redirect);
    }

    internal static RedirectDto ToDto(Redirect r) =>
        new(r.Id, r.FromPath, r.ToPath, r.Automatic, r.CreatedAt, r.Hits, r.LastHitAt);
}

internal sealed class DeleteRedirectHandler(IRedirectRepository redirects, IAuditTrail audit)
    : ICommandHandler<DeleteRedirectCommand, Unit>
{
    public async Task<Result<Unit>> HandleAsync(DeleteRedirectCommand command, CancellationToken ct = default)
    {
        if (await redirects.DeleteAsync(command.Id, ct) is not { } deleted)
            return Error.NotFound("La redirección no existe.");

        await audit.RecordAsync(AuditAction.RedirectDeleted, deleted.Id, $"{deleted.FromPath} → {deleted.ToPath}", ct);
        return Unit.Value;
    }
}

internal sealed class FollowRedirectHandler(IRedirectRepository redirects, TimeProvider clock)
    : ICommandHandler<FollowRedirectCommand, string?>
{
    public async Task<Result<string?>> HandleAsync(FollowRedirectCommand command, CancellationToken ct = default)
    {
        var path = Redirect.Normalize(command.Path);
        if (path is null || await redirects.GetByFromAsync(path, ct) is not { } redirect)
            return Result<string?>.Success(null);

        await redirects.RegisterHitAsync(redirect.Id, clock.GetUtcNow().UtcDateTime, ct);
        return redirect.ToPath;
    }
}
