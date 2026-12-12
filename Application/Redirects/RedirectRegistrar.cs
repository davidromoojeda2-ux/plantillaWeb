using Application.Interfaces;
using Application.Security;
using Domain.Entities;
using Domain.Exceptions;
using Microsoft.Extensions.Logging;

namespace Application.Redirects;

public interface IRedirectRegistrar
{
    /// <summary>
    /// Conserva la dirección anterior de un contenido que cambia de slug. Se llama antes de guardar el
    /// contenido: si el guardado falla, la redirección no hace nada porque el contenido tiene prioridad.
    /// </summary>
    Task SlugChangedAsync(string fromPath, string toPath, CancellationToken ct = default);
}

internal sealed class RedirectRegistrar(
    IRedirectRepository redirects, IAuditTrail audit, TimeProvider clock, ILogger<RedirectRegistrar> logger) : IRedirectRegistrar
{
    public async Task SlugChangedAsync(string fromPath, string toPath, CancellationToken ct = default)
    {
        if (string.Equals(Redirect.Normalize(fromPath), Redirect.Normalize(toPath), StringComparison.Ordinal))
            return;

        Redirect redirect;
        try
        {
            redirect = Redirect.Create(fromPath, toPath, automatic: true, clock.GetUtcNow().UtcDateTime);
        }
        catch (DomainValidationException ex)
        {
            // Un slug antiguo con caracteres raros no debe impedir guardar el contenido.
            logger.LogWarning("No se crea la redirección al cambiar el slug: {Reason}", ex.Message);
            return;
        }

        await redirects.SaveFlattenedAsync(redirect, ct);
        await audit.RecordAsync(AuditAction.RedirectCreated, redirect.Id, $"{redirect.FromPath} → {redirect.ToPath}", ct);
    }
}
