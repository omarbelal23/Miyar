namespace Miyar.Application.Abstractions;

public interface IFileStorage
{
    /// <summary>Stores the file and returns the relative path saved on the entity.</summary>
    Task<string> SaveAsync(Stream content, string fileName, string contentType, CancellationToken cancellationToken);

    Task DeleteAsync(string relativePath, CancellationToken cancellationToken);
}
