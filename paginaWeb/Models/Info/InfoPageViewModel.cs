using Application.DTOs;
using Application.PublicSite;

namespace paginaWeb.Models.Info;

/// <summary>Modelo de una página informativa (legal o institucional).</summary>
public sealed record InfoPageViewModel(
    PageResponseDto Page,
    List<PageResponseDto> OtherPages,
    Dictionary<string, ImageMetadataResponseDto> BodyImages,
    bool ShowGoogleAdsDisclosure)
{
    public static InfoPageViewModel From(InfoPageData data) =>
        new(data.Page, data.OtherPages, data.BodyImages, GoogleAdsDisclosure.ShouldShow(data.Page));
}
