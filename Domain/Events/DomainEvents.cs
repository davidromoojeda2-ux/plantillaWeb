namespace Domain.Events;

/// <summary>Hecho de negocio ya ocurrido. Se guarda en el outbox y se despacha después (ADR-003).</summary>
public interface IDomainEvent
{
    DateTime OccurredAt { get; }
}

/// <summary>Entidad que acumula eventos hasta que el caso de uso los publica.</summary>
public interface IHasDomainEvents
{
    IReadOnlyList<IDomainEvent> DomainEvents { get; }

    void ClearDomainEvents();
}

public sealed record ArticleCreated(string ArticleId, DateTime OccurredAt) : IDomainEvent;

public sealed record ArticleUpdated(string ArticleId, DateTime OccurredAt) : IDomainEvent;

public sealed record ArticleDeleted(string ArticleId, DateTime OccurredAt) : IDomainEvent;

public sealed record ArticlePublished(string ArticleId, string Slug, DateTime OccurredAt) : IDomainEvent;

public sealed record ArticleScheduled(string ArticleId, DateTime ScheduledAt, DateTime OccurredAt) : IDomainEvent;

public sealed record ArticleSentToReview(string ArticleId, DateTime OccurredAt) : IDomainEvent;

public sealed record ArticleApproved(string ArticleId, string ReviewedBy, DateTime OccurredAt) : IDomainEvent;
