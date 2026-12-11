using Application.Configuration;
using Application.DTOs;
using Application.PublicSite;
using Domain.Entities;
using Domain.ValueObjects;

namespace Application.Interfaces;

// ─── Category Repository Interface ───────────────────────────────────────────

public interface ICategoryRepository
{
    Task<List<Category>> GetAllAsync();
    Task<List<Category>> GetMenuCategoriesAsync();
    Task<Category?> GetByIdAsync(string id);
    Task<Category?> GetBySlugAsync(string slug);
    Task<List<Category>> GetByParentIdAsync(string? parentId);
    Task InsertAsync(Category category);
    Task UpdateAsync(Category category);
    Task DeleteAsync(string id);
    Task<bool> SlugExistsAsync(string slug, string? excludeId = null);
}

// ─── Article Repository Interface ────────────────────────────────────────────

public interface IArticleRepository
{
    Task<List<Article>> GetPublishedAsync(int skip = 0, int take = 9, ArticleListOrder order = ArticleListOrder.Newest);
    Task<List<Article>> GetAllPublishedAsync();
    Task<List<Article>> GetFeaturedAsync(int take = ArticleDisplayLimits.HeroFeaturedLimit);
    Task<List<Article>> GetByCategoryAsync(string categoryId, int skip = 0, int take = 9, ArticleListOrder order = ArticleListOrder.Newest);
    Task<long> CountByCategoryAsync(string categoryId);
    Task<long> CountPublishedAsync();
    Task<Article?> GetBySlugAsync(string slug);
    Task<Article?> GetByIdAsync(string id);
    Task<List<Article>> GetAllAsync(int skip = 0, int take = 50);

    /// <summary>Quita la imagen de <c>ImageIds</c> de todos los artículos, sin cambiar su fecha de actualización.</summary>
    Task RemoveImageReferenceAsync(string imageId, CancellationToken ct = default);

    /// <summary>Quita el documento de <c>DocumentIds</c> de todos los artículos, sin cambiar su fecha de actualización.</summary>
    Task RemoveDocumentReferenceAsync(string documentId, CancellationToken ct = default);

    Task<List<Article>> SearchAsync(string text, int skip = 0, int take = 9);
    Task<long> CountSearchAsync(string text);
    Task InsertAsync(Article article);
    Task UpdateAsync(Article article);

    /// <summary>
    /// Destaca o quita el destacado cambiando solo ese campo: no reemplaza el documento (no pierde lecturas)
    /// ni toca <c>UpdatedAt</c>, porque destacar no es editar el contenido.
    /// </summary>
    Task SetFeaturedAsync(string id, bool featured, CancellationToken ct = default);

    Task DeleteAsync(string id);
    Task IncrementViewCountAsync(string id);
    Task<bool> SlugExistsAsync(string slug, string? excludeId = null);
    Task<List<Article>> GetRecommendedAsync(string currentArticleId, string? categoryId, int take = 3);
    Task<List<Article>> GetMostReadAsync(int take = 5);

    /// <summary>Publicados más leídos de una categoría o subcategoría.</summary>
    Task<List<Article>> GetMostReadByCategoryAsync(string categoryId, int take);
    Task<HashSet<string>> GetCategoriesWithPublishedArticlesAsync();
    Task<List<CategoryArticleSignalDto>> GetPublishedCategorySignalsAsync();
    Task<(Article? Previous, Article? Next)> GetAdjacentArticlesAsync(string currentArticleId, DateTime? publishedAt);
    Task<List<Article>> GetScheduledToPublishAsync(DateTime now);
    Task<bool> IsDocumentReferencedByPublishedArticleAsync(string documentId, CancellationToken ct = default);

    /// <summary>Publicados de un autor, del más reciente al más antiguo, y su total.</summary>
    Task<(List<Article> Items, long Total)> GetPublishedByAuthorAsync(string authorId, int skip, int take, CancellationToken ct = default);

    /// <summary>Artículos de cada autor. Sin <paramref name="status"/>, en cualquier estado.</summary>
    Task<Dictionary<string, long>> CountByAuthorAsync(CancellationToken ct = default, ArticleStatus? status = null);

    /// <summary>Actualiza el nombre del autor en sus artículos, sin cambiar su fecha de actualización.</summary>
    Task RenameAuthorAsync(string authorId, string name, CancellationToken ct = default);
}

