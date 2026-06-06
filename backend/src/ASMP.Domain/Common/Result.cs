namespace ASMP.Domain.Common;

public sealed record Error(string Code, string Message, ErrorKind Kind = ErrorKind.Failure)
{
    public static Error Validation(string code, string message) => new(code, message, ErrorKind.Validation);
    public static Error NotFound(string code, string message)   => new(code, message, ErrorKind.NotFound);
    public static Error Conflict(string code, string message)   => new(code, message, ErrorKind.Conflict);
    public static Error Forbidden(string code, string message)  => new(code, message, ErrorKind.Forbidden);
    public static Error Unauthorized(string code, string message) => new(code, message, ErrorKind.Unauthorized);

    public static readonly Error None = new(string.Empty, string.Empty);
}

public enum ErrorKind
{
    Failure, Validation, NotFound, Conflict, Forbidden, Unauthorized,
}

public class Result
{
    public bool IsSuccess { get; }
    public bool IsFailure => !IsSuccess;
    public Error Error { get; }

    protected Result(bool isSuccess, Error error)
    {
        IsSuccess = isSuccess;
        Error = error;
    }

    public static Result Success() => new(true, Error.None);
    public static Result Failure(Error error) => new(false, error);

    public static implicit operator Result(Error error) => Failure(error);
}

public sealed class Result<T> : Result
{
    public T? Value { get; }

    private Result(T value) : base(true, Error.None) => Value = value;
    private Result(Error error) : base(false, error) => Value = default;

    public static implicit operator Result<T>(T value) => new(value);
    public static implicit operator Result<T>(Error error) => new(error);
}
