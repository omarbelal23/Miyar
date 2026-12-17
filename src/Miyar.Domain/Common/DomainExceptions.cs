namespace Miyar.Domain.Common;

/// <summary>
/// Domain and application code throw these instead of returning HTTP codes.
/// The API layer is the only place that knows what an HTTP status is.
/// </summary>
public abstract class MiyarException : Exception
{
    protected MiyarException(string message) : base(message) { }
}

public sealed class NotFoundException : MiyarException
{
    public NotFoundException(string message) : base(message) { }

    public static NotFoundException For(string entity, object key) =>
        new($"{entity} with id '{key}' was not found.");
}

public sealed class UnauthorizedException : MiyarException
{
    public UnauthorizedException(string message) : base(message) { }
}

public sealed class ForbiddenException : MiyarException
{
    public ForbiddenException(string message) : base(message) { }
}

public sealed class ConflictException : MiyarException
{
    public ConflictException(string message) : base(message) { }
}

public sealed class ValidationException : MiyarException
{
    public ValidationException(string message, IReadOnlyDictionary<string, string[]>? errors = null)
        : base(message)
    {
        Errors = errors ?? new Dictionary<string, string[]>();
    }

    public IReadOnlyDictionary<string, string[]> Errors { get; }
}
