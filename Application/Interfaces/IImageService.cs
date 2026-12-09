using Application.DTOs;
using Domain.Entities;

namespace Application.Interfaces;

/// <summary>
/// Biblioteca de imágenes: subida con variantes WebP optimizadas, consulta, renombrado y borrado.
/// La implementa <c>Infrastructure.Storage.ImageService</c>.
/// </summary>
public interface IImageService
{
    /// <summary>Estado de disponibilidad de los almacenamientos (S3 prioritario y local de respaldo).</summary>
    Task<StorageStatusDto> GetStorageStatusAsync(CancellationToken ct = default);

    /// <summary>Indica si ya hay una imagen registrada con ese nombre (sin distinguir mayúsculas).</summary>
    Task<bool> ExistsByNameAsync(string fileName, CancellationToken ct = default);

    /// <summary>
    /// Procesa la imagen subida (nombre no repetido, variantes WebP) y la guarda en el almacenamiento disponible.
    /// </summary>
    Task<ImageMetadata> ProcessAndStoreAsync(
        string originalFileName,
        Stream inputStream,
        string alt,
        string? articleId = null,
        string? customName = null,
        CancellationToken ct = default);

    /// <summary>Igual que <see cref="ProcessAndStoreAsync"/>, devolviendo el DTO de respuesta.</summary>
    Task<ImageMetadataResponseDto> ProcessAndStoreDtoAsync(
        string originalFileName,
        Stream inputStream,
        string alt,
        string? articleId = null,
        string? customName = null,
        CancellationToken ct = default);

    /// <summary>Consulta paginada con filtros para la biblioteca del CMS.</summary>
    Task<(List<ImageMetadataResponseDto> Items, long TotalCount)> GetPagedAsync(
        int page,
        int pageSize,
        string? search = null,
        string? storage = null,
        string? articleId = null,
        CancellationToken ct = default);

    Task<List<ImageMetadataResponseDto>> GetAllAsync(int skip = 0, int take = 50);

    Task<ImageMetadataResponseDto?> GetByIdAsync(string id);

    /// <summary>Imágenes por id (los vacíos y repetidos se ignoran).</summary>
    Task<Dictionary<string, ImageMetadataResponseDto>> GetVariantsDictAsync(IEnumerable<string> ids);

    Task UpdateAltAsync(string id, string alt);

    /// <summary>Renombra el nombre visible manteniendo las variantes y las URL públicas.</summary>
    Task<ImageMetadataResponseDto> RenameAsync(string id, string newName, CancellationToken ct = default);

    Task<List<ImageMetadataResponseDto>> GetByArticleIdAsync(string articleId);

    /// <summary>Elimina la imagen con ese id y todas sus variantes.</summary>
    Task DeleteByIdAsync(string id, CancellationToken ct = default);

    /// <summary>Elimina las variantes almacenadas, desvincula la imagen de los artículos y borra sus metadatos.</summary>
    Task DeleteAsync(ImageMetadata metadata, CancellationToken ct = default);
}
