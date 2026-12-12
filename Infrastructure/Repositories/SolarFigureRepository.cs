using Application.Interfaces;
using Domain.Solar;
using Infrastructure.Persistence;
using MongoDB.Driver;

namespace Infrastructure.Repositories;

/// <summary>Versiones y propuestas de las cifras de la calculadora (ADR-013). Las versiones no se borran nunca.</summary>
public sealed class SolarFigureRepository(MongoDbContext context) : ISolarFigureRepository
{
    public async Task<SolarFigureVersion?> GetLatestVersionAsync(CancellationToken ct = default) =>
        await context.SolarFigures.Find(_ => true).SortByDescending(v => v.Number).FirstOrDefaultAsync(ct);

    public Task<List<SolarFigureVersion>> GetVersionsAsync(int limit, CancellationToken ct = default) =>
        context.SolarFigures.Find(_ => true).SortByDescending(v => v.Number).Limit(limit).ToListAsync(ct);

    public async Task<bool> TryAppendVersionAsync(SolarFigureVersion version, CancellationToken ct = default)
    {
        try
        {
            await context.SolarFigures.InsertOneAsync(version, cancellationToken: ct);
            return true;
        }
        catch (MongoWriteException ex) when (ex.WriteError.Category == ServerErrorCategory.DuplicateKey)
        {
            return false;
        }
    }

    public async Task<SolarFigureProposal?> GetProposalAsync(string id, CancellationToken ct = default) =>
        MongoDB.Bson.ObjectId.TryParse(id, out _)
            ? await context.SolarFigureProposals.Find(p => p.Id == id).FirstOrDefaultAsync(ct)
            : null;

    public Task<List<SolarFigureProposal>> GetPendingProposalsAsync(CancellationToken ct = default) =>
        context.SolarFigureProposals.Find(p => p.Status == SolarProposalStatus.Pending).SortBy(p => p.CreatedAt).ToListAsync(ct);

    public Task<List<SolarFigureProposal>> GetDecidedProposalsAsync(int limit, CancellationToken ct = default) =>
        context.SolarFigureProposals.Find(p => p.Status != SolarProposalStatus.Pending)
            .SortByDescending(p => p.DecidedAt).Limit(limit).ToListAsync(ct);

    public Task AddProposalAsync(SolarFigureProposal proposal, CancellationToken ct = default) =>
        context.SolarFigureProposals.InsertOneAsync(proposal, cancellationToken: ct);

    public Task UpdateProposalAsync(SolarFigureProposal proposal, CancellationToken ct = default) =>
        context.SolarFigureProposals.ReplaceOneAsync(p => p.Id == proposal.Id, proposal, cancellationToken: ct);
}
