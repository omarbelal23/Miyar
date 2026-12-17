namespace Miyar.Domain.Common;

/// <summary>
/// Domain and application code throw these instead of returning HTTP codes, and they carry a
/// message key, never a sentence: the API layer is the only place that knows both what a status
/// code is and which language the caller asked for.
/// </summary>
public abstract class MiyarException : Exception
{
    protected MiyarException(string messageKey, params object[] args)
        : base(messageKey)
    {
        MessageKey = messageKey;
        Args = args;
    }

    public string MessageKey { get; }

    public IReadOnlyList<object> Args { get; }
}

public sealed class NotFoundException : MiyarException
{
    public NotFoundException(string messageKey, params object[] args) : base(messageKey, args) { }
}

public sealed class UnauthorizedException : MiyarException
{
    public UnauthorizedException(string messageKey, params object[] args) : base(messageKey, args) { }
}

public sealed class ForbiddenException : MiyarException
{
    public ForbiddenException(string messageKey, params object[] args) : base(messageKey, args) { }
}

public sealed class ConflictException : MiyarException
{
    public ConflictException(string messageKey, params object[] args) : base(messageKey, args) { }
}

public sealed class ValidationException : MiyarException
{
    public ValidationException(string messageKey, params object[] args) : base(messageKey, args) { }
}
