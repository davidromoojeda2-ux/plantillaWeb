using System.Globalization;
using System.Net;
using System.Text.RegularExpressions;
using Application.DTOs;
using Application.DTOs.ContentBlocks;
using Domain.Entities;

namespace paginaWeb.Seo;

/// <summary>Elemento de una miga de pan (<c>BreadcrumbList</c>).</summary>
public sealed record BreadcrumbItem(string Name, string? Url = null);

/// <summary>Entrada de un listado de artículos para <c>ItemList</c>.</summary>
public sealed record ArticleListItem(string Name, string Url);

/// <summary>
/// Construye grafos Schema.org (JSON-LD) a partir de los DTOs de la aplicación.
/// No depende de <see cref="HttpContext"/>: recibe la URL base y los datos ya cargados,
/// lo que mantiene los builders puros y testables.
/// </summary>
public static partial class StructuredDataBuilder
{
    private const string Context = "https://schema.org";
    private const string Language = "es-ES";

    // ── Site-wide ─────────────────────────────────────────────────────────────

    public static Dictionary<string, object?> BuildOrganization(
        string baseUrl,
        string siteName,
        string? logoUrl,
        int logoWidth,
        int logoHeight,
        IEnumerable<string>? sameAs = null)
    {
        var organization = new Dictionary<string, object?>
        {
            ["@type"] = "Organization",
            ["@id"] = OrganizationId(baseUrl),
            ["name"] = siteName,
            ["url"] = baseUrl
        };

        if (!string.IsNullOrWhiteSpace(logoUrl))
        {
            // Google pide un logotipo raster (PNG/JPEG ≥ 112×112): SiteBrand.LogoPath apunta a logo.png.
            organization["logo"] = new Dictionary<string, object?>
            {
                ["@type"] = "ImageObject",
                ["url"] = SitemapDocumentBuilder.ToAbsoluteUrl(baseUrl, logoUrl),
                ["width"] = logoWidth,
                ["height"] = logoHeight
            };
        }

        var profiles = sameAs?
            .Where(url => !string.IsNullOrWhiteSpace(url))
            .Select(url => url.Trim())
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();

        if (profiles is { Count: > 0 })
            organization["sameAs"] = profiles;

        return Wrap(organization);
    }

    public static Dictionary<string, object?> BuildWebSite(string baseUrl, string siteName)
    {
        var website = new Dictionary<string, object?>
        {
            ["@type"] = "WebSite",
            ["@id"] = WebSiteId(baseUrl),
            ["name"] = siteName,
            ["url"] = baseUrl,
            ["inLanguage"] = Language,
            ["publisher"] = Reference(OrganizationId(baseUrl)),
            ["potentialAction"] = new Dictionary<string, object?>
            {
                ["@type"] = "SearchAction",
                ["target"] = new Dictionary<string, object?>
                {
                    ["@type"] = "EntryPoint",
                    ["urlTemplate"] = $"{baseUrl}/publicaciones?q={{search_term_string}}"
                },
                ["query-input"] = "required name=search_term_string"
            }
        };

        return Wrap(website);
    }

    // ── Artículo ──────────────────────────────────────────────────────────────

