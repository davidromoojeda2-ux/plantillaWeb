using Application.Interfaces;
using Domain.Entities;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace Application.Advertising;

/// <summary>Publicidad vigente para el sitio público. Responde siempre, también sin base de datos.</summary>
public interface IAdvertisingReader
{
    ValueTask<AdvertisingVersion> GetCurrentAsync(CancellationToken ct = default);

    /// <summary>Aplica al momento lo que se acaba de guardar en este proceso.</summary>
    void Use(AdvertisingVersion version);
}

/// <summary>Guarda la versión vigente en memoria. Si la lectura falla, sigue con la última conocida.</summary>
internal sealed class AdvertisingReader(
    IServiceScopeFactory scopes, TimeProvider clock, ILogger<AdvertisingReader> logger) : IAdvertisingReader
{
    internal static readonly TimeSpan Lifetime = TimeSpan.FromSeconds(30);
    private static readonly TimeSpan RetryAfterFailure = TimeSpan.FromSeconds(5);
    private static readonly TimeSpan ReadTimeout = TimeSpan.FromSeconds(3);

    private readonly SemaphoreSlim _loading = new(1, 1);
    private readonly Lock _sync = new();
    private AdvertisingVersion _current = AdvertisingVersion.Initial;
    private DateTimeOffset _validUntil = DateTimeOffset.MinValue;

    public async ValueTask<AdvertisingVersion> GetCurrentAsync(CancellationToken ct = default)
    {
        if (Cached() is { } fresh) return fresh;

        await _loading.WaitAsync(ct);
        try
        {
            if (Cached() is { } loaded) return loaded;

            using var timeout = new CancellationTokenSource(ReadTimeout);
            await using var scope = scopes.CreateAsyncScope();
            var latest = await scope.ServiceProvider.GetRequiredService<IAdvertisingRepository>().GetLatestAsync(timeout.Token);
            return Keep(latest, Lifetime);
        }
        catch (Exception ex) when (!ct.IsCancellationRequested)
        {
            logger.LogError(ex, "No se pudo leer la configuración de publicidad; se usa la última conocida.");
            return Keep(null, RetryAfterFailure);
        }
        finally
        {
            _loading.Release();
        }
    }

    public void Use(AdvertisingVersion version) => Keep(version, Lifetime);

    private AdvertisingVersion? Cached()
    {
        lock (_sync) return clock.GetUtcNow() < _validUntil ? _current : null;
    }

    /// <summary>Una lectura que empezó antes de un guardado no puede devolver el valor anterior.</summary>
    private AdvertisingVersion Keep(AdvertisingVersion? version, TimeSpan lifetime)
    {
        lock (_sync)
        {
            if (version?.Number > _current.Number) _current = version;
            _validUntil = clock.GetUtcNow() + lifetime;
            return _current;
        }
    }
}
