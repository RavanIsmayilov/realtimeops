namespace RealtimeOps.Application.Common.Models;

public enum ErrorType
{
    Validation,
    NotFound,
    Forbidden,
    Conflict,
    Unauthorized
}

public sealed record Error(ErrorType Type, string Message, string? Code = null)
{
    public static Error NotFound(string message) => new(ErrorType.NotFound, message);
    public static Error Forbidden(string message) => new(ErrorType.Forbidden, message);
    public static Error Validation(string message) => new(ErrorType.Validation, message);
    public static Error Conflict(string message) => new(ErrorType.Conflict, message);
    public static Error Unauthorized(string message) => new(ErrorType.Unauthorized, message);
}

public class Result
{
    public bool IsSuccess { get; }
    public Error? Error { get; }

    protected Result(bool isSuccess, Error? error)
    {
        IsSuccess = isSuccess;
        Error = error;
    }

    public bool IsFailure => !IsSuccess;

    public static Result Success() => new(true, null);
    public static Result Failure(Error error) => new(false, error);
    public static Result<T> Success<T>(T value) => new(value, true, null);
    public static Result<T> Failure<T>(Error error) => new(default, false, error);
}

public class Result<T> : Result
{
    private readonly T? _value;

    public T Value => IsSuccess
        ? _value!
        : throw new InvalidOperationException("Cannot access the value of a failed result.");

    internal Result(T? value, bool isSuccess, Error? error) : base(isSuccess, error)
    {
        _value = value;
    }

    public static implicit operator Result<T>(T value) => Success(value);
}
