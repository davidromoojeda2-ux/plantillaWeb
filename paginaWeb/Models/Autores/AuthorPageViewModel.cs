using Application.DTOs;
using paginaWeb.Models.Category;

namespace paginaWeb.Models.Autores;

/// <summary>Modelo de la página pública de un autor.</summary>
public sealed record AuthorPageViewModel(
    AuthorDto Author,
    int CurrentPage,
    int TotalPages,
    long TotalCount,
    IReadOnlyList<ArticleCardViewModel> Articles);

/// <summary>Enlace a un perfil del autor con el nombre de la red.</summary>
public sealed record AuthorProfileLink(string Label, string Url)
{
    private static readonly (string Host, string Label)[] Networks =
    [
        ("linkedin.com", "LinkedIn"), ("x.com", "X"), ("twitter.com", "X"), ("facebook.com", "Facebook"),
        ("instagram.com", "Instagram"), ("youtube.com", "YouTube"), ("tiktok.com", "TikTok"), ("github.com", "GitHub")
    ];

    public static AuthorProfileLink From(string url)
    {
        var host = Uri.TryCreate(url, UriKind.Absolute, out var uri) ? uri.Host : url;
        if (host.StartsWith("www.", StringComparison.OrdinalIgnoreCase)) host = host[4..];
        var network = Networks.FirstOrDefault(n =>
            host.Equals(n.Host, StringComparison.OrdinalIgnoreCase) || host.EndsWith("." + n.Host, StringComparison.OrdinalIgnoreCase));
        return new AuthorProfileLink(network.Label ?? host, url);
    }
}
