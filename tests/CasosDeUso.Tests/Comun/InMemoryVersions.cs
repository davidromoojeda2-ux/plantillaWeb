using Application.History;
using Application.Interfaces;
using Application.Security;
using Domain.Entities;
using Microsoft.Extensions.Logging.Abstractions;

namespace CasosDeUso.Tests;

/// <summary>Versiones en memoria, con la misma numeración que el repositorio real.</summary>
internal sealed class InMemoryVersions : IContentVersionRepository
{
    private readonly List<ContentVersion> _items = [];
    private readonly HashSet<int> _reviewed = [];

    /// <summary>Simula una base que no admite escrituras.</summary>
    public bool FailOnAppend { get; set; }

    private IEnumerable<ContentVersion> Of(VersionedContent kind, string contentId) =>
        _items.Where(v => v.Kind == kind && v.ContentId == contentId).OrderByDescending(v => v.Number);

    private ContentVersionInfo Info(ContentVersion v) =>
        new(v.Number, v.At, v.ActorName, v.Change, v.RestoredFrom, v.NeedsReview && !_reviewed.Contains(v.Number), v.Fingerprint);

    public Task<List<ContentVersionInfo>> GetAllAsync(VersionedContent kind, string contentId, CancellationToken ct = default) =>
        Task.FromResult(Of(kind, contentId).Select(Info).ToList());

    public async Task<ContentVersionInfo?> GetLatestAsync(VersionedContent kind, string contentId, CancellationToken ct = default) =>
        (await GetAllAsync(kind, contentId, ct)).FirstOrDefault();

    public Task<ContentVersion?> GetAsync(VersionedContent kind, string contentId, int number, CancellationToken ct = default) =>
        Task.FromResult(Of(kind, contentId).FirstOrDefault(v => v.Number == number));

    public Task<ContentVersion?> GetPreviousAsync(VersionedContent kind, string contentId, int number, CancellationToken ct = default) =>
        Task.FromResult(Of(kind, contentId).FirstOrDefault(v => v.Number < number));

    public async Task AppendAsync(ContentVersion version, CancellationToken ct = default)
    {
        if (FailOnAppend) throw new InvalidOperationException("Sin conexión.");
        version.AssignNumber(((await GetLatestAsync(version.Kind, version.ContentId, ct))?.Number ?? 0) + 1);
        _items.Add(version);
    }

    public Task MarkReviewedAsync(VersionedContent kind, string contentId, int number, CancellationToken ct = default)
    {
        _reviewed.Add(number);
        return Task.CompletedTask;
    }

    public Task DeleteAllAsync(VersionedContent kind, string contentId, CancellationToken ct = default)
    {
        _items.RemoveAll(v => v.Kind == kind && v.ContentId == contentId);
        return Task.CompletedTask;
    }
}

internal static class FakeHistory
{
    public static ContentHistory Create(IContentVersionRepository versions, ICurrentActor? actor = null) =>
        new(versions, actor ?? FakeActor.System, TimeProvider.System, NullLogger<ContentHistory>.Instance);
}
