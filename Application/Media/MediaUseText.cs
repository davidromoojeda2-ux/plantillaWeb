using Domain.Entities;

namespace Application.Media;

/// <summary>Textos con los que el panel dice dónde se usa un medio.</summary>
public static class MediaUseText
{
    private const int Shown = 3;

    /// <summary>«el artículo «Guía» (portada), la página «Aviso» (cuerpo) y 2 usos más».</summary>
    public static string Describe(IReadOnlyList<MediaUse> uses)
    {
        var parts = uses.Take(Shown).Select(Describe).ToList();
        if (uses.Count > Shown)
        {
            var more = uses.Count - Shown;
            parts.Add($"{more} {(more == 1 ? "uso" : "usos")} más");
        }

        return parts.Count < 2
            ? string.Concat(parts)
            : $"{string.Join(", ", parts[..^1])} y {parts[^1]}";
    }

    /// <summary>Aviso del borrado en lote: cuántos de los medios elegidos aparecen en versiones antiguas del historial.</summary>
    public static string HistoryWarning(int count) => count == 1
        ? "De la selección, 1 aparece en versiones antiguas del historial. Si restauras esas versiones, faltará."
        : $"De la selección, {count} aparecen en versiones antiguas del historial. Si restauras esas versiones, faltarán.";

    /// <summary>Estado de un artículo como se lee en el panel: «En revisión», no «EnRevision».</summary>
    public static string StatusLabel(string? status) => status switch
    {
        nameof(ArticleStatus.EnRevision) => "En revisión",
        null => string.Empty,
        _ => status
    };

    public static string Describe(MediaUse use)
    {
        var owner = use.Owner switch
        {
            MediaOwner.Articulo => "el artículo",
            MediaOwner.Pagina => "la página",
            MediaOwner.Autor => "el autor",
            _ => "la redirección"
        };
        var place = use.Place switch
        {
            MediaPlace.Portada => "portada",
            MediaPlace.Cuerpo => "cuerpo",
            MediaPlace.Adjunto => "adjunto",
            MediaPlace.Enlace => "enlace",
            _ => "foto"
        };
        var status = string.IsNullOrEmpty(use.Status) || use.Status == "Publicado" ? string.Empty : $", {StatusLabel(use.Status).ToLowerInvariant()}";
        return $"{owner} «{use.Title}» ({place}{status})";
    }
}
