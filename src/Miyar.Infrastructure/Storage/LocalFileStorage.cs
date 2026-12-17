using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using Miyar.Application.Abstractions;

namespace Miyar.Infrastructure.Storage;

/// <summary>
/// Stores uploads on the server's disk. Behind IFileStorage, so moving to blob storage later
/// means writing one new class, not editing the equipment service.
/// </summary>
public class LocalFileStorage : IFileStorage
{
    private readonly FileStorageOptions _options;
    private readonly string _root;

    public LocalFileStorage(IOptions<FileStorageOptions> options, IHostEnvironment environment)
    {
        _options = options.Value;

        _root = Path.IsPathRooted(_options.RootPath)
            ? _options.RootPath
            : Path.Combine(environment.ContentRootPath, _options.RootPath);
    }

    public async Task<string> SaveAsync(Stream content, string fileName, string contentType, CancellationToken cancellationToken)
    {
        var extension = Path.GetExtension(fileName);
        if (string.IsNullOrWhiteSpace(extension) || extension.Length > 10)
        {
            extension = contentType switch
            {
                "image/png" => ".png",
                "image/webp" => ".webp",
                _ => ".jpg"
            };
        }

        var relativeFolder = "equipment";
        var directory = Path.Combine(_root, relativeFolder);
        Directory.CreateDirectory(directory);

        // Random file name: the original name is user input and must never become a path.
        var storedName = $"{Guid.NewGuid():N}{extension.ToLowerInvariant()}";
        var fullPath = Path.Combine(directory, storedName);

        await using (var target = File.Create(fullPath))
        {
            await content.CopyToAsync(target, cancellationToken);
        }

        return $"{_options.PublicPrefix}/{relativeFolder}/{storedName}";
    }

    public Task DeleteAsync(string relativePath, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(relativePath))
        {
            return Task.CompletedTask;
        }

        var name = Path.GetFileName(relativePath);
        var fullPath = Path.Combine(_root, "equipment", name);

        if (File.Exists(fullPath))
        {
            File.Delete(fullPath);
        }

        return Task.CompletedTask;
    }
}
