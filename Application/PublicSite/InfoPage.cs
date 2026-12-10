using Application.Common;
using Application.DTOs;
using Application.DTOs.ContentBlocks;

namespace Application.PublicSite;

/// <summary>Página informativa (legal o institucional) con el resto de páginas del pie.</summary>
public sealed record InfoPageData(
    PageResponseDto Page,
    List<PageResponseDto> OtherPages,
    Dictionary<string, ImageMetadataResponseDto> BodyImages);

public sealed record GetInfoPageQuery(string Slug) : IQuery<InfoPageData>;

public sealed class GetInfoPageHandler(IPublicContentReader reader) : IQueryHandler<GetInfoPageQuery, InfoPageData>
{
    public async Task<Result<InfoPageData>> HandleAsync(GetInfoPageQuery query, CancellationToken ct = default)
    {
        var page = await reader.GetPageAsync(query.Slug, ct);
        if (page is null)
            return Error.NotFound("La página no existe.");

        var chrome = await reader.GetSiteChromeAsync(ct);

        var bodyImageIds = page.Blocks
            .OfType<ContentImageBlockDto>()
            .Select(b => b.ImageId)
            .Where(id => !string.IsNullOrEmpty(id))
            .ToList();

        var bodyImages = bodyImageIds.Count > 0
            ? await reader.GetImagesAsync(bodyImageIds!, ct)
            : new Dictionary<string, ImageMetadataResponseDto>();

        return new InfoPageData(page, chrome.FooterPages, bodyImages);
    }
}
