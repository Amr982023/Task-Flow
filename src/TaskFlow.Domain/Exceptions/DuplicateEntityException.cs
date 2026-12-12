namespace TaskFlow.Domain.Exceptions;

/// <summary>
/// Thrown by the Unit of Work when a unique constraint is violated
/// (for example two concurrent requests creating the same record). Mapped to HTTP 409.
/// </summary>
public class DuplicateEntityException : DomainException
{
    public DuplicateEntityException(string message = "A record with the same unique values already exists.", Exception? innerException = null)
        : base(message, innerException) { }
}
