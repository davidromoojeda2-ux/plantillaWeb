using Application.Common;
using Application.Interfaces;
using Domain.Entities;

namespace Application.Security;

public sealed record AuditEntryDto(DateTime At, string ActorName, AuditAction Action, string Summary);

public sealed record AuditPage(IReadOnlyList<AuditEntryDto> Items, long Total);

[RequiresPermission(Permission.AuditView)]
public sealed record GetAuditLogQuery(int Page = 1, int PageSize = 50) : IQuery<AuditPage>;

internal sealed class GetAuditLogHandler(IAuditRepository repository) : IQueryHandler<GetAuditLogQuery, AuditPage>
{
    private const int MaxPageSize = 200;

    public async Task<Result<AuditPage>> HandleAsync(GetAuditLogQuery query, CancellationToken ct = default)
    {
        var size = Math.Clamp(query.PageSize, 1, MaxPageSize);
        var (items, total) = await repository.GetPageAsync((Math.Max(1, query.Page) - 1) * size, size, ct);
        return new AuditPage(items.Select(e => new AuditEntryDto(e.At, e.ActorName, e.Action, e.Summary)).ToList(), total);
    }
}
