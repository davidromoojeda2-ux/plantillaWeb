using Application.DTOs.ContentBlocks;
using Application.Mappers;
using Application.Services;
using Domain.Entities;

namespace Application.Seo;

/// <summary>
/// Enlaces entre los artículos publicados, calculados en memoria sin pedir ninguna página. Un enlace a una
/// dirección antigua con redirección cuenta como enlace al artículo nuevo.
/// </summary>
public sealed class InternalLinkGraph
{
    private const string ArticlePath = "/articulos/";

    private readonly Dictionary<string, Article> _bySlug = new(StringComparer.Ordinal);
    private readonly Dictionary<string, string> _redirects = new(StringComparer.Ordinal);
    private readonly Dictionary<string, HashSet<string>> _linkedFrom = [];
    private readonly Uri _baseUri;

    /// <param name="baseUri">Dirección del sitio: sin ella, un enlace absoluto no se reconoce como propio.</param>
    public InternalLinkGraph(IEnumerable<Article> published, IEnumerable<Redirect> redirects, Uri? baseUri = null)
    {
        // Las rutas relativas solo se interpretan con una base; la de reserva nunca coincide con un enlace absoluto.
        _baseUri = baseUri ?? new Uri("https://sitio.invalid");
        foreach (var redirect in redirects) _redirects[redirect.FromPath] = redirect.ToPath;

        var articles = published.ToList();
        foreach (var article in articles)
        {
            _bySlug[article.Slug] = article;
            _linkedFrom[article.Id] = [];
        }

        foreach (var article in articles)
        {
            var links = ArticleFormValidator.ExtractLinks(ContentBlockMapper.ToDtoList(article.Blocks));
            foreach (var target in Resolve(links, article.Id, article.Slug).Targets) _linkedFrom[target.Id].Add(article.Id);
        }
    }

    /// <summary>Los enlaces de un artículo publicado.</summary>
    public InternalLinks Of(Article article) =>
        Of(ContentBlockMapper.ToDtoList(article.Blocks), article.Id, article.Slug);

    /// <summary>
    /// Los enlaces de un texto que aún no se ha guardado. Los que le llegan solo se saben si
    /// <paramref name="articleId"/> es el de un artículo publicado.
    /// </summary>
    public InternalLinks Of(IReadOnlyList<ContentBlockDto> blocks, string? articleId, string? slug) =>
        Analyze(ArticleFormValidator.ExtractLinks(blocks), articleId, slug);

    /// <summary>
    /// Slug del artículo al que lleva un enlace, con las redirecciones aplicadas, o <c>null</c> si no va a un artículo de
    /// este sitio. Si no está publicado devuelve el slug tal como está escrito.
    /// </summary>
    public string? TargetOf(string link)
    {
        if (!ArticleFormValidator.IsInternalLink(link, _baseUri)) return null;
        if (ArticleFormValidator.ExtractArticleSegments(link, _baseUri, new Uri(_baseUri, ArticlePath + "-")) is not { } segments) return null;

        var target = Find(segments, out var redirectedElsewhere);
        return target?.Slug ?? (redirectedElsewhere ? null : segments[1]);
    }

    private InternalLinks Analyze(IReadOnlyList<string> links, string? articleId, string? slug)
    {
        var resolved = Resolve(links, articleId, slug);
        int? incoming = articleId is not null && _linkedFrom.TryGetValue(articleId, out var sources) ? sources.Count : null;
        return new InternalLinks(
            resolved.Targets.Select(t => t.Slug).ToList(),
            resolved.Broken,
            incoming,
            links.Where(ArticleFormValidator.IsLocalLink).ToList(),
            links.Where(link => ArticleFormValidator.IsDomainRootLink(link, _baseUri)).ToList());
    }

    private (List<Article> Targets, List<string> Broken) Resolve(IReadOnlyList<string> links, string? selfId, string? selfSlug)
    {
        var targets = new List<Article>();
        var broken = new List<string>();

        // Un enlace relativo lo resuelve el navegador desde la página donde está: /articulos/{slug}.
        var pageSlug = string.IsNullOrEmpty(selfSlug) ? "-" : Uri.EscapeDataString(selfSlug);
        var page = new Uri(_baseUri, ArticlePath + pageSlug);

        foreach (var link in links)
        {
            if (!ArticleFormValidator.IsInternalLink(link, _baseUri)) continue;
            if (ArticleFormValidator.ExtractArticleSegments(link, _baseUri, page) is not [_, var slug, ..] segments) continue;

            // El artículo que se está revisando puede no estar publicado (borrador) o tener el slug recién cambiado.
            if (segments.Length == 2 && slug == pageSlug) continue;

            var target = Find(segments, out var redirected);
            if (target is null)
            {
                // Una redirección a otro tipo de página no es un enlace roto.
                if (!redirected && !broken.Contains(link)) broken.Add(link);
                continue;
            }

            var isSelf = target.Id == selfId || string.Equals(target.Slug, selfSlug, StringComparison.Ordinal);
            if (!isSelf && !targets.Contains(target)) targets.Add(target);
        }

        return (targets, broken);
    }

    private Article? Find(string[] segments, out bool redirectedElsewhere)
    {
        redirectedElsewhere = false;

        // La ruta pública es exactamente /articulos/{slug}: con más segmentos da 404, salvo que haya una redirección.
        if (segments.Length == 2 && _bySlug.TryGetValue(segments[1], out var article)) return article;

        var path = Redirect.Normalize(Uri.UnescapeDataString("/" + string.Join('/', segments)));
        if (path is null || !_redirects.TryGetValue(path, out var to)) return null;

        if (ArticleFormValidator.ExtractArticleSlug(to, _baseUri) is not { } newSlug)
        {
            redirectedElsewhere = true;
            return null;
        }

        return _bySlug.GetValueOrDefault(newSlug);
    }
}
