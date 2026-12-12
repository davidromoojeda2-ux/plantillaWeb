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

/// <summary>Qué cambió en una corrida de automatización.</summary>
public enum AutomationRunChange
{
    Started,
    Progress,
    ArticleGenerated,
    DecisionCreated,
    DecisionResolved,
    Completed,
    Stopped,
    Failed
}

/// <summary>Una corrida cambió y ya está guardada. Lo publica el proceso que la ejecuta (web o worker).</summary>
public sealed record AutomationRunChanged(string RunId, AutomationRunChange Change, DateTime OccurredAt) : IDomainEvent;

public sealed record AutomationSettingsChanged(string SettingsId, DateTime OccurredAt) : IDomainEvent;
