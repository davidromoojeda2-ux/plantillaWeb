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

    [GeneratedRegex(@"^(.+)-[0-9a-f]{8}-\d+$")]
    private static partial Regex UploadTail();

    [GeneratedRegex(@"[^a-z0-9_-]")]
    private static partial Regex NotStorageSafe();

    /// <summary>
    /// Nombres con los que una imagen puede haber dado su texto automático: el actual y el de subida, que sale de
    /// la clave de sus variantes («images/2025/03/img_2034-ab12cd34-800.webp» → «img_2034») y no cambia al renombrar.
    /// </summary>
    public static IReadOnlyList<string> Names(string? currentFileName, IEnumerable<string?>? variantKeys)
    {
        var names = new List<string>();
        if (currentFileName is not null) names.Add(currentFileName);

        foreach (var key in variantKeys ?? [])
        {
            if (UploadedName(key) is { } name)
            {
                if (!names.Contains(name)) names.Add(name);
                break;
            }
        }

        return names;
    }

    private static string? UploadedName(string? key)
    {
        if (string.IsNullOrWhiteSpace(key)) return null;

        var file = key.Replace('\\', '/').Split('/')[^1];
        var dot = file.LastIndexOf('.');
        if (dot > 0) file = file[..dot];

        var match = UploadTail().Match(file);
        return match.Success ? match.Groups[1].Value : null;
    }

    /// <summary>
    /// Un texto automático es el que nadie ha escrito: vacío, o el nombre del archivo, con o sin extensión
    /// y con guiones, guiones bajos o espacios.
    /// </summary>
    public static bool IsAutomatic(string? alt, string? fileName) => IsAutomatic(alt, [fileName]);

    /// <summary>
    /// Como <see cref="IsAutomatic(string?, string?)"/>, contra varios nombres (ver <see cref="Names"/>). El nombre de
    /// subida pierde tildes y símbolos al guardarse, así que el texto también se compara con esa misma limpieza.
    /// </summary>
    public static bool IsAutomatic(string? alt, IEnumerable<string?> fileNames)
    {
        var text = Words(alt);
        if (text.Length == 0) return true;

        var cleaned = Words(StorageSafe(alt));
        return fileNames.Any(name => name is not null && (text == Words(name) || cleaned == Words(name)));
    }

    /// <summary>
    /// Texto que se pinta: el del bloque si lo escribió una persona; si no, el de la biblioteca si lo escribió
    /// una persona; si no, el primero que no esté vacío.
    /// </summary>
    public static string Resolve(string? blockAlt, string? libraryAlt, string? fileName) =>
        Resolve(blockAlt, libraryAlt, [fileName]);

    public static string Resolve(string? blockAlt, string? libraryAlt, IReadOnlyCollection<string?> fileNames)
    {
        if (!IsAutomatic(blockAlt, fileNames)) return blockAlt!.Trim();
        if (!IsAutomatic(libraryAlt, fileNames)) return libraryAlt!.Trim();
        return !string.IsNullOrWhiteSpace(blockAlt) ? blockAlt.Trim() : (libraryAlt ?? string.Empty).Trim();
    }

    private static string StorageSafe(string? value)
    {
        var withoutExtension = Extension().Replace((value ?? string.Empty).Trim(), string.Empty).ToLowerInvariant();
        return NotStorageSafe().Replace(withoutExtension, "-");
    }

    private static string Words(string? value)
    {
        var withoutExtension = Extension().Replace((value ?? string.Empty).Trim(), string.Empty);
        return Separators().Replace(withoutExtension, " ").Trim().ToLowerInvariant();
    }
}
