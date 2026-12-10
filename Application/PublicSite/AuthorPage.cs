using Application.Common;
using Application.DTOs;

namespace Application.PublicSite;

/// <summary>Página pública de un autor con sus artículos publicados.</summary>
public sealed record AuthorPageData(
    AuthorDto Author,
    List<ArticleResponseDto> Articles,
    long TotalCount,
    int CurrentPage,
    int PageSize,
    /// <summary>Nombre de cada categoría por identificador.</summary>
    Dictionary<string, string> CategoryNames,
    Dictionary<string, ImageMetadataResponseDto> Images)
{
    public int TotalPages => (int)Math.Ceiling((double)TotalCount / PageSize);
}

public sealed record GetAuthorPageQuery(string Slug, int Page = 1) : IQuery<AuthorPageData>;

/// <summary>Autores con página y artículos publicados: los que van al sitemap.</summary>
public sealed record GetIndexableAuthorsQuery : IQuery<IReadOnlyList<AuthorDto>>;

public sealed class GetAuthorPageHandler(IPublicContentReader reader) : IQueryHandler<GetAuthorPageQuery, AuthorPageData>
{
    public const int PageSize = 9;

    public async Task<Result<AuthorPageData>> HandleAsync(GetAuthorPageQuery query, CancellationToken ct = default)
    {
        var author = await reader.GetAuthorBySlugAsync(query.Slug, ct);
        if (author?.PublicPath is null)
            return Error.NotFound("El autor no existe o no tiene página.");

        var page = Math.Max(1, query.Page);
        var (articles, total) = await reader.GetArticlesByAuthorAsync(author.Id!, page, PageSize, ct);
        if (page > 1 && articles.Count == 0)
            return Error.NotFound("Esa página no existe.");

        var categoryNames = (await reader.GetCategoriesAsync(ct)).ToDictionary(c => c.Id, c => c.Name);
        var images = await reader.GetImagesAsync(
            articles.Select(a => a.CoverImageId).Where(id => !string.IsNullOrEmpty(id))!, ct);

        return new AuthorPageData(author, articles, total, page, PageSize, categoryNames, images);
    }
}

public sealed class GetIndexableAuthorsHandler(IPublicContentReader reader)
    : IQueryHandler<GetIndexableAuthorsQuery, IReadOnlyList<AuthorDto>>
{
    public async Task<Result<IReadOnlyList<AuthorDto>>> HandleAsync(GetIndexableAuthorsQuery query, CancellationToken ct = default) =>
        (await reader.GetAuthorsWithPublishedArticlesAsync(ct)).Where(a => a.PublicPath is not null).ToList();
}