    public static Dictionary<string, object?> BuildNewsArticle(
        ArticleResponseDto article,
        AuthorDto author,
        ImageMetadataResponseDto? coverImage,
        CategoryResponseDto? category,
        CategoryResponseDto? subcategory,
        string baseUrl,
        string siteName,
        string? logoUrl,
        int logoWidth,
        int logoHeight)
    {
        var articleUrl = SitemapDocumentBuilder.ToAbsoluteUrl(baseUrl, $"/articulos/{article.Slug}");

        var graph = new Dictionary<string, object?>
        {
            ["@type"] = "NewsArticle",
            ["mainEntityOfPage"] = new Dictionary<string, object?>
            {
                ["@type"] = "WebPage",
                ["@id"] = articleUrl
            },
            ["headline"] = article.Title,
            ["url"] = articleUrl,
            ["datePublished"] = FormatIso8601(article.PublishedAt ?? article.CreatedAt),
            ["dateModified"] = FormatIso8601(article.UpdatedAt),
            ["inLanguage"] = Language,
            ["isAccessibleForFree"] = true,
            ["author"] = BuildAuthor(author, siteName, baseUrl),
            ["publisher"] = BuildPublisher(siteName, baseUrl, logoUrl, logoWidth, logoHeight),
            ["isPartOf"] = Reference(WebSiteId(baseUrl))
        };

        if (!string.IsNullOrWhiteSpace(article.Summary))
            graph["description"] = article.Summary;

        var (coverUrl, coverWidth, coverHeight) = ResolveCover(article, coverImage);
        if (!string.IsNullOrWhiteSpace(coverUrl))
        {
            var image = new Dictionary<string, object?>
            {
                ["@type"] = "ImageObject",
                ["url"] = SitemapDocumentBuilder.ToAbsoluteUrl(baseUrl, coverUrl)
            };

            if (coverWidth > 0 && coverHeight > 0)
            {
                image["width"] = coverWidth;
                image["height"] = coverHeight;
            }

            graph["image"] = new[] { image };
        }

        var section = !string.IsNullOrWhiteSpace(category?.Name)
            ? category!.Name
            : subcategory?.Name;

        if (!string.IsNullOrWhiteSpace(section))
            graph["articleSection"] = section;

        var keywords = article.Tags
            .Where(tag => !string.IsNullOrWhiteSpace(tag))
            .Select(tag => tag.Trim())
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();

        if (keywords.Count > 0)
            graph["keywords"] = string.Join(", ", keywords);

        if (article.ReadingTimeMinutes > 0)
            graph["timeRequired"] = $"PT{article.ReadingTimeMinutes}M";

        return Wrap(graph);
    }

    /// <summary>Página de autor (<c>ProfilePage</c>) con la persona o el equipo como entidad principal.</summary>
    public static Dictionary<string, object?> BuildProfilePage(AuthorDto author, string siteName, string baseUrl)
    {
        var entity = BuildAuthor(author, siteName, baseUrl);
        if (!string.IsNullOrWhiteSpace(author.Bio))
            entity["description"] = author.Bio;

        return Wrap(new Dictionary<string, object?>
        {
            ["@type"] = "ProfilePage",
            ["url"] = SitemapDocumentBuilder.ToAbsoluteUrl(baseUrl, author.PublicPath ?? "/"),
            ["dateModified"] = FormatIso8601(author.UpdatedAt),
            ["inLanguage"] = Language,
            ["isPartOf"] = Reference(WebSiteId(baseUrl)),
            ["mainEntity"] = entity
        });
    }

    public static Dictionary<string, object?> BuildBreadcrumbList(
        IEnumerable<BreadcrumbItem> items,
        string baseUrl)
    {
        var elements = items
            .Where(item => !string.IsNullOrWhiteSpace(item.Name))
            .Select((item, index) =>
            {
                var element = new Dictionary<string, object?>
                {
                    ["@type"] = "ListItem",
                    ["position"] = index + 1,
                    ["name"] = item.Name
                };

                if (!string.IsNullOrWhiteSpace(item.Url))
                    element["item"] = SitemapDocumentBuilder.ToAbsoluteUrl(baseUrl, item.Url);

                return element;
            })
            .ToList();

        return Wrap(new Dictionary<string, object?>
        {
            ["@type"] = "BreadcrumbList",
            ["itemListElement"] = elements
        });
    }

    // ── Listados y páginas informativas ───────────────────────────────────────

