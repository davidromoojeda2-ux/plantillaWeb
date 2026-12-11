using Domain.Common;
using Domain.Content;
using Domain.ContentBlocks;
using Domain.Events;
using Domain.Exceptions;

namespace Domain.Entities;

/// <summary>
/// Artículo del portal de noticias. Contiene el contenido editorial completo,
/// metadatos SEO, referencias a imágenes en R2 y estado de publicación.
/// </summary>
public class Article : IHasDomainEvents
{
    public string Id { get; set; } = EntityId.New();

    public string Title { get; set; } = string.Empty;

    /// <summary>Slug único para URL, e.g. "inauguran-nuevo-centro-de-innovacion".</summary>
    public string Slug { get; set; } = string.Empty;

    /// <summary>Resumen corto para tarjetas y SEO (meta description).</summary>
    public string Summary { get; set; } = string.Empty;

    /// <summary>Cuerpo editorial estructurado y ya sanitizado.</summary>
    public List<ContentBlock> Blocks { get; set; } = [];

    /// <summary>Versión del esquema de bloques con la que se guardó el documento.</summary>
    public int SchemaVersion { get; set; } = ContentLimits.CurrentSchemaVersion;

    /// <summary>Texto plano denormalizado para el índice de búsqueda.</summary>
    public string SearchText { get; set; } = string.Empty;

    public string Author { get; set; } = string.Empty;

    /// <summary>Autor que firma. Su cargo, biografía y perfiles se leen de <see cref="Entities.Author"/>.</summary>
    public string? AuthorId { get; set; }

    public string? CategoryId { get; set; }

    public string? SubcategoryId { get; set; }

    public List<string> Tags { get; set; } = [];

    /// <summary>Id de la imagen de portada en la colección images.</summary>
    public string? CoverImageId { get; set; }

    /// <summary>Ruta o URL directa de la imagen de portada.</summary>
    public string? CoverImageUrl { get; set; }

    /// <summary>Ids adicionales de imágenes asociadas al artículo.</summary>
    public List<string> ImageIds { get; set; } = [];

    /// <summary>Ids de documentos descargables asociados al artículo.</summary>
    public List<string> DocumentIds { get; set; } = [];

    /// <summary>Si es true, aparece en la sección de destacados de la portada.</summary>
    public bool Featured { get; set; } = false;

    // ─── Estado editorial: solo cambia con las transiciones de más abajo ────────

    public ArticleStatus Status { get; private set; } = ArticleStatus.Borrador;

    public DateTime? PublishedAt { get; private set; }

    /// <summary>Fecha y hora en que se publicará un artículo programado.</summary>
    public DateTime? ScheduledAt { get; private set; }

    /// <summary>Quién escribió el artículo. Los documentos anteriores a la fase 2 cuentan como manuales.</summary>
    public ArticleOrigin Origin { get; private set; } = ArticleOrigin.Manual;

    /// <summary>Persona que aprobó un artículo generado con IA.</summary>
    public string? ReviewedBy { get; private set; }

    public DateTime? ReviewedAt { get; private set; }

    /// <summary>Fecha de publicación que la automatización habría usado; se ofrece al aprobar.</summary>
    public DateTime? ProposedPublishAt { get; private set; }

    /// <summary>La automatización habría publicado el artículo de inmediato (ajuste AutoPublish).</summary>
    public bool PublishOnApproval { get; private set; }

    /// <summary>Un artículo de IA sin aprobar no puede publicarse ni programarse.</summary>
    public bool RequiresReview => Origin == ArticleOrigin.Ia && ReviewedAt is null;

