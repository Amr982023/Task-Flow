using Microsoft.Extensions.Options;
using TaskFlow.Application.Interfaces.Infrastructure;

namespace TaskFlow.Infrastructure.Services;

/// <summary>Stores attachments on the local disk. Swap this class to move to cloud storage; nothing else changes.</summary>
public sealed class LocalFileStorage : IFileStorage
{
    private readonly string _root;

    public LocalFileStorage(IOptions<StorageSettings> settings)
    {
        _root = Path.GetFullPath(settings.Value.LocalPath, AppContext.BaseDirectory);
    }

    public async Task<string> SaveAsync(Stream content, string storageKey, CancellationToken cancellationToken = default)
    {
        var path = ResolvePath(storageKey);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);

        await using var file = File.Create(path);
        await content.CopyToAsync(file, cancellationToken);
        return storageKey;
    }

    public Task<Stream?> OpenReadAsync(string storageKey, CancellationToken cancellationToken = default)
    {
        var path = ResolvePath(storageKey);
        Stream? stream = File.Exists(path) ? File.OpenRead(path) : null;
        return Task.FromResult(stream);
    }

    public Task DeleteAsync(string storageKey, CancellationToken cancellationToken = default)
    {
        var path = ResolvePath(storageKey);
        if (File.Exists(path)) File.Delete(path);
        return Task.CompletedTask;
    }

    // Keys come from the server, but the check keeps any "../" from escaping the storage folder.
    private string ResolvePath(string storageKey)
    {
        var path = Path.GetFullPath(storageKey, _root);
        if (!path.StartsWith(_root, StringComparison.Ordinal))
            throw new InvalidOperationException("Invalid storage key.");

        return path;
    }
}
