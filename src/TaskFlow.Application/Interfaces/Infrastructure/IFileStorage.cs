namespace TaskFlow.Application.Interfaces.Infrastructure;

public interface IFileStorage
{
    /// <summary>Stores the file and returns its storage key.</summary>
    Task<string> SaveAsync(Stream content, string storageKey, CancellationToken cancellationToken = default);

    Task<Stream?> OpenReadAsync(string storageKey, CancellationToken cancellationToken = default);

    Task DeleteAsync(string storageKey, CancellationToken cancellationToken = default);
}
