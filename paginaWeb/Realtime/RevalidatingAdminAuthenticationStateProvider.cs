using Application.Common;
using Application.Users;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Components.Server;
using paginaWeb.Security;

namespace paginaWeb.Realtime;

/// <summary>
/// Revalida periódicamente la sesión en circuitos Blazor de larga duración, para dejar de mostrar datos a
/// una cuenta desactivada. Cada operación comprueba además la sesión por su cuenta.
/// </summary>
public sealed class RevalidatingAdminAuthenticationStateProvider(ILoggerFactory loggerFactory, IServiceScopeFactory scopeFactory)
    : RevalidatingServerAuthenticationStateProvider(loggerFactory)
{
    protected override TimeSpan RevalidationInterval => TimeSpan.FromMinutes(1);

    protected override async Task<bool> ValidateAuthenticationStateAsync(
        AuthenticationState authenticationState, CancellationToken cancellationToken)
    {
        await using var scope = scopeFactory.CreateAsyncScope();
        var getSession = scope.ServiceProvider.GetRequiredService<IQueryHandler<GetAdminSessionQuery, AdminSession>>();
        return (await getSession.HandleAsync(authenticationState.User.ToSessionQuery(), cancellationToken)).IsSuccess;
    }
}