// ─── Content Version Repository Interface ────────────────────────────────────

/// <summary>Datos de una versión sin su contenido.</summary>
public sealed record ContentVersionInfo(
    int Number, DateTime At, string ActorName, VersionChange Change, int? RestoredFrom, bool NeedsReview, string Fingerprint);

public interface IContentVersionRepository
{
    Task<ContentVersionInfo?> GetLatestAsync(VersionedContent kind, string contentId, CancellationToken ct = default);

    /// <summary>De la más reciente a la más antigua.</summary>
    Task<List<ContentVersionInfo>> GetAllAsync(VersionedContent kind, string contentId, CancellationToken ct = default);
    Task<ContentVersion?> GetAsync(VersionedContent kind, string contentId, int number, CancellationToken ct = default);
    Task<ContentVersion?> GetPreviousAsync(VersionedContent kind, string contentId, int number, CancellationToken ct = default);

    /// <summary>Le da el número siguiente, la guarda y borra las que pasen del límite.</summary>
    Task AppendAsync(ContentVersion version, CancellationToken ct = default);
    Task MarkReviewedAsync(VersionedContent kind, string contentId, int number, CancellationToken ct = default);
    Task DeleteAllAsync(VersionedContent kind, string contentId, CancellationToken ct = default);
}

// ─── Author Repository Interface ─────────────────────────────────────────────

public interface IAuthorRepository
{
    /// <summary>Todos, por nombre.</summary>
    Task<List<Author>> GetAllAsync(CancellationToken ct = default);
    Task<Author?> GetByIdAsync(string id, CancellationToken ct = default);
    Task<Author?> GetBySlugAsync(string slug, CancellationToken ct = default);
    Task InsertAsync(Author author, CancellationToken ct = default);
    Task UpdateAsync(Author author, CancellationToken ct = default);
    Task DeleteAsync(string id, CancellationToken ct = default);
}

// ─── Comment Repository Interface ─────────────────────────────────────────────

public interface ICommentRepository
{
    Task<List<Comment>> GetByArticleAsync(string articleId, CommentStatus status = CommentStatus.Aprobado);
    Task<List<Comment>> GetPendingAsync();
    Task<List<Comment>> GetByStatusAsync(CommentStatus status);
    Task<List<Comment>> GetAllAsync();
    Task<Comment?> GetByIdAsync(string id);
    Task InsertAsync(Comment comment);
    Task UpdateStatusAsync(string id, CommentStatus status);
    Task DeleteAsync(string id);
}

// ─── Visitor Repository Interface ─────────────────────────────────────────────

public interface IVisitorRepository
{
    Task<Visitor?> GetByEmailAsync(string email);
    Task InsertAsync(Visitor visitor);
    Task UpdateAsync(Visitor visitor);
}

// ─── InformativePage Repository Interface ─────────────────────────────────────

public interface IInformativePageRepository
{
    Task<List<InformativePage>> GetAllAsync();
    Task<List<InformativePage>> GetFooterPagesAsync();
    Task<InformativePage?> GetBySlugAsync(string slug);
    Task<InformativePage?> GetByIdAsync(string id);
    Task<bool> SlugExistsAsync(string slug, string? excludeId = null);
    Task InsertAsync(InformativePage page);
    Task UpdateAsync(InformativePage page);
    Task DeleteAsync(string id);
}

// ─── ImageMetadata Repository Interface ───────────────────────────────────────

public interface IImageMetadataRepository
{
    Task<List<ImageMetadata>> GetAllAsync(int skip = 0, int take = 50);

    /// <summary>Todas las imágenes, de la más reciente a la más antigua. Son metadatos ligeros, sin binarios.</summary>
    Task<List<ImageMetadata>> ListAsync(CancellationToken ct = default);
    Task<List<ImageMetadata>> GetByIdsAsync(IEnumerable<string> ids);
    Task<List<ImageMetadata>> GetByArticleIdAsync(string articleId);
    Task<ImageMetadata?> GetByIdAsync(string id);
    Task<ImageMetadata?> GetByNameAsync(string fileName, CancellationToken ct = default);
    Task<bool> ExistsByNameAsync(string fileName, CancellationToken ct = default);
    Task<long> CountAsync(string? search = null, string? storage = null, string? articleId = null, CancellationToken ct = default);
    Task<List<ImageMetadata>> GetPagedAsync(int skip, int take, string? search = null, string? storage = null, string? articleId = null, CancellationToken ct = default);
    Task InsertAsync(ImageMetadata image);
    Task UpdateAltAsync(string id, string alt);
    Task UpdateFileNameAsync(string id, string fileName);

