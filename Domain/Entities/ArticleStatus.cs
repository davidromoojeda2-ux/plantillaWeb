namespace Domain.Entities;

/// <summary>Estado de publicación de un artículo. Se guarda como texto.</summary>
public enum ArticleStatus
{
    Borrador,
    Programado,
    Publicado,

    /// <summary>Generado con IA y pendiente de aprobación humana.</summary>
    EnRevision
}

/// <summary>Quién escribió el artículo.</summary>
public enum ArticleOrigin
{
    Manual,
    Ia
}
