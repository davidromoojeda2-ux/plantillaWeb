using System.Text.RegularExpressions;

namespace Domain.Content;

/// <summary>Regla única del texto alternativo de una imagen.</summary>
public static partial class ImageAlt
{
    public const int MaxLength = 250;

    [GeneratedRegex(@"\.(jpe?g|png|webp|gif|bmp|tiff?|tga|pbm|pnm|qoi|avif|heic)$", RegexOptions.IgnoreCase)]
    private static partial Regex Extension();

    [GeneratedRegex(@"[\s_-]+")]
    private static partial Regex Separators();

    /// <summary>
    /// Un texto automático es el que nadie ha escrito: vacío, o el nombre del archivo, con o sin extensión
    /// y con guiones, guiones bajos o espacios.
    /// </summary>
    public static bool IsAutomatic(string? alt, string? fileName)
    {
        var text = Words(alt);
        return text.Length == 0 || (fileName is not null && text == Words(fileName));
    }

    /// <summary>
    /// Texto que se pinta: el del bloque si lo escribió una persona; si no, el de la biblioteca si lo escribió
    /// una persona; si no, el primero que no esté vacío.
    /// </summary>
    public static string Resolve(string? blockAlt, string? libraryAlt, string? fileName)
    {
        if (!IsAutomatic(blockAlt, fileName)) return blockAlt!.Trim();
        if (!IsAutomatic(libraryAlt, fileName)) return libraryAlt!.Trim();
        return !string.IsNullOrWhiteSpace(blockAlt) ? blockAlt.Trim() : (libraryAlt ?? string.Empty).Trim();
    }

    private static string Words(string? value)
    {
        var withoutExtension = Extension().Replace((value ?? string.Empty).Trim(), string.Empty);
        return Separators().Replace(withoutExtension, " ").Trim().ToLowerInvariant();
    }
}
