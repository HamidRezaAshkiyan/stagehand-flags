namespace FlagSwitch.Core;

public enum ErrorKind { Invalid, Missing, Conflict, Unauthorized }
public sealed record Error(ErrorKind Kind, string Message);

public sealed class Result<T>
{
    private readonly T? value;
    private Result(T? value, Error? error) => (this.value, Error) = (value, error);
    public Error? Error { get; }
    public bool Succeeded => Error is null;
    public T Value => Succeeded ? value! : throw new InvalidOperationException("The operation failed.");
    public static Result<T> Ok(T value) => new(value, null);
    public static Result<T> Fail(ErrorKind kind, string message) => new(default, new(kind, message));
}