    /// <summary>Cuenta que lo creó; <c>null</c> en los anteriores a la fase 7 y en los de la automatización.</summary>
    public string? CreatedById { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

    /// <summary>Contador de vistas acumuladas del artículo.</summary>
    public long ViewCount { get; set; } = 0;

    /// <summary>Tiempo estimado de lectura en minutos (calculado desde los bloques).</summary>
    public int ReadingTimeMinutes { get; set; } = 1;

    /// <summary>
    /// Construye el texto plano de búsqueda a partir de todos los bloques.
    /// Nunca incluye marcado HTML.
    /// </summary>
    public string BuildSearchText()
    {
        var parts = new List<string>();

        foreach (var block in Blocks)
        {
            switch (block)
            {
                case ContentParagraphBlock paragraph:
                    parts.Add(paragraph.Text.Text);
                    break;
                case ContentHeadingBlock heading:
                    parts.Add(heading.Text.Value);
                    break;
                case ContentOrderedListBlock ordered:
                    parts.AddRange(ordered.Items.Select(i => i.Text));
                    break;
                case ContentBulletListBlock bullets:
                    parts.AddRange(bullets.Items.Select(i => i.Text));
                    break;
                case ContentQuoteBlock quote:
                    parts.Add(quote.Text.Text);
                    if (quote.Attribution is not null) parts.Add(quote.Attribution.Value);
                    break;
                case ContentCalloutBlock callout:
                    if (callout.Title is not null) parts.Add(callout.Title.Value);
                    parts.Add(callout.Text.Text);
                    break;
                case ContentImageBlock image:
                    parts.Add(image.Alt.Value);
                    if (image.Caption is not null) parts.Add(image.Caption.Value);
                    if (image.Credit is not null) parts.Add(image.Credit.Value);
                    break;
                case ContentDocumentBlock document:
                    if (document.Title is not null) parts.Add(document.Title.Value);
                    if (document.Description is not null) parts.Add(document.Description.Value);
                    break;
                case ContentTableBlock table:
                    parts.AddRange(table.Headers.Select(h => h.Value));
                    if (table.Caption is not null) parts.Add(table.Caption.Value);
                    foreach (var row in table.Rows)
                        parts.AddRange(row.Select(c => c.Value));
                    break;
                case ContentCodeBlock code:
                    parts.Add(code.Code.Value);
                    break;
                case ContentFaqBlock faq:
                    parts.AddRange(faq.Questions.SelectMany(q => new[] { q.Question.Value, q.Answer.Text }));
                    break;
                case ContentCtaBlock cta:
                    if (cta.Title is not null) parts.Add(cta.Title.Value);
                    if (cta.Text is not null) parts.Add(cta.Text.Value);
                    break;
                case ContentVideoBlock video:
                    parts.Add(video.Title.Value);
                    break;
            }
        }

        return string.Join(' ', parts.Where(p => !string.IsNullOrWhiteSpace(p))).Trim();
    }

    /// <summary>
    /// Calcula el tiempo estimado de lectura a partir del texto plano.
    /// </summary>
    public static int EstimateReadingTime(string? plainText)
    {
        if (string.IsNullOrWhiteSpace(plainText)) return 1;

        var words = plainText
            .Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries)
            .Length;

        return Math.Max(1, (int)Math.Ceiling(words / 200.0));
    }

    public static int EstimateReadingTime(IEnumerable<ContentBlock> blocks)
    {
        var text = string.Join(' ', ExtractPlainText(blocks));
        return EstimateReadingTime(text);
    }

    private static IEnumerable<string> ExtractPlainText(IEnumerable<ContentBlock> blocks)
    {
        var article = new Article { Blocks = [.. blocks] };
        var text = article.BuildSearchText();
        return text.Length == 0 ? [] : [text];
    }

