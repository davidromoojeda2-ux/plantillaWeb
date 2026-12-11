namespace Application.Configuration;

/// <summary>Configuración de la subida de imágenes: sección "Images" de appsettings.</summary>
public sealed class ImagesOptions
{
    public const string SectionName = "Images";

    public const long DefaultMaxSizeBytes = 20 * 1024 * 1024;

    /// <summary>Tamaño máximo del archivo que se sube, antes de generar las variantes.</summary>
    public long MaxSizeBytes { get; set; } = DefaultMaxSizeBytes;
}
