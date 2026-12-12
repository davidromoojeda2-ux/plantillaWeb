using System.Net;
using System.Text.RegularExpressions;
using Domain.ContentBlocks;
using Domain.Entities;

namespace Application.Media;

public enum MediaKind
{
    Image,
    Document
}

public enum MediaOwner
{
    Articulo,
    Pagina,
    Autor,
    Redireccion
}

public enum MediaPlace
{
    Portada,
    Cuerpo,
    Adjunto,
    Enlace,
    Foto
}

/// <summary>Contenido que usa un medio y el lugar donde lo usa.</summary>
public sealed record MediaUse(MediaOwner Owner, string OwnerId, string Title, string? Status, MediaPlace Place);

/// <summary>
/// Mención de un medio. Una imagen se nombra por su id o por la clave de una de sus variantes
/// (<see cref="ByKey"/>); un documento, siempre por su id. Los valores van en minúsculas.
/// </summary>
public readonly record struct MediaReference(MediaKind Kind, MediaPlace Place, string Value, bool ByKey = false);

/// <summary>Medio buscado: su id y, si es una imagen, las claves de todas sus variantes.</summary>
public sealed class MediaTarget
{
    private readonly HashSet<string> _keys;

    public MediaTarget(MediaKind kind, string id, IEnumerable<string>? keys = null)
    {
        Kind = kind;
        Id = id.ToLowerInvariant();
        _keys = [.. keys ?? []];
    }

    public MediaKind Kind { get; }
    public string Id { get; }
    public IReadOnlyCollection<string> Keys => _keys;

    public static MediaTarget For(ImageMetadata image) => new(
        MediaKind.Image,
        image.Id,
        image.Variants.SelectMany(v => new[] { MediaReferences.ImageKeyOf(v.Key), MediaReferences.ImageKeyOf(v.PublicUrl) })
            .OfType<string>());

    public static MediaTarget For(DocumentMetadata document) => new(MediaKind.Document, document.Id);

    public bool Matches(MediaReference reference) =>
        reference.Kind == Kind && (reference.ByKey ? _keys.Contains(reference.Value) : reference.Value == Id);
}

/// <summary>
/// Dónde se menciona un medio dentro de un contenido: bloques, enlaces del texto, fuente de una cita y botón.
/// Es la única función que lee los bloques para esto: el índice de uso y el historial la comparten.
/// </summary>
public static partial class MediaReferences
{
    private static readonly Dictionary<Type, Action<ContentBlock, List<MediaReference>>> Readers = new()
    {
        [typeof(ContentParagraphBlock)] = (b, found) => AddLinks(((ContentParagraphBlock)b).Text.Html, found),
        [typeof(ContentHeadingBlock)] = (_, _) => { },
        [typeof(ContentOrderedListBlock)] = (b, found) => AddItems(((ContentOrderedListBlock)b).Items.Select(i => i.Html), found),
        [typeof(ContentBulletListBlock)] = (b, found) => AddItems(((ContentBulletListBlock)b).Items.Select(i => i.Html), found),
        [typeof(ContentQuoteBlock)] = (b, found) =>
        {
            var quote = (ContentQuoteBlock)b;
            AddLinks(quote.Text.Html, found);
            AddUrl(quote.SourceUrl?.Value, MediaPlace.Enlace, found);
        },
        [typeof(ContentCalloutBlock)] = (b, found) => AddLinks(((ContentCalloutBlock)b).Text.Html, found),
        [typeof(ContentImageBlock)] = (b, found) =>
        {
            var image = (ContentImageBlock)b;
            if (!string.IsNullOrWhiteSpace(image.ImageId))
                found.Add(new MediaReference(MediaKind.Image, MediaPlace.Cuerpo, image.ImageId.Trim().ToLowerInvariant()));
            AddUrl(image.Url?.Value, MediaPlace.Cuerpo, found);
        },
        [typeof(ContentDocumentBlock)] = (b, found) =>
        {
            var document = (ContentDocumentBlock)b;
            if (!string.IsNullOrWhiteSpace(document.DocumentId))
                found.Add(new MediaReference(MediaKind.Document, MediaPlace.Cuerpo, document.DocumentId.Trim().ToLowerInvariant()));
        },
        [typeof(ContentTableBlock)] = (_, _) => { },
        [typeof(ContentCodeBlock)] = (_, _) => { },
        [typeof(ContentDividerBlock)] = (_, _) => { },
        [typeof(ContentFaqBlock)] = (b, found) => AddItems(((ContentFaqBlock)b).Questions.Select(q => q.Answer.Html), found),
        [typeof(ContentCtaBlock)] = (b, found) => AddUrl(((ContentCtaBlock)b).Url?.Value, MediaPlace.Enlace, found),
        [typeof(ContentVideoBlock)] = (_, _) => { },
        [typeof(ContentAdBlock)] = (_, _) => { }
    };

    /// <summary>Tipos de bloque que se han mirado de forma explícita, aunque no mencionen medios.</summary>
    public static IReadOnlyCollection<Type> HandledBlockTypes => Readers.Keys;

