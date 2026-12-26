using System.Collections.Concurrent;
using Admosa.Application.Files;

namespace Admosa.IntegrationTests;

public class TestFileStorageService : IFileStorageService
{
    private readonly ConcurrentDictionary<string, byte[]> _files = new();

    public void AddFile(string storageKey, byte[] content)
    {
        _files[storageKey] = content;
    }

    public Task<string> SaveAsync(
        Stream fileStream,
        string fileName,
        CancellationToken cancellationToken = default)
    {
        var storageKey = $"test/{Guid.NewGuid():N}";

        using var memoryStream = new MemoryStream();
        fileStream.CopyTo(memoryStream);

        _files[storageKey] = memoryStream.ToArray();

        return Task.FromResult(storageKey);
    }

    public Task<Stream?> GetAsync(
        string storageKey,
        CancellationToken cancellationToken = default)
    {
        if (!_files.TryGetValue(storageKey, out var content))
            return Task.FromResult<Stream?>(null);

        Stream stream = new MemoryStream(content, writable: false);

        return Task.FromResult<Stream?>(stream);
    }

    public Task DeleteAsync(
        string storageKey,
        CancellationToken cancellationToken = default)
    {
        _files.TryRemove(storageKey, out _);
        return Task.CompletedTask;
    }
}
