using System.Security.Claims;
using Application.Common;
using Application.Security;
using Application.Users;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Components.Server.Circuits;
using paginaWeb.Mcp;

namespace paginaWeb.Security;

/// <summary>Sabe si el ámbito de servicios pertenece a un circuito de Blazor.</summary>
public sealed class CircuitMarker : CircuitHandler
{
    public bool InCircuit { get; private set; }

    public override Task OnCircuitOpenedAsync(Circuit circuit, CancellationToken cancellationToken)
    {
        InCircuit = true;
        return Task.CompletedTask;
    }
}

/// <summary>Quién ejecuta la operación: el sistema, un agente con clave o la persona de la sesión.</summary>
public sealed class WebCurrentActor(
    SystemExecution system,
    CircuitMarker circuit,
    IHttpContextAccessor http,
    IServiceProvider services,
    IQueryHandler<GetAdminSessionQuery, AdminSession> getSession) : ICurrentActor
{
    public async ValueTask<Actor> GetAsync(CancellationToken ct = default)
    {
        if (system.IsActive) return Actor.System;

        // Un circuito dura horas: se comprueba la sesión en cada operación. Su HttpContext es el de la
        // conexión inicial y no sirve.
        if (circuit.InCircuit)
        {
            var state = await services.GetRequiredService<AuthenticationStateProvider>().GetAuthenticationStateAsync();
            var session = await getSession.HandleAsync(state.User.ToSessionQuery(), ct);
            return session.IsSuccess ? session.Value.ToActor() : Actor.Anonymous;
        }

        var user = http.HttpContext?.User;
        if (user?.Identity is { IsAuthenticated: true, AuthenticationType: ApiKeyAuthenticationHandler.SchemeName })
        {
            return Actor.Agent(
                user.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty,
                user.Identity.Name ?? string.Empty,
                user.FindAll(ApiKeyAuthenticationHandler.ScopeClaim).Select(c => c.Value));
        }

        // La cookie ya se comparó con la base al autenticar la petición.
        return user?.ToActor() ?? Actor.Anonymous;
    }
}
