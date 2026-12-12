using Application.Interfaces;
using Domain.Solar;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace Application.Solar;

/// <summary>Cifras vigentes: la versión y el conjunto que sale de superponerla al archivo.</summary>
public sealed record SolarFiguresSnapshot(SolarFigureVersion Version, SolarParameterSet Parameters);

/// <summary>Cifras vigentes de la calculadora. Responden siempre, también sin base de datos (ADR-013).</summary>
public interface ISolarFiguresReader
{
    ValueTask<SolarFiguresSnapshot> GetCurrentAsync(CancellationToken ct = default);

    /// <summary>Aplica al momento lo que se acaba de aprobar o firmar en este proceso.</summary>
    void Use(SolarFiguresSnapshot snapshot);
}

/// <summary>
/// Guarda las cifras vigentes en memoria, como la publicidad. Si la lectura falla, sigue con las últimas
/// conocidas; al arrancar, con las del archivo. Cada versión se valida una sola vez.
/// </summary>
internal sealed class SolarFiguresReader(
    ISolarParametersFile file, IServiceScopeFactory scopes, TimeProvider clock, ILogger<SolarFiguresReader> logger)
    : ISolarFiguresReader, ISolarParametersSource
{
    internal static readonly TimeSpan Lifetime = TimeSpan.FromSeconds(30);
    private static readonly TimeSpan RetryAfterFailure = TimeSpan.FromSeconds(5);
    private static readonly TimeSpan ReadTimeout = TimeSpan.FromSeconds(3);

    private readonly SemaphoreSlim _loading = new(1, 1);
    private readonly Lock _sync = new();
    private SolarFiguresSnapshot? _current;
    private DateTimeOffset _validUntil = DateTimeOffset.MinValue;

    public async ValueTask<SolarParameterSet> GetAsync(CancellationToken ct = default) =>
        (await GetCurrentAsync(ct)).Parameters;

    public async ValueTask<SolarFiguresSnapshot> GetCurrentAsync(CancellationToken ct = default)
    {
        if (Cached() is { } fresh) return fresh;

        await _loading.WaitAsync(ct);
        try
        {
            if (Cached() is { } loaded) return loaded;

            using var timeout = new CancellationTokenSource(ReadTimeout);
            await using var scope = scopes.CreateAsyncScope();
            var latest = await scope.ServiceProvider.GetRequiredService<ISolarFigureRepository>().GetLatestVersionAsync(timeout.Token);
            return Keep(latest ?? file.Initial, Lifetime);
        }
        catch (Exception ex) when (!ct.IsCancellationRequested)
        {
            logger.LogError(ex, "No se pudieron leer las cifras de la calculadora; se usan las últimas conocidas.");
            return Keep(null, RetryAfterFailure);
        }
        finally
        {
            _loading.Release();
        }
    }

    public void Use(SolarFiguresSnapshot snapshot)
    {
        lock (_sync)
        {
            if (_current is null || snapshot.Version.Number > _current.Version.Number) _current = snapshot;
            _validUntil = clock.GetUtcNow() + Lifetime;
        }
    }

    private SolarFiguresSnapshot? Cached()
    {
        lock (_sync) return clock.GetUtcNow() < _validUntil ? _current : null;
    }

    /// <summary>
    /// Una lectura que empezó antes de una aprobación no puede devolver las cifras anteriores. Una versión que
    /// ya no encaja con el archivo (por ejemplo, tras cambiar un rango) no se usa: se sigue con la anterior.
    /// </summary>
    private SolarFiguresSnapshot Keep(SolarFigureVersion? version, TimeSpan lifetime)
    {
        SolarFiguresSnapshot? composed = null;
        if (version is not null && (_current is null || version.Number > _current.Version.Number))
        {
            try
            {
                composed = new SolarFiguresSnapshot(version, file.Compose(version));
            }
            catch (InvalidDataException ex)
            {
                logger.LogError(ex, "La versión {Number} de las cifras no encaja con el archivo; se sigue con la anterior.", version.Number);
            }
        }

        lock (_sync)
        {
            if (composed is not null && (_current is null || composed.Version.Number > _current.Version.Number))
                _current = composed;
            _current ??= new SolarFiguresSnapshot(file.Initial, file.Compose(file.Initial));
            _validUntil = clock.GetUtcNow() + lifetime;
            return _current;
        }
    }
}