    /// <summary>
    /// Valida las invariantes del artículo según las reglas de negocio del dominio.
    /// Lanza <see cref="DomainValidationException"/> si el estado es inconsistente.
    /// </summary>
    public void ValidarInvariantes()
    {
        if (string.IsNullOrWhiteSpace(Title))
            throw new DomainValidationException("El título del artículo es obligatorio.", nameof(Title));

        if (string.IsNullOrWhiteSpace(Slug))
            throw new DomainValidationException("El slug del artículo es obligatorio.", nameof(Slug));

        if (Blocks.Count > ContentLimits.MaxBlocks)
            throw new DomainValidationException($"El artículo no puede superar los {ContentLimits.MaxBlocks} bloques.", nameof(Blocks));

        if (Status == ArticleStatus.Publicado && Blocks.Count == 0)
            throw new DomainValidationException("No se puede publicar un artículo sin contenido.", nameof(Blocks));

        if (Status == ArticleStatus.Programado && Blocks.Count == 0)
            throw new DomainValidationException("No se puede programar un artículo sin contenido.", nameof(Blocks));

        if (Status == ArticleStatus.Programado && ScheduledAt is null)
            throw new DomainValidationException("Un artículo programado debe tener una fecha de publicación.", nameof(ScheduledAt));

        if (RequiresReview && Status is ArticleStatus.Publicado or ArticleStatus.Programado)
            throw new DomainValidationException(RequiresReviewMessage, nameof(Status));

        if (ReadingTimeMinutes < 1)
            ReadingTimeMinutes = 1;
    }

    // ─── Transiciones ───────────────────────────────────────────────────────────
    // El reloj entra como parámetro para que las reglas se prueben sin depender de la hora.

    private const string RequiresReviewMessage =
        "Este artículo se generó con IA y necesita la aprobación de una persona antes de publicarse o programarse.";

    /// <summary>
    /// Publica el artículo, conserva la fecha de publicación si ya existía, recalcula los
    /// campos derivados y valida las invariantes.
    /// </summary>
    public void Publicar(DateTime now)
    {
        EnsureReviewed();
        if (Status == ArticleStatus.EnRevision)
            throw new DomainValidationException("Aprueba el artículo antes de publicarlo.", nameof(Status));

        Status = ArticleStatus.Publicado;
        PublishedAt ??= now;
        ScheduledAt = null;
        UpdatedAt = now;
        SearchText = BuildSearchText();
        ReadingTimeMinutes = EstimateReadingTime(Blocks);
        ValidarInvariantes();
        Raise(new ArticlePublished(Id, Slug, now));
    }

    /// <summary>Programa la publicación para una fecha futura (UTC).</summary>
    public void Programar(DateTime fecha, DateTime now)
    {
        EnsureReviewed();
        if (Status == ArticleStatus.EnRevision)
            throw new DomainValidationException("Aprueba el artículo antes de programarlo.", nameof(Status));
        if (fecha <= now)
            throw new DomainValidationException("La fecha de publicación programada debe ser futura.", nameof(ScheduledAt));

        Status = ArticleStatus.Programado;
        ScheduledAt = fecha;
        UpdatedAt = now;
        ValidarInvariantes();
        Raise(new ArticleScheduled(Id, fecha, now));
    }

    /// <summary>Devuelve el artículo a borrador (lo despublica si estaba publicado; conserva PublishedAt).</summary>
    public void PasarABorrador(DateTime now)
    {
        if (Status == ArticleStatus.EnRevision)
            throw new DomainValidationException("Aprueba el artículo antes de cambiar su estado.", nameof(Status));

        Status = ArticleStatus.Borrador;
        ScheduledAt = null;
        UpdatedAt = now;
    }

    /// <summary>
    /// Marca un artículo recién creado por la automatización: queda en revisión con la publicación
    /// que se habría aplicado guardada como propuesta.
    /// </summary>
    public void MarcarGeneradoPorIa(DateTime? fechaPropuesta, bool publicarAlAprobar, DateTime now)
    {
        if (Origin == ArticleOrigin.Ia)
            throw new DomainValidationException("El artículo ya está marcado como generado con IA.", nameof(Origin));

        Origin = ArticleOrigin.Ia;
        Status = ArticleStatus.EnRevision;
        PublishedAt = null;
        ScheduledAt = null;
        ReviewedBy = null;
        ReviewedAt = null;
        ProposedPublishAt = fechaPropuesta;
        PublishOnApproval = fechaPropuesta is null && publicarAlAprobar;
        UpdatedAt = now;
        Raise(new ArticleSentToReview(Id, now));
    }

