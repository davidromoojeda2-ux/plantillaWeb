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
            parts.Add($"{uses.Count - Shown} usos más");

        return parts.Count < 2
            ? string.Concat(parts)
            : $"{string.Join(", ", parts[..^1])} y {parts[^1]}";
    }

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
        var status = string.IsNullOrEmpty(use.Status) || use.Status == "Publicado" ? string.Empty : $", {use.Status.ToLowerInvariant()}";
        return $"{owner} «{use.Title}» ({place}{status})";
    }
}