    public static Dictionary<string, object?> BuildCollectionPage(
        string name,
        string? description,
        string url,
        IEnumerable<ArticleListItem> items,
        string baseUrl)
    {
        var elements = items
            .Where(item => !string.IsNullOrWhiteSpace(item.Name))
            .Select((item, index) => new Dictionary<string, object?>
            {
                ["@type"] = "ListItem",
                ["position"] = index + 1,
                ["name"] = item.Name,
                ["url"] = SitemapDocumentBuilder.ToAbsoluteUrl(baseUrl, item.Url)
            })
            .ToList();

        var graph = new Dictionary<string, object?>
        {
            ["@type"] = "CollectionPage",
            ["name"] = name,
            ["url"] = SitemapDocumentBuilder.ToAbsoluteUrl(baseUrl, url),
            ["inLanguage"] = Language,
            ["isPartOf"] = Reference(WebSiteId(baseUrl)),
            ["mainEntity"] = new Dictionary<string, object?>
            {
                ["@type"] = "ItemList",
                ["numberOfItems"] = elements.Count,
                ["itemListElement"] = elements
            }
        };

        if (!string.IsNullOrWhiteSpace(description))
            graph["description"] = description;

        return Wrap(graph);
    }

    public static Dictionary<string, object?> BuildWebPage(
        string name,
        string? description,
        string url,
        DateTime? dateModified,
        string baseUrl,
        string type = "WebPage")
    {
        var graph = new Dictionary<string, object?>
        {
            ["@type"] = type,
            ["name"] = name,
            ["url"] = SitemapDocumentBuilder.ToAbsoluteUrl(baseUrl, url),
            ["inLanguage"] = Language,
            ["isPartOf"] = Reference(WebSiteId(baseUrl))
        };

        if (!string.IsNullOrWhiteSpace(description))
            graph["description"] = description;

        if (dateModified is not null)
            graph["dateModified"] = FormatIso8601(dateModified.Value);

        return Wrap(graph);
    }

    // ── Helpers ───────────────────────────────────────────────────────────────

    private static Dictionary<string, object?> BuildAuthor(
        AuthorDto profile,
        string siteName,
        string baseUrl)
    {
        if (string.IsNullOrWhiteSpace(profile.Name))
        {
            return new Dictionary<string, object?>
            {
                ["@type"] = "Organization",
                ["@id"] = OrganizationId(baseUrl),
                ["name"] = siteName,
                ["url"] = baseUrl
            };
        }

        var author = new Dictionary<string, object?>
        {
            ["@type"] = profile.Kind == AuthorKind.Equipo ? "Organization" : "Person"
        };

        // Mismo @id en sus artículos y en su ProfilePage; sin página pública no hay URL estable.
        var profileUrl = profile.PublicPath is null
            ? null
            : SitemapDocumentBuilder.ToAbsoluteUrl(baseUrl, profile.PublicPath);

        if (profileUrl is not null)
            author["@id"] = profileUrl + "#autor";

        author["name"] = profile.Name;

        if (profileUrl is not null)
            author["url"] = profileUrl;

        if (!string.IsNullOrWhiteSpace(profile.PhotoUrl))
            author["image"] = SitemapDocumentBuilder.ToAbsoluteUrl(baseUrl, profile.PhotoUrl);

        // jobTitle solo existe en Person.
        if (profile.Kind == AuthorKind.Persona && !string.IsNullOrWhiteSpace(profile.Role))
            author["jobTitle"] = profile.Role;

        if (profile.ProfileUrls.Count > 0)
            author["sameAs"] = profile.ProfileUrls;

        return author;
    }

    private static Dictionary<string, object?> BuildPublisher(
        string siteName,
        string baseUrl,
        string? logoUrl,
        int logoWidth,
        int logoHeight)
    {
        var publisher = new Dictionary<string, object?>
        {
            ["@type"] = "Organization",
            ["@id"] = OrganizationId(baseUrl),
            ["name"] = siteName,
            ["url"] = baseUrl
        };

        if (!string.IsNullOrWhiteSpace(logoUrl))
        {
            publisher["logo"] = new Dictionary<string, object?>
            {
                ["@type"] = "ImageObject",
                ["url"] = SitemapDocumentBuilder.ToAbsoluteUrl(baseUrl, logoUrl),
                ["width"] = logoWidth,
                ["height"] = logoHeight
            };
        }

        return publisher;
    }

