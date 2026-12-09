namespace paginaWeb.Models.Home;

/// <summary>Modelo completo de la página principal.</summary>
public sealed record HomePageViewModel(
    HeroViewModel Hero,
    SectionHeaderViewModel EntriesHeader,
    IReadOnlyList<PostCardViewModel> LatestEntries,
    IReadOnlyList<PostCardViewModel> MostReadEntries,
    CategorySectionViewModel CategorySection,
    textPersuasivSectionViewModel TextoPersuasivo);
