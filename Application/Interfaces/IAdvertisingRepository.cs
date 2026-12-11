using Domain.Entities;

namespace Application.Interfaces;

public interface IAdvertisingRepository
{
    Task<AdvertisingVersion?> GetLatestAsync(CancellationToken ct = default);

    /// <summary>Todas las versiones conservadas, de la más nueva a la más antigua.</summary>
    Task<List<AdvertisingVersion>> GetAllAsync(CancellationToken ct = default);

    /// <summary>Guarda la versión y borra las que pasan del límite. <c>false</c> si su número ya está ocupado.</summary>
    Task<bool> TryAppendAsync(AdvertisingVersion version, CancellationToken ct = default);
}
