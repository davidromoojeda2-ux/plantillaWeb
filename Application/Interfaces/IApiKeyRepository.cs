using Domain.Entities;

namespace Application.Interfaces;

/// <summary>Claves de API y registro de sus llamadas (ADR-008).</summary>
public interface IApiKeyRepository
{
    Task InsertAsync(ApiKey key, CancellationToken ct = default);
    Task<ApiKey?> GetByIdAsync(string id, CancellationToken ct = default);
    Task<ApiKey?> GetByHashAsync(string hash, CancellationToken ct = default);
    Task<List<ApiKey>> GetAllAsync(CancellationToken ct = default);

    /// <summary>Guarda solo la fecha de revocación, para no pisar el último uso.</summary>
    Task SaveRevocationAsync(ApiKey key, CancellationToken ct = default);
    Task TouchLastUsedAsync(string id, DateTime now, CancellationToken ct = default);

    Task InsertCallAsync(ApiKeyCall call, CancellationToken ct = default);
    Task<List<ApiKeyCall>> GetRecentCallsAsync(int take, CancellationToken ct = default);
}
