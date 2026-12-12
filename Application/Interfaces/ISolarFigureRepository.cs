using Domain.Solar;

namespace Application.Interfaces;

/// <summary>Versiones y propuestas de las cifras de la calculadora (ADR-013).</summary>
public interface ISolarFigureRepository
{
    /// <returns><c>null</c> si nadie ha aprobado nada: valen las cifras del archivo.</returns>
    Task<SolarFigureVersion?> GetLatestVersionAsync(CancellationToken ct = default);

    /// <summary>Las versiones más recientes, de la más nueva a la más antigua.</summary>
    Task<List<SolarFigureVersion>> GetVersionsAsync(int limit, CancellationToken ct = default);

    /// <summary>Guarda la versión. <c>false</c> si su número ya está ocupado: otra persona se adelantó.</summary>
    Task<bool> TryAppendVersionAsync(SolarFigureVersion version, CancellationToken ct = default);

    Task<SolarFigureProposal?> GetProposalAsync(string id, CancellationToken ct = default);

    /// <summary>Propuestas pendientes, de la más antigua a la más nueva.</summary>
    Task<List<SolarFigureProposal>> GetPendingProposalsAsync(CancellationToken ct = default);

    /// <summary>Propuestas resueltas, de la más reciente a la más antigua.</summary>
    Task<List<SolarFigureProposal>> GetDecidedProposalsAsync(int limit, CancellationToken ct = default);

    Task AddProposalAsync(SolarFigureProposal proposal, CancellationToken ct = default);

    Task UpdateProposalAsync(SolarFigureProposal proposal, CancellationToken ct = default);
}
