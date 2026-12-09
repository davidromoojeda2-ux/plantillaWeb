using Application.Common;
using Application.DTOs;
using Application.Services;

namespace Application.PublicSite;

/// <summary>Lo que comparten todas las páginas públicas: cabecera, pie y datos estructurados del sitio.</summary>
public sealed record SiteChromeData(
    List<MenuCategory> Menu,
    List<CategoryResponseDto> FooterSections,
    List<PageResponseDto> FooterPages,
    List<SocialProfileDto> SocialProfiles,
    List<WhatsAppGroupDto> WhatsAppGroups,
    List<string> ShareNetworks);

/// <summary>Marco del sitio para la cabecera, el pie y los datos estructurados.</summary>
public sealed record GetSiteChromeQuery : IQuery<SiteChromeData>;

public sealed class GetSiteChromeHandler(IPublicContentReader reader) : IQueryHandler<GetSiteChromeQuery, SiteChromeData>
{
    public async Task<Result<SiteChromeData>> HandleAsync(GetSiteChromeQuery query, CancellationToken ct = default) =>
        await reader.GetSiteChromeAsync(ct);
}
