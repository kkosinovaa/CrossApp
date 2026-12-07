namespace Core;

public sealed class DomainException : InvalidOperationException
{
    public DomainException(string message) : base(message) { }
    public DomainException(string message, Exception inner) : base(message, inner) { }
}