    private static (string? Url, int Width, int Height) ResolveCover(
        ArticleResponseDto article,
        ImageMetadataResponseDto? coverImage)
    {
        // Preferimos la variante de mayor resolución: es la que Google usa como imagen
        // destacada y sus dimensiones son las reales (CoverImageUrl suele ser un derivado).
        var best = coverImage?.Variants
            .Where(variant => !string.IsNullOrWhiteSpace(variant.PublicUrl) && variant.Width > 0)
            .OrderByDescending(variant => variant.Width)
            .FirstOrDefault();

        if (best is not null)
        {
            var height = coverImage!.OriginalWidth > 0 && coverImage.OriginalHeight > 0
                ? (int)Math.Round(coverImage.OriginalHeight * (double)best.Width / coverImage.OriginalWidth)
                : 0;

            return (best.PublicUrl, best.Width, height);
        }

        if (!string.IsNullOrWhiteSpace(article.CoverImageUrl))
        {
            // Sin variantes conocidas: asumimos que la URL apunta al original.
            return (
                article.CoverImageUrl,
                coverImage?.OriginalWidth ?? 0,
                coverImage?.OriginalHeight ?? 0);
        }

        return (null, 0, 0);
    }

    private static string FormatIso8601(DateTime value)
    {
        var utc = value.Kind switch
        {
            DateTimeKind.Utc => value,
            DateTimeKind.Local => value.ToUniversalTime(),
            _ => DateTime.SpecifyKind(value, DateTimeKind.Utc)
        };

        return utc.ToString("yyyy-MM-dd'T'HH:mm:ss'+00:00'", CultureInfo.InvariantCulture);
    }

    /// <summary>Preguntas de todos los bloques del contenido, en un solo <c>FAQPage</c>. <c>null</c> si no hay.</summary>
    public static Dictionary<string, object?>? BuildFaqPage(IReadOnlyList<ContentBlockDto> blocks)
    {
        var questions = blocks.OfType<ContentFaqBlockDto>().SelectMany(block => block.Questions)
            .Select(item => new Dictionary<string, object?>
            {
                ["@type"] = "Question",
                ["name"] = item.Question,
                ["acceptedAnswer"] = new Dictionary<string, object?> { ["@type"] = "Answer", ["text"] = PlainText(item.Answer) }
            })
            .ToList();

        return questions.Count == 0
            ? null
            : Wrap(new Dictionary<string, object?> { ["@type"] = "FAQPage", ["mainEntity"] = questions });
    }

    private static string PlainText(string html) =>
        WebUtility.HtmlDecode(TagPattern().Replace(BreakPattern().Replace(html, " "), string.Empty)).Trim();

    [GeneratedRegex("<[^>]+>")] private static partial Regex TagPattern();
    [GeneratedRegex(@"\s*<br\s*/?>\s*", RegexOptions.IgnoreCase)] private static partial Regex BreakPattern();

    /// <summary>Identificador de la organización: el mismo en todas las páginas y bloques.</summary>
    private static string OrganizationId(string baseUrl) => SitemapDocumentBuilder.ToAbsoluteUrl(baseUrl, "/#organization");

    /// <summary>Identificador del sitio web, al que pertenece cada página.</summary>
    private static string WebSiteId(string baseUrl) => SitemapDocumentBuilder.ToAbsoluteUrl(baseUrl, "/#website");

    private static Dictionary<string, object?> Reference(string id) => new() { ["@id"] = id };

    private static Dictionary<string, object?> Wrap(Dictionary<string, object?> graph)
    {
        var result = new Dictionary<string, object?> { ["@context"] = Context };
        foreach (var (key, value) in graph)
            result[key] = value;

        return result;
    }
}
