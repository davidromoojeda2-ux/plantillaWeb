using Application.Security;
using Domain.Entities;

namespace CasosDeUso.Tests;

/// <summary>Actor fijo para probar los handlers sin la web.</summary>
internal sealed class FakeActor(Actor actor) : ICurrentActor
{
    public static readonly FakeActor System = new(Actor.System);

    public static FakeActor User(AdminRole role, string id = "b00000000000000000000001") => new(Actor.User(id, "ana", role));

    public ValueTask<Actor> GetAsync(CancellationToken ct = default) => ValueTask.FromResult(actor);
}
