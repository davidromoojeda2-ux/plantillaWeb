using Application.Exceptions;

namespace Application.Common;

/// <summary>Tipo de error de un caso de uso; el adaptador de entrada decide cómo mostrarlo (vista, 404, mensaje…).</summary>
public enum ErrorType
{
    Validation,
    NotFound,
    Conflict,
    Forbidden,
    Failure
}

/// <summary>Error de negocio tipado. <see cref="Field"/> indica el campo del formulario afectado, si lo hay.</summary>
public sealed record Error(string Code, string Message, ErrorType Type, string? Field = null)
{
    public static Error Validation(string message, string? field = null) =>
        new("validation", message, ErrorType.Validation, field);

    public static Error NotFound(string message) =>
        new("not_found", message, ErrorType.NotFound);

    public static Error Conflict(string message, string? field = null) =>
        new("conflict", message, ErrorType.Conflict, field);

    public static Error Forbidden(string? message = null) =>
        new("forbidden", message ?? PermissionDeniedException.DefaultMessage, ErrorType.Forbidden);

    public static Error Failure(string message) =>
        new("failure", message, ErrorType.Failure);
}

/// <summary>Resultado de un caso de uso sin valor de retorno.</summary>
public class Result
{
    protected Result(Error? error) => Error = error;

    public Error? Error { get; }

    public bool IsSuccess => Error is null;

    public bool IsFailure => !IsSuccess;

    public static Result Success() => new(null);

    public static Result Failure(Error error) => new(error ?? throw new ArgumentNullException(nameof(error)));

    public static Result<T> Success<T>(T value) => Result<T>.Success(value);

    public static implicit operator Result(Error error) => Failure(error);
}

/// <summary>Resultado de un caso de uso con valor; <see cref="Value"/> solo es válido si <see cref="Result.IsSuccess"/>.</summary>
public sealed class Result<T> : Result
{
    private readonly T? _value;

    private Result(T? value, Error? error) : base(error) => _value = value;

    public T Value => IsSuccess
        ? _value!
        : throw new InvalidOperationException($"El resultado es un error ({Error!.Code}): no tiene valor.");

    public static Result<T> Success(T value) => new(value, null);

    public static new Result<T> Failure(Error error) => new(default, error ?? throw new ArgumentNullException(nameof(error)));

    public static implicit operator Result<T>(T value) => Success(value);

    public static implicit operator Result<T>(Error error) => Failure(error);
}

/// <summary>Valor vacío para comandos que no devuelven nada.</summary>
public readonly record struct Unit
{
    public static readonly Unit Value = default;
}
