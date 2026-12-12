namespace TaskFlow.Domain.Exceptions;

/// <summary>
/// Thrown by the Unit of Work when a row was changed by someone else
/// after it was read (optimistic concurrency). Mapped to HTTP 409.
/// </summary>
public class ConcurrencyException : DomainException
{
    public ConcurrencyException(string message = "The record was modified by another user. Reload it and try again.", Exception? innerException = null)
        : base(message, innerException) { }
}
