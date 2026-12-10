using System.Buffers.Text;
using System.Security.Cryptography;
using System.Text;
using Application.Common;
using Application.Interfaces;
using Application.Security;
using Domain.Entities;

namespace Application.ApiKeys;

/// <summary>Clave tal como se ve en el admin, sin hash.</summary>
public sealed record ApiKeyDto(
    string Id,
    string Name,
    string Prefix,
    IReadOnlyList<string> Scopes,
    string CreatedBy,
    DateTime CreatedAt,
    DateTime? ExpiresAt,
    DateTime? RevokedAt,
    DateTime? LastUsedAt,
    bool IsActive);

public sealed record ApiKeyCallDto(string KeyName, string Tool, string? Target, bool Succeeded, long DurationMs, DateTime At);

public sealed record ApiKeysOverview(IReadOnlyList<ApiKeyDto> Keys, IReadOnlyList<ApiKeyCallDto> RecentCalls);

/// <summary>Clave recién creada. <see cref="Secret"/> no se puede volver a obtener.</summary>
public sealed record CreatedApiKey(string Name, string Secret);

/// <summary>Identidad de una petición autenticada con clave.</summary>
public sealed record ApiKeyIdentity(string Id, string Name, IReadOnlyList<string> Scopes);

[RequiresPermission(Permission.ApiKeysManage)]
public sealed record CreateApiKeyCommand(string? Name, IReadOnlyList<string>? Scopes, DateTime? ExpiresAt)
    : ICommand<CreatedApiKey>;

[RequiresPermission(Permission.ApiKeysManage)]
public sealed record RevokeApiKeyCommand(string Id) : ICommand<Unit>;

[NoPermissionRequired("Es la propia autenticación del agente.")]
public sealed record AuthenticateApiKeyCommand(string? Secret) : ICommand<ApiKeyIdentity>;

[NoPermissionRequired("Registro interno del servidor MCP.")]
public sealed record RecordApiKeyCallCommand(
    string KeyId, string KeyName, string Tool, string? Target, bool Succeeded, TimeSpan Duration) : ICommand<Unit>;

[RequiresPermission(Permission.ApiKeysManage)]
public sealed record GetApiKeysQuery(int RecentCalls = 50) : IQuery<ApiKeysOverview>;

/// <summary>Formato y hash del secreto. Con 256 bits aleatorios basta SHA-256: no hay nada que adivinar.</summary>
internal static class ApiKeySecret
{
    private const string Marker = "una_";
    private const int RandomBytes = 32;
    private const int VisiblePrefix = 12;
    private static readonly int Length = Marker.Length + Base64Url.GetEncodedLength(RandomBytes);

    public static string Generate() => Marker + Base64Url.EncodeToString(RandomNumberGenerator.GetBytes(RandomBytes));

    public static string PrefixOf(string secret) => secret[..VisiblePrefix];

    public static string HashOf(string secret) => Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(secret)));

    /// <summary>Descarta lo que no puede ser una clave sin consultar la base.</summary>
    public static bool LooksValid(string? secret) =>
        secret is not null && secret.Length == Length && secret.StartsWith(Marker, StringComparison.Ordinal);
}

internal sealed class CreateApiKeyHandler(
    IApiKeyRepository keys, ICurrentActor currentActor, IAuditTrail audit, TimeProvider clock)
    : ICommandHandler<CreateApiKeyCommand, CreatedApiKey>
{
    public async Task<Result<CreatedApiKey>> HandleAsync(CreateApiKeyCommand command, CancellationToken ct = default)
    {
        var secret = ApiKeySecret.Generate();
        var key = ApiKey.Create(
            command.Name, command.Scopes, ApiKeySecret.PrefixOf(secret), ApiKeySecret.HashOf(secret),
            (await currentActor.GetAsync(ct)).Name, command.ExpiresAt, clock.GetUtcNow().UtcDateTime);

        await keys.InsertAsync(key, ct);
        await audit.RecordAsync(AuditAction.ApiKeyCreated, key.Id, key.Name, ct);
        return new CreatedApiKey(key.Name, secret);
    }
}

internal sealed class RevokeApiKeyHandler(IApiKeyRepository keys, IAuditTrail audit, TimeProvider clock)
    : ICommandHandler<RevokeApiKeyCommand, Unit>
{
    public async Task<Result<Unit>> HandleAsync(RevokeApiKeyCommand command, CancellationToken ct = default)
    {
        var key = await keys.GetByIdAsync(command.Id, ct);
        if (key is null)
            return Error.NotFound("La clave no existe.");

        key.Revocar(clock.GetUtcNow().UtcDateTime);
        await keys.SaveRevocationAsync(key, ct);
        await audit.RecordAsync(AuditAction.ApiKeyRevoked, key.Id, key.Name, ct);
        return Unit.Value;
    }
}

internal sealed class AuthenticateApiKeyHandler(IApiKeyRepository keys, TimeProvider clock)
    : ICommandHandler<AuthenticateApiKeyCommand, ApiKeyIdentity>
{
    private static readonly TimeSpan LastUsedPrecision = TimeSpan.FromMinutes(1);

    // El mismo mensaje en todos los casos: no se dice si la clave existió.
    private static readonly Error Invalid = Error.Validation("La clave no es válida.");

    public async Task<Result<ApiKeyIdentity>> HandleAsync(AuthenticateApiKeyCommand command, CancellationToken ct = default)
    {
        if (!ApiKeySecret.LooksValid(command.Secret))
            return Invalid;

        var key = await keys.GetByHashAsync(ApiKeySecret.HashOf(command.Secret!), ct);
        var now = clock.GetUtcNow().UtcDateTime;
        if (key is null || !key.IsActive(now))
            return Invalid;

        if (key.LastUsedAt is null || now - key.LastUsedAt >= LastUsedPrecision)
            await keys.TouchLastUsedAsync(key.Id, now, ct);

        return new ApiKeyIdentity(key.Id, key.Name, key.Scopes);
    }
}

internal sealed class RecordApiKeyCallHandler(IApiKeyRepository keys, TimeProvider clock)
    : ICommandHandler<RecordApiKeyCallCommand, Unit>
{
    public async Task<Result<Unit>> HandleAsync(RecordApiKeyCallCommand command, CancellationToken ct = default)
    {
        await keys.InsertCallAsync(
            ApiKeyCall.Create(command.KeyId, command.KeyName, command.Tool, command.Target, command.Succeeded,
                command.Duration, clock.GetUtcNow().UtcDateTime), ct);
        return Unit.Value;
    }
}

internal sealed class GetApiKeysHandler(IApiKeyRepository keys, TimeProvider clock)
    : IQueryHandler<GetApiKeysQuery, ApiKeysOverview>
{
    public async Task<Result<ApiKeysOverview>> HandleAsync(GetApiKeysQuery query, CancellationToken ct = default)
    {
        var now = clock.GetUtcNow().UtcDateTime;
        var all = await keys.GetAllAsync(ct);
        var calls = await keys.GetRecentCallsAsync(query.RecentCalls, ct);

        return new ApiKeysOverview(
            all.Select(k => new ApiKeyDto(
                k.Id, k.Name, k.Prefix, k.Scopes, k.CreatedBy, k.CreatedAt, k.ExpiresAt, k.RevokedAt, k.LastUsedAt,
                k.IsActive(now))).ToList(),
            calls.Select(c => new ApiKeyCallDto(c.KeyName, c.Tool, c.Target, c.Succeeded, c.DurationMs, c.At)).ToList());
    }
}
