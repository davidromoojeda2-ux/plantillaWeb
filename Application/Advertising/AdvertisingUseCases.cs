using Application.Common;
using Application.Interfaces;
using Application.Security;
using Domain.Entities;

namespace Application.Advertising;

public sealed record AdvertisingAdminView(AdvertisingVersion Current, IReadOnlyList<AdvertisingVersion> Versions);

/// <summary>Lo que se guardaría: datos ya limpios, cambios respecto a lo vigente y ads.txt resultante.</summary>
public sealed record AdvertisingPreview(AdvertisingConfig Config, IReadOnlyList<string> Changes, string AdsTxt);

[RequiresPermission(Permission.AdvertisingManage)]
public sealed record GetAdvertisingQuery : IQuery<AdvertisingAdminView>;

[RequiresPermission(Permission.AdvertisingManage)]
public sealed record PreviewAdvertisingQuery(AdvertisingConfig Config) : IQuery<AdvertisingPreview>;

/// <param name="BaseNumber">Versión sobre la que se editó.</param>
[RequiresPermission(Permission.AdvertisingManage)]
public sealed record SaveAdvertisingCommand(int BaseNumber, AdvertisingConfig Config) : ICommand<AdvertisingVersion>;

/// <summary>Interruptor de emergencia.</summary>
[RequiresPermission(Permission.AdvertisingManage)]
public sealed record SetAdsEnabledCommand(bool Enabled) : ICommand<AdvertisingVersion>;

internal sealed class GetAdvertisingHandler(IAdvertisingRepository repository)
    : IQueryHandler<GetAdvertisingQuery, AdvertisingAdminView>
{
    public async Task<Result<AdvertisingAdminView>> HandleAsync(GetAdvertisingQuery query, CancellationToken ct = default)
    {
        var versions = await repository.GetAllAsync(ct);
        return new AdvertisingAdminView(versions.FirstOrDefault() ?? AdvertisingVersion.Initial, versions);
    }
}

internal sealed class PreviewAdvertisingHandler(IAdvertisingRepository repository)
    : IQueryHandler<PreviewAdvertisingQuery, AdvertisingPreview>
{
    public async Task<Result<AdvertisingPreview>> HandleAsync(PreviewAdvertisingQuery query, CancellationToken ct = default)
    {
        var current = await repository.GetLatestAsync(ct) ?? AdvertisingVersion.Initial;
        AdvertisingConfig config;
        try
        {
            config = query.Config.Validated();
        }
        catch (Domain.Exceptions.DomainValidationException ex)
        {
            return Error.Validation(ex.Message, ex.PropertyName);
        }

        return new AdvertisingPreview(config, AdvertisingChanges.Describe(current.Config, config), config.AdsTxt);
    }
}

internal sealed class SaveAdvertisingHandler(
    IAdvertisingRepository repository, IAdvertisingReader reader, ICurrentActor actor, IAuditTrail audit, TimeProvider clock)
    : ICommandHandler<SaveAdvertisingCommand, AdvertisingVersion>
{
    public async Task<Result<AdvertisingVersion>> HandleAsync(SaveAdvertisingCommand command, CancellationToken ct = default)
    {
        var current = await repository.GetLatestAsync(ct) ?? AdvertisingVersion.Initial;
        if (current.Number != command.BaseNumber) return Conflict();

        var next = current.Next(command.Config, (await actor.GetAsync(ct)).Name, clock.GetUtcNow().UtcDateTime);
        var changes = AdvertisingChanges.Describe(current.Config, next.Config);
        if (changes.Count == 0) return Error.Validation("No hay cambios que guardar.");
        if (!await repository.TryAppendAsync(next, ct)) return Conflict();

        reader.Use(next);
        await audit.RecordAsync(AuditAction.AdvertisingChanged, next.Id, $"Versión {next.Number}: {string.Join(" ", changes)}", ct);
        return next;
    }

    private static Error Conflict() =>
        Error.Conflict("Alguien ha cambiado la publicidad mientras editabas. Recarga la página para ver la versión vigente.");
}

internal sealed class SetAdsEnabledHandler(
    IAdvertisingRepository repository, IAdvertisingReader reader, ICurrentActor actor, IAuditTrail audit, TimeProvider clock)
    : ICommandHandler<SetAdsEnabledCommand, AdvertisingVersion>
{
    private const int MaxAttempts = 5;

    public async Task<Result<AdvertisingVersion>> HandleAsync(SetAdsEnabledCommand command, CancellationToken ct = default)
    {
        var name = (await actor.GetAsync(ct)).Name;
        for (var attempt = 0; attempt < MaxAttempts; attempt++)
        {
            var current = await repository.GetLatestAsync(ct) ?? AdvertisingVersion.Initial;
            if (current.AdsEnabled == command.Enabled)
            {
                reader.Use(current);
                return current;
            }

            var next = current.WithAds(command.Enabled, name, clock.GetUtcNow().UtcDateTime);
            // Si otro guardado se llevó el número, se repite sobre él: apagar no puede fallar por eso.
            if (!await repository.TryAppendAsync(next, ct)) continue;

            reader.Use(next);
            await audit.RecordAsync(
                command.Enabled ? AuditAction.AdvertisingEnabled : AuditAction.AdvertisingDisabled, next.Id, $"Versión {next.Number}", ct);
            return next;
        }

        return Error.Conflict("No se pudo cambiar la publicidad. Inténtalo de nuevo.");
    }
}