    public static IReadOnlyList<MediaReference> FromBlocks(IEnumerable<ContentBlock>? blocks)
    {
        var found = new List<MediaReference>();
        foreach (var block in blocks ?? [])
        {
            if (Readers.TryGetValue(block.GetType(), out var read)) read(block, found);
        }

        return found;
    }

    /// <summary>Portada de un artículo: el id y la dirección son dos datos que pueden ser de imágenes distintas.</summary>
    public static IReadOnlyList<MediaReference> FromCover(string? imageId, string? url)
    {
        var found = new List<MediaReference>();
        if (!string.IsNullOrWhiteSpace(imageId))
            found.Add(new MediaReference(MediaKind.Image, MediaPlace.Portada, imageId.Trim().ToLowerInvariant()));
        AddUrl(url, MediaPlace.Portada, found);
        return found;
    }

    /// <summary>Lo que menciona una dirección: un documento o una variante de una imagen propia.</summary>
    public static IReadOnlyList<MediaReference> FromUrl(string? url, MediaPlace place)
    {
        var found = new List<MediaReference>();
        AddUrl(url, place, found);
        return found;
    }

    /// <summary>
    /// Clave de una variante de imagen dentro de una dirección o de una clave de almacenamiento:
    /// «images/2025/03/foto-ab12cd34-800.webp». No depende del dominio, del esquema, de los parámetros,
    /// de las mayúsculas ni de la codificación.
    /// </summary>
    public static string? ImageKeyOf(string? url)
    {
        var path = PathOf(url) ?? (url ?? string.Empty).Trim().Replace('\\', '/').ToLowerInvariant();
        if (!path.StartsWith('/')) path = "/" + path;
        var start = path.IndexOf("/images/", StringComparison.Ordinal);
        return start < 0 ? null : path[(start + 1)..];
    }

    /// <summary>Id del documento que descarga una dirección, con o sin nombre y del sitio público o del panel.</summary>
    public static string? DocumentIdOf(string? url)
    {
        var match = DownloadPath().Match(PathOf(url) ?? string.Empty);
        return match.Success ? match.Groups[1].Value : null;
    }

    private static void AddUrl(string? url, MediaPlace place, List<MediaReference> found)
    {
        if (string.IsNullOrWhiteSpace(url)) return;

        if (DocumentIdOf(url) is { } documentId)
            found.Add(new MediaReference(MediaKind.Document, place, documentId));
        else if (ImageKeyOf(url) is { } key && PathOf(url) is not null)
            found.Add(new MediaReference(MediaKind.Image, place, key, ByKey: true));
    }

    private static void AddItems(IEnumerable<string> htmls, List<MediaReference> found)
    {
        foreach (var html in htmls) AddLinks(html, found);
    }

    private static void AddLinks(string? html, List<MediaReference> found)
    {
        if (string.IsNullOrEmpty(html)) return;

        foreach (Match match in Href().Matches(html))
        {
            var href = match.Groups[1].Success ? match.Groups[1].Value : match.Groups[2].Value;
            AddUrl(WebUtility.HtmlDecode(href), MediaPlace.Enlace, found);
        }
    }

    /// <summary>
    /// Ruta de una dirección del sitio o absoluta, descodificada y en minúsculas; <c>null</c> si no lo es.
    /// Una ruta relativa («documentos/descargar/…», «../uploads/…») se lee desde la raíz del sitio.
    /// </summary>
    private static string? PathOf(string? url)
    {
        var value = (url ?? string.Empty).Trim();
        if (value.Length == 0 || value[0] == '#') return null;
        if (value.StartsWith("//", StringComparison.Ordinal)) value = "https:" + value;

        string path;
        if (value[0] == '/')
        {
            // Se mira la barra antes de Uri.TryCreate: en Linux «/ruta» sería un archivo («file»), en Windows no.
            path = value.Split('?', '#')[0];
        }
        else if (SchemeStart().IsMatch(value))
        {
            if (!Uri.TryCreate(value, UriKind.Absolute, out var uri) || uri.Scheme is not ("http" or "https")) return null;
            path = uri.AbsolutePath;
        }
        else
        {
            path = value.Replace('\\', '/').Split('?', '#')[0];
            while (path.StartsWith("./", StringComparison.Ordinal) || path.StartsWith("../", StringComparison.Ordinal))
                path = path[(path.StartsWith("./", StringComparison.Ordinal) ? 2 : 3)..];
            path = "/" + path.TrimStart('/');
        }

        return Uri.UnescapeDataString(path).ToLowerInvariant();
    }

    [GeneratedRegex("^[a-zA-Z][a-zA-Z0-9+.-]*:")]
    private static partial Regex SchemeStart();

    [GeneratedRegex("""href\s*=\s*(?:"([^"]*)"|'([^']*)')""", RegexOptions.IgnoreCase)]
    private static partial Regex Href();

    [GeneratedRegex("^/(?:admin/)?documentos/descargar/([0-9a-f]{24})(?:/.*)?$")]
    private static partial Regex DownloadPath();
}
