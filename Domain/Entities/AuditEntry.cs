using Domain.Common;

namespace Domain.Entities;

public enum AuditAction
{
    SignedIn,
    SignedOut,
    AccountLocked,
    PasswordChanged,
    UserCreated,
    UserUpdated,
    UserActivated,
    UserDeactivated,
    UserPasswordReset,
    ArticleCreated,
    ArticleUpdated,
    ArticleSentToReview,
    ArticleApproved,
    ArticlePublished,
    ArticleScheduled,
    ArticleUnpublished,
    ArticleFeatured,
    ArticleUnfeatured,
    ArticleDeleted,
    CategoryCreated,
    CategoryUpdated,
    CategoryDeleted,
    PageCreated,
    PageUpdated,
    PageDeleted,
    CommentApproved,
    CommentRejected,
    CommentDeleted,
    ImageDeleted,
    DocumentDeleted,
    SettingsChanged,
    AutomationStarted,
    AutomationStopped,
    AutomationDecided,
    AutomationConfigured,
    ApiKeyCreated,
    ApiKeyRevoked,
    RedirectCreated,
    RedirectDeleted,
    AuthorCreated,
    AuthorUpdated,
    AuthorDeleted,
    VersionRestored,
    AdvertisingChanged,
    AdvertisingEnabled,
    AdvertisingDisabled,
    ImageEdited,
    DocumentEdited,
    MediaTagged,
    SolarFigureProposed,
    SolarProposalApproved,
    SolarProposalRejected,
    SolarFiguresSigned
}

/// <summary>Acción sensible registrada. No guarda IP, correos ni contenido: solo quién, qué y cuándo.</summary>
public class AuditEntry
{
    public const int MaxSummaryLength = 160;

    public string Id { get; private set; } = EntityId.New();
    public DateTime At { get; private set; }
    public string? ActorId { get; private set; }
    public string ActorName { get; private set; } = string.Empty;
    public AuditAction Action { get; private set; }
    public string? TargetId { get; private set; }
    public string Summary { get; private set; } = string.Empty;

    public static AuditEntry Create(
        string? actorId, string actorName, AuditAction action, string? targetId, string? summary, DateTime at)
    {
        var text = summary?.Trim() ?? string.Empty;
        return new AuditEntry
        {
            At = at,
            ActorId = actorId,
            ActorName = actorName,
            Action = action,
            TargetId = targetId,
            Summary = text.Length > MaxSummaryLength ? text[..MaxSummaryLength] : text
        };
    }
}
