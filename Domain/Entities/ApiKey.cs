using Domain.Common;
using Domain.Exceptions;

namespace Domain.Entities;

/// <summary>Ámbitos que puede tener una clave de API (ADR-008).</summary>
public static class ApiScopes
{
    public const string ContentRead = "content:read";
    public const string ContentWrite = "content:write";
    public const string AutomationRun = "automation:run";
    public const string SettingsRead = "settings:read";
    public const string SolarRead = "solar:read";
    public const string SolarPropose = "solar:propose";

    public static readonly IReadOnlyList<string> All = [ContentRead, ContentWrite, SettingsRead, AutomationRun, SolarRead, SolarPropose];
}

/// <summary>
/// Clave de API de un agente. Solo se guarda el hash del secreto; <see cref="Prefix"/> sirve para
/// reconocerla en el admin.
/// </summary>
public class ApiKey
{
    public const int MaxNameLength = 80;

    public string Id { get; private set; } = EntityId.New();
    public string Name { get; private set; } = string.Empty;
    public string Prefix { get; private set; } = string.Empty;
    public string Hash { get; private set; } = string.Empty;
    public List<string> Scopes { get; private set; } = [];
    public string CreatedBy { get; private set; } = string.Empty;
    public DateTime CreatedAt { get; private set; }
    public DateTime? ExpiresAt { get; private set; }
    public DateTime? RevokedAt { get; private set; }
    public DateTime? LastUsedAt { get; private set; }

    public static ApiKey Create(
        string? name, IEnumerable<string>? scopes, string prefix, string hash, string createdBy, DateTime? expiresAt, DateTime now)
    {
        var trimmed = name?.Trim() ?? string.Empty;
        if (trimmed.Length is 0 or > MaxNameLength)
            throw new DomainValidationException($"Pon un nombre de hasta {MaxNameLength} caracteres a la clave.", nameof(Name));

        var requested = (scopes ?? []).Distinct(StringComparer.Ordinal).ToList();
        if (requested.Count == 0)
            throw new DomainValidationException("Elige al menos un permiso para la clave.", nameof(Scopes));
        if (requested.Except(ApiScopes.All, StringComparer.Ordinal).Any())
            throw new DomainValidationException("La clave tiene un permiso que no existe.", nameof(Scopes));

        if (expiresAt <= now)
            throw new DomainValidationException("La fecha de caducidad debe ser futura.", nameof(ExpiresAt));

        return new ApiKey
        {
            Name = trimmed,
            Scopes = requested,
            Prefix = prefix,
            Hash = hash,
            CreatedBy = createdBy,
            CreatedAt = now,
            ExpiresAt = expiresAt
        };
    }

    public bool IsActive(DateTime now) => RevokedAt is null && (ExpiresAt is null || ExpiresAt > now);

    public void Revocar(DateTime now) => RevokedAt ??= now;
}

/// <summary>
/// Llamada de un agente a una herramienta. No guarda los argumentos, solo el objetivo (id, slug o URL),
/// para no registrar contenido ni datos personales.
/// </summary>
public class ApiKeyCall
{
    public const int MaxTargetLength = 200;

    public string Id { get; private set; } = EntityId.New();
    public string KeyId { get; private set; } = string.Empty;
    public string KeyName { get; private set; } = string.Empty;
    public string Tool { get; private set; } = string.Empty;
    public string? Target { get; private set; }
    public bool Succeeded { get; private set; }
    public long DurationMs { get; private set; }
    public DateTime At { get; private set; }

    public static ApiKeyCall Create(
        string keyId, string keyName, string tool, string? target, bool succeeded, TimeSpan duration, DateTime at) => new()
    {
        KeyId = keyId,
        KeyName = keyName,
        Tool = Truncate(tool)!,
        Target = string.IsNullOrWhiteSpace(target) ? null : Truncate(target.Trim()),
        Succeeded = succeeded,
        DurationMs = (long)duration.TotalMilliseconds,
        At = at
    };

    private static string? Truncate(string? value) =>
        value is { Length: > MaxTargetLength } ? value[..MaxTargetLength] : value;
}
