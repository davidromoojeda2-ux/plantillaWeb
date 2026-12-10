using System.Diagnostics;
using Application.Exceptions;
using Domain.Exceptions;
using Microsoft.Extensions.Logging;

namespace Application.Common;

/// <summary>
/// Traduce las excepciones de negocio que todavía lanzan dominio y servicios en un <see cref="Result"/>
/// fallido. Las excepciones técnicas siguen propagándose.
/// </summary>
internal static class DomainExceptionTranslation
{
    public static async Task<Result<TResponse>> RunAsync<TResponse>(Func<Task<Result<TResponse>>> handle)
    {
        try
        {
            return await handle();
        }
        catch (DomainValidationException ex)
        {
            return Error.Validation(ex.Message, ex.PropertyName);
        }
        catch (ConflictException ex)
        {
            return Error.Conflict(ex.Message, ex.PropertyName);
        }
        catch (NotFoundException ex)
        {
            return Error.NotFound(ex.Message);
        }
        catch (PermissionDeniedException ex)
        {
            return Error.Forbidden(ex.Message);
        }
    }
}

internal sealed class DomainExceptionCommandDecorator<TCommand, TResponse>(ICommandHandler<TCommand, TResponse> inner)
    : ICommandHandler<TCommand, TResponse>
    where TCommand : ICommand<TResponse>
{
    public Task<Result<TResponse>> HandleAsync(TCommand command, CancellationToken ct = default) =>
        DomainExceptionTranslation.RunAsync(() => inner.HandleAsync(command, ct));
}

internal sealed class DomainExceptionQueryDecorator<TQuery, TResponse>(IQueryHandler<TQuery, TResponse> inner)
    : IQueryHandler<TQuery, TResponse>
    where TQuery : IQuery<TResponse>
{
    public Task<Result<TResponse>> HandleAsync(TQuery query, CancellationToken ct = default) =>
        DomainExceptionTranslation.RunAsync(() => inner.HandleAsync(query, ct));
}

/// <summary>Registra cada caso de uso con su duración y, si falla, el código del error.</summary>
internal sealed class LoggingCommandDecorator<TCommand, TResponse>(
    ICommandHandler<TCommand, TResponse> inner,
    ILogger<LoggingCommandDecorator<TCommand, TResponse>> logger)
    : ICommandHandler<TCommand, TResponse>
    where TCommand : ICommand<TResponse>
{
    public async Task<Result<TResponse>> HandleAsync(TCommand command, CancellationToken ct = default)
    {
        var started = Stopwatch.GetTimestamp();
        var result = await inner.HandleAsync(command, ct);
        UseCaseLog.Write(logger, typeof(TCommand).Name, result, Stopwatch.GetElapsedTime(started));
        return result;
    }
}

internal sealed class LoggingQueryDecorator<TQuery, TResponse>(
    IQueryHandler<TQuery, TResponse> inner,
    ILogger<LoggingQueryDecorator<TQuery, TResponse>> logger)
    : IQueryHandler<TQuery, TResponse>
    where TQuery : IQuery<TResponse>
{
    public async Task<Result<TResponse>> HandleAsync(TQuery query, CancellationToken ct = default)
    {
        var started = Stopwatch.GetTimestamp();
        var result = await inner.HandleAsync(query, ct);
        UseCaseLog.Write(logger, typeof(TQuery).Name, result, Stopwatch.GetElapsedTime(started));
        return result;
    }
}

internal static class UseCaseLog
{
    public static void Write(ILogger logger, string name, Result result, TimeSpan elapsed)
    {
        if (result.IsSuccess)
        {
            logger.LogDebug("Caso de uso {UseCase} completado en {ElapsedMs} ms", name, (long)elapsed.TotalMilliseconds);
        }
        else
        {
            logger.LogInformation(
                "Caso de uso {UseCase} terminó con error {ErrorType}/{ErrorCode} en {ElapsedMs} ms",
                name, result.Error!.Type, result.Error.Code, (long)elapsed.TotalMilliseconds);
        }
    }
}
