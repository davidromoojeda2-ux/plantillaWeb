using Domain.Common;
using Domain.ContentBlocks;

namespace Domain.Entities;

/// <summary>Contenido que guarda historial.</summary>
public enum VersionedContent
{
    Articulo,
    Pagina
}

public enum VersionChange
{
    /// <summary>Lo que había antes de que existiera el historial, o de un registro que falló.</summary>
    Anterior,
    Creacion,
    Edicion,
    Restauracion
}

/// <summary>
/// Copia del contenido editorial en un momento. Sirve para artículos y páginas: el subtítulo de una página va
/// en <see cref="Summary"/> y lo que una página no tiene queda vacío. No incluye estado, fechas ni visitas.
/// </summary>
public sealed class ContentSnapshot
{
    public string Title { get; init; } = string.Empty;
    public string Slug { get; init; } = string.Empty;
    public string Summary { get; init; } = string.Empty;
    public List<ContentBlock> Blocks { get; init; } = [];
    public int SchemaVersion { get; init; }
    public string Author { get; init; } = string.Empty;
    public string? AuthorId { get; init; }
    public string? CategoryId { get; init; }
    public string? SubcategoryId { get; init; }
    public List<string> Tags { get; init; } = [];
    public string? CoverImageId { get; init; }
    public string? CoverImageUrl { get; init; }
    public List<string> ImageIds { get; init; } = [];
    public List<string> DocumentIds { get; init; } = [];

    public static ContentSnapshot Of(Article article) => new()
    {
        Title = article.Title,
        Slug = article.Slug,
        Summary = article.Summary,
        Blocks = [.. article.Blocks],
        SchemaVersion = article.SchemaVersion,
        Author = article.Author,
        AuthorId = article.AuthorId,
        CategoryId = article.CategoryId,
        SubcategoryId = article.SubcategoryId,
        Tags = [.. article.Tags],
        CoverImageId = article.CoverImageId,
        CoverImageUrl = article.CoverImageUrl,
        ImageIds = [.. article.ImageIds],
        DocumentIds = [.. article.DocumentIds]
    };

    public static ContentSnapshot Of(InformativePage page) => new()
    {
        Title = page.Title,
        Slug = page.Slug,
        Summary = page.Subtitle,
        Blocks = [.. page.Blocks],
        SchemaVersion = page.SchemaVersion
    };
}

/// <summary>Versión guardada de un artículo o de una página.</summary>
public class ContentVersion
{
    /// <summary>Versiones que se conservan de cada contenido.</summary>
    public const int MaxPerContent = 50;

    public string Id { get; private set; } = EntityId.New();
    public VersionedContent Kind { get; private set; }
    public string ContentId { get; private set; } = string.Empty;

    /// <summary>Orden dentro del contenido. Lo asigna el repositorio al guardarla.</summary>
    public int Number { get; private set; }

    public DateTime At { get; private set; }

    /// <summary>Nombre visible de quien guardó; vacío si no se sabe.</summary>
    public string ActorName { get; private set; } = string.Empty;

    public VersionChange Change { get; private set; }
    public int? RestoredFrom { get; private set; }

    /// <summary>Contenido de IA que nadie había aprobado al guardarse.</summary>
    public bool NeedsReview { get; private set; }

    /// <summary>Huella del contenido: dos versiones iguales tienen la misma.</summary>
    public string Fingerprint { get; private set; } = string.Empty;

    public ContentSnapshot Snapshot { get; private set; } = new();

    public static ContentVersion Create(
        VersionedContent kind, string contentId, ContentSnapshot snapshot, string fingerprint, bool needsReview,
        VersionChange change, int? restoredFrom, string actorName, DateTime at) => new()
    {
        Kind = kind,
        ContentId = contentId,
        Snapshot = snapshot,
        Fingerprint = fingerprint,
        NeedsReview = needsReview,
        Change = change,
        RestoredFrom = restoredFrom,
        ActorName = actorName,
        At = at
    };

    public void AssignNumber(int number) => Number = number;
}