    /// <summary>Guarda nombre, texto alternativo, etiquetas y punto focal sin tocar nada más. Sin punto, lo quita.</summary>
    Task UpdateDetailsAsync(string id, string fileName, string alt, IReadOnlyList<string> tags, FocalPoint? focal, DateTime now, CancellationToken ct = default);

    Task UpdateTagsAsync(string id, IReadOnlyList<string> tags, DateTime now, CancellationToken ct = default);
    Task DeleteAsync(string id);
}


// ─── DocumentMetadata Repository Interface ───────────────────────────────────

public interface IDocumentRepository
{
    Task<List<DocumentMetadata>> GetAllAsync(int skip = 0, int take = 50);

    /// <summary>Todos los documentos, del más reciente al más antiguo. Son metadatos ligeros, sin binarios.</summary>
    Task<List<DocumentMetadata>> ListAsync(CancellationToken ct = default);
    Task<List<DocumentMetadata>> GetByIdsAsync(IEnumerable<string> ids);
    Task<DocumentMetadata?> GetByIdAsync(string id);
    Task<long> CountAsync(
        string? search = null,
        string? storage = null,
        string? extension = null,
        string? articleFilter = null,
        CancellationToken ct = default);
    Task<List<DocumentMetadata>> GetPagedAsync(
        int skip,
        int take,
        string? search = null,
        string? storage = null,
        string? extension = null,
        string? articleFilter = null,
        CancellationToken ct = default);
    Task InsertAsync(DocumentMetadata document);

    /// <summary>Guarda nombre visible, descripción y visibilidad; las etiquetas solo si se indican.</summary>
    Task UpdateDetailsAsync(string id, string displayName, string? description, bool isPublic, IReadOnlyList<string>? tags, DateTime now, CancellationToken ct = default);

    Task UpdateTagsAsync(string id, IReadOnlyList<string> tags, DateTime now, CancellationToken ct = default);
    Task IncrementDownloadCountAsync(string id);
    Task DeleteAsync(string id);
}

// ─── AdminUser Repository Interface ───────────────────────────────────────────

public interface IAdminUserRepository
{
    Task<AdminUser?> GetByUsernameAsync(string username);
    Task<AdminUser?> GetByIdAsync(string id);
    Task<List<AdminUser>> GetAllAsync(CancellationToken ct = default);
    Task InsertAsync(AdminUser user);

    /// <summary>Guarda la cuenta entera.</summary>
    Task UpdateAsync(AdminUser user, CancellationToken ct = default);

    /// <summary>Suma un fallo de forma atómica y devuelve los fallos seguidos que lleva.</summary>
    Task<int> IncrementFailedLoginsAsync(string id, CancellationToken ct = default);

    /// <summary>Bloquea la cuenta y pone a cero los fallos.</summary>
    Task LockAsync(string id, DateTime until, CancellationToken ct = default);

    /// <summary>Anota el acceso y pone a cero los fallos.</summary>
    Task RegisterLoginAsync(string id, DateTime now, CancellationToken ct = default);
}

public interface IAuditRepository
{
    Task InsertAsync(AuditEntry entry, CancellationToken ct = default);
    Task<(List<AuditEntry> Items, long Total)> GetPageAsync(int skip, int take, CancellationToken ct = default);
}

public interface IRedirectRepository
{
    Task<Redirect?> GetByFromAsync(string fromPath, CancellationToken ct = default);
    Task<List<Redirect>> GetAllAsync(CancellationToken ct = default);

    /// <summary>
    /// Guarda la redirección sin dejar cadenas ni bucles: sustituye la que hubiera con el mismo origen,
    /// borra la que salía del destino y reapunta al destino las que llevaban al origen.
    /// </summary>
    Task SaveFlattenedAsync(Redirect redirect, CancellationToken ct = default);

    /// <summary>Borra la redirección y la devuelve, o <c>null</c> si no existe.</summary>
    Task<Redirect?> DeleteAsync(string id, CancellationToken ct = default);

    Task RegisterHitAsync(string id, DateTime now, CancellationToken ct = default);
}
