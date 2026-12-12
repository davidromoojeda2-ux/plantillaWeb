using Domain.Entities;

namespace Application.Security;

public enum ActorKind
{
    Anonymous,
    User,
    Agent,
    System
}

/// <summary>Quién ejecuta un caso de uso.</summary>
public sealed record Actor(ActorKind Kind, string? Id, string Name, IReadOnlySet<Permission> Permissions)
{
    private static readonly IReadOnlySet<Permission> None = new HashSet<Permission>();

    public static readonly Actor Anonymous = new(ActorKind.Anonymous, null, "Sin identificar", None);

    public static readonly Actor System = new(ActorKind.System, null, "Sistema", RolePermissions.All);

    public static Actor User(string id, string name, AdminRole role) =>
        new(ActorKind.User, id, name, RolePermissions.For(role));

    public static Actor Agent(string id, string name, IEnumerable<string> scopes) =>
        new(ActorKind.Agent, id, name, RolePermissions.ForScopes(scopes));

    public bool Can(Permission permission) => Permissions.Contains(permission);
}

/// <summary>Actor de la operación en curso. La web lo resuelve de la sesión o de la clave de API.</summary>
public interface ICurrentActor
{
    ValueTask<Actor> GetAsync(CancellationToken ct = default);
}

/// <summary>
/// Marca el ámbito de servicios como trabajo del sistema. Solo lo activan los trabajos en segundo plano:
/// sin esta marca ni una sesión, el actor es anónimo y se deniega.
/// </summary>
public sealed class SystemExecution
{
    public bool IsActive { get; private set; }

    public void Enter() => IsActive = true;
}

/// <summary>Actor de los procesos sin peticiones (worker y pruebas).</summary>
internal sealed class BackgroundActor(SystemExecution system) : ICurrentActor
{
    public ValueTask<Actor> GetAsync(CancellationToken ct = default) =>
        ValueTask.FromResult(system.IsActive ? Actor.System : Actor.Anonymous);
}
