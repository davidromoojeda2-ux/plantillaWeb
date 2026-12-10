using Application.Common;
using Domain.Entities;

namespace Application.Agents;

/// <summary>Búsqueda de artículos en cualquier estado, para agentes.</summary>
public interface IAgentArticleSearch
{
    Task<(List<Article> Items, long Total)> SearchAsync(
        string? text, ArticleStatus? status, int skip, int take, CancellationToken ct = default);
}

public sealed record RemoteImage(byte[] Content, string FileName);

/// <summary>Descarga imágenes de internet sin dar acceso a direcciones internas.</summary>
public interface IRemoteImageDownloader
{
    Task<Result<RemoteImage>> DownloadAsync(Uri url, CancellationToken ct = default);
}

public sealed record SeoCheck(string Name, bool Passed, string Detail);

public sealed record SeoPageAudit(string Url, int StatusCode, string? RedirectsTo, IReadOnlyList<SeoCheck> Checks);

/// <summary>Descarga una página del propio sitio y comprueba su SEO. No sigue redirecciones.</summary>
public interface ISitePageAuditor
{
    Task<Result<SeoPageAudit>> AuditAsync(Uri url, CancellationToken ct = default);
}