    /// <summary>
    /// Un agente editó el artículo: pasa a ser contenido de IA y vuelve a revisión. Una aprobación
    /// anterior deja de valer, porque no cubre el texto nuevo. Lo publicado o programado no se toca.
    /// </summary>
    public void MarcarEditadoPorIa(DateTime now)
    {
        if (Status is ArticleStatus.Publicado or ArticleStatus.Programado)
            throw new DomainValidationException(
                "Un artículo publicado o programado no se puede editar con IA sin pasarlo antes a borrador.", nameof(Status));

        Origin = ArticleOrigin.Ia;
        Status = ArticleStatus.EnRevision;
        ReviewedBy = null;
        ReviewedAt = null;
        UpdatedAt = now;
        Raise(new ArticleSentToReview(Id, now));
    }

    /// <summary>Entrega un borrador escrito por una persona para que otra lo apruebe.</summary>
    public void EnviarARevision(DateTime now)
    {
        if (Status != ArticleStatus.Borrador)
            throw new DomainValidationException("Solo se pueden enviar a revisión los borradores.", nameof(Status));

        Status = ArticleStatus.EnRevision;
        ReviewedBy = null;
        ReviewedAt = null;
        UpdatedAt = now;
        Raise(new ArticleSentToReview(Id, now));
    }

    /// <summary>Registra la aprobación humana; el artículo queda como borrador revisado.</summary>
    public void Aprobar(string revisor, DateTime now)
    {
        if (Status != ArticleStatus.EnRevision)
            throw new DomainValidationException("Solo se pueden aprobar artículos en revisión.", nameof(Status));
        if (string.IsNullOrWhiteSpace(revisor))
            throw new DomainValidationException("La aprobación debe indicar quién revisó el artículo.", nameof(ReviewedBy));

        ReviewedBy = revisor.Trim();
        ReviewedAt = now;
        Status = ArticleStatus.Borrador;
        UpdatedAt = now;
        Raise(new ArticleApproved(Id, ReviewedBy, now));
    }

    /// <summary>
    /// Cambia al estado pedido desde el formulario. Un artículo en revisión solo puede seguir en
    /// revisión: para salir de ahí hay que aprobarlo.
    /// </summary>
    public void CambiarEstado(ArticleStatus destino, DateTime? fechaProgramada, DateTime now)
    {
        if (Status == ArticleStatus.EnRevision)
        {
            if (destino != ArticleStatus.EnRevision)
                throw new DomainValidationException("Aprueba el artículo antes de cambiar su estado.", nameof(Status));
            return;
        }

        switch (destino)
        {
            case ArticleStatus.Publicado when Status != ArticleStatus.Publicado:
                Publicar(now);
                break;
            case ArticleStatus.Programado:
                if (fechaProgramada is null)
                    throw new DomainValidationException("Indica la fecha y hora de publicación.", nameof(ScheduledAt));
                if (Status != ArticleStatus.Programado || ScheduledAt != fechaProgramada)
                    Programar(fechaProgramada.Value, now);
                break;
            case ArticleStatus.Borrador when Status != ArticleStatus.Borrador:
                PasarABorrador(now);
                break;
            case ArticleStatus.EnRevision:
                EnviarARevision(now);
                break;
        }
    }

    private void EnsureReviewed()
    {
        if (RequiresReview)
            throw new DomainValidationException(RequiresReviewMessage, nameof(Status));
    }

    // ─── Eventos de dominio (no se guardan en el documento) ────────────────────

    private readonly List<IDomainEvent> _domainEvents = [];

    public IReadOnlyList<IDomainEvent> DomainEvents => _domainEvents;

    public void ClearDomainEvents() => _domainEvents.Clear();

    /// <summary>Registra un evento que no nace de una transición (crear, actualizar, eliminar).</summary>
    public void Raise(IDomainEvent domainEvent) => _domainEvents.Add(domainEvent);
}
