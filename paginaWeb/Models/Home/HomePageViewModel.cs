namespace paginaWeb.Models.Home;

/// <summary>Modelo completo de la página principal. Las secciones vacías no se pintan.</summary>
public sealed record HomePageViewModel(
    HeroViewModel Hero,
    /// <summary>La publicación más reciente, en grande.</summary>
    PostCardViewModel? Lead,
    IReadOnlyList<PostCardViewModel> Latest,
    IReadOnlyList<PostCardViewModel> MostRead,
    IReadOnlyList<PostCardViewModel> Guides,
    IReadOnlyList<TopicViewModel> Topics,
    string? PublicationsHref);
